using System.Globalization;
using System.Text;
using Aluguel.Application.Abstractions;
using Aluguel.Domain.Cobrancas;
using Aluguel.Domain.Fiscal;

namespace Aluguel.Infrastructure.Integrations.NfseNacional;

/// <summary>Emissão/cancelamento local simulados (CI / Ambient=Mock) — não chama a SEFIN.</summary>
public sealed class MockNfseNacionalProvider : INfseNacionalProvider
{
    public Task<NfseEmissaoResultado> EmitirAsync(NfseEmissaoPedido pedido, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(pedido);

        var numero = Math.Abs(BitConverter.ToInt64(pedido.NfseId.ToByteArray(), 0) % 900_000) + 100_000;
        // Chave mock de 50 posições, no formato TSChaveNFSe (layout 1.02).
        var chave = $"355030822{numero:D20}{DateTime.UtcNow:yyMMddHHmm}";
        if (chave.Length > 50) chave = chave[..50];
        if (chave.Length < 50) chave = chave.PadRight(50, '0');

        var dCompet = CompetenciaCobranca.Inicio(pedido.Competencia).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        var valorServico = pedido.ValorServico;
        var trib = pedido.TributosIbsCbs;
        var baseCalc = trib?.BaseCalculo ?? valorServico;
        var pCbs = trib?.AliquotaCbsOriginalPercentual ?? 0m;
        var pIbs = trib?.AliquotaIbsOriginalPercentual ?? 0m;
        var pRedCbs = trib?.PercentualReducaoCbs ?? 0m;
        var pRedIbs = trib?.PercentualReducaoIbs ?? 0m;
        var pCbsEfet = trib?.AliquotaCbsEfetivaPercentual ?? pCbs;
        var pIbsEfet = trib?.AliquotaIbsEfetivaPercentual ?? pIbs;
        var vCbs = trib?.ValorCbs ?? 0m;
        var vIbs = trib?.ValorIbs ?? 0m;
        var vTotNf = decimal.Round(valorServico + vCbs + vIbs, 2, MidpointRounding.AwayFromZero);

        var f = CultureInfo.InvariantCulture;
        string M(decimal v) => v.ToString("F2", f);
        string P(decimal v) => v.ToString("F2", f);

        var docPrest = new string((pedido.Prestador.Documento ?? "").Where(char.IsDigit).ToArray());
        var nomePrest = Escape(pedido.Prestador.RazaoSocial ?? "Prestador Mock");
        var tagDocPrest = pedido.Prestador.PessoaJuridica ? "CNPJ" : "CPF";
        var docToma = new string((pedido.Tomador.Documento ?? "").Where(char.IsDigit).ToArray());
        var tagDocToma = pedido.Tomador.PessoaJuridica ? "CNPJ" : "CPF";
        var nomeToma = Escape(pedido.Tomador.Nome ?? "Tomador Mock");
        var desc = Escape(pedido.DescricaoServico ?? "Serviço de locação");
        var agora = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture);
        var idInf = $"NFS{chave}";
        var idDps = $"DPS{numero}";

        var cClass = new string((pedido.Prestador.ClassificacaoTributaria ?? "200027").Where(char.IsDigit).ToArray());
        if (cClass.Length != 6) cClass = "200027";
        var cst = cClass.Length >= 3 ? cClass[..3] : "200";
        var cInd = new string((pedido.Prestador.CodigoIndicadorOperacao ?? NfseCodigosPadrao.CodigoIndicadorOperacao).Where(char.IsDigit).ToArray());
        if (cInd.Length != 6) cInd = NfseCodigosPadrao.CodigoIndicadorOperacao;
        if (cInd == NfseCodigosPadrao.CodigoIndicadorOperacaoLegadoLocacao)
            cInd = NfseCodigosPadrao.CodigoIndicadorOperacao;
        var imovelXml = MontarImovelMock(pedido);

        // XML compatível com NfseDanfseXmlParser: IBSCBS discriminado (vBC, alíquotas, vCBS, vIBS).
        var xml = Encoding.UTF8.GetBytes(
            $"""
            <?xml version="1.0" encoding="utf-8"?>
            <NFSe versao="1.02" xmlns="http://www.sped.fazenda.gov.br/nfse">
              <infNFSe Id="{idInf}">
                <xLocEmi>São Paulo</xLocEmi>
                <xLocPrestacao>São Paulo</xLocPrestacao>
                <nNFSe>{numero}</nNFSe>
                <xTribNac>Locação de Bens Imóveis</xTribNac>
                <xNBS>Locação de imóveis residenciais</xNBS>
                <verAplic>LucrareAluguelMock</verAplic>
                <ambGer>2</ambGer>
                <tpEmis>1</tpEmis>
                <procEmi>1</procEmi>
                <cStat>100</cStat>
                <dhProc>{agora}</dhProc>
                <emit>
                  <{tagDocPrest}>{docPrest}</{tagDocPrest}>
                  <xNome>{nomePrest}</xNome>
                  <enderNac>
                    <xLgr>Rua Mock</xLgr><nro>1</nro><xBairro>Centro</xBairro>
                    <cMun>3550308</cMun><UF>SP</UF><CEP>01001000</CEP>
                  </enderNac>
                </emit>
                <valores><vLiq>{M(valorServico)}</vLiq></valores>
                <IBSCBS>
                  <cLocalidadeIncid>3550308</cLocalidadeIncid>
                  <xLocalidadeIncid>São Paulo</xLocalidadeIncid>
                  <valores>
                    <vBC>{M(baseCalc)}</vBC>
                    <uf>
                      <pIBSUF>{P(pIbs)}</pIBSUF>
                      <pRedAliqUF>{P(pRedIbs)}</pRedAliqUF>
                      <pAliqEfetUF>{P(pIbsEfet)}</pAliqEfetUF>
                    </uf>
                    <mun>
                      <pIBSMun>0.00</pIBSMun>
                      <pRedAliqMun>0.00</pRedAliqMun>
                      <pAliqEfetMun>0.00</pAliqEfetMun>
                    </mun>
                    <fed>
                      <pCBS>{P(pCbs)}</pCBS>
                      <pRedAliqCBS>{P(pRedCbs)}</pRedAliqCBS>
                      <pAliqEfetCBS>{P(pCbsEfet)}</pAliqEfetCBS>
                    </fed>
                  </valores>
                  <totCIBS>
                    <vTotNF>{M(vTotNf)}</vTotNF>
                    <gIBS>
                      <vIBSTot>{M(vIbs)}</vIBSTot>
                      <gIBSUFTot><vIBSUF>{M(vIbs)}</vIBSUF></gIBSUFTot>
                      <gIBSMunTot><vIBSMun>0.00</vIBSMun></gIBSMunTot>
                    </gIBS>
                    <gCBS><vCBS>{M(vCbs)}</vCBS></gCBS>
                  </totCIBS>
                </IBSCBS>
                <DPS versao="1.02">
                  <infDPS Id="{idDps}">
                    <tpAmb>2</tpAmb>
                    <dhEmi>{agora}</dhEmi>
                    <verAplic>LucrareAluguelMock</verAplic>
                    <serie>1</serie>
                    <nDPS>{numero}</nDPS>
                    <dCompet>{dCompet}</dCompet>
                    <tpEmit>1</tpEmit>
                    <finNFSe>0</finNFSe>
                    <cLocEmi>3550308</cLocEmi>
                    <prest><{tagDocPrest}>{docPrest}</{tagDocPrest}></prest>
                    <toma><{tagDocToma}>{docToma}</{tagDocToma}><xNome>{nomeToma}</xNome></toma>
                    <indDest>0</indDest>
                    <serv>
                      <locPrest><cLocPrestacao>3550308</cLocPrestacao></locPrest>
                      <cServ>
                        <cTribNac>990301</cTribNac>
                        <cNBS>110021000</cNBS>
                        <xDescServ>{desc}</xDescServ>
                      </cServ>
                    </serv>
                    <valores>
                      <vServPrest><vServ>{M(valorServico)}</vServ></vServPrest>
                      <trib><tribMun><tribISSQN>4</tribISSQN><tpRetISSQN>1</tpRetISSQN></tribMun>
                        <totTrib><pTotTribSN>6.00</pTotTribSN></totTrib></trib>
                    </valores>
                    <IBSCBS>
                      <indFinal>{(pedido.Tomador.PessoaJuridica ? "0" : "1")}</indFinal>
                      <cIndOp>{cInd}</cIndOp>
                      {imovelXml}
                      <valores><trib><CST>{cst}</CST><cClassTrib>{cClass}</cClassTrib></trib></valores>
                    </IBSCBS>
                  </infDPS>
                </DPS>
              </infNFSe>
            </NFSe>
            """);

        return Task.FromResult(new NfseEmissaoResultado(
            Sucesso: true,
            Numero: numero,
            Serie: "1",
            ChaveAcesso: chave,
            IdDps: idDps,
            XmlNfse: xml,
            XmlDpsEnviado: null,
            MensagemErro: null));
    }

    public Task<NfseCancelamentoResultado> CancelarAsync(
        NfseCancelamentoPedido pedido, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(pedido);

        var chave = NormalizarChave(pedido.ChaveAcesso);
        var prot = $"MOCK-CANC-{chave[^Math.Min(8, Math.Max(chave.Length, 1))..]}";
        var xml = Encoding.UTF8.GetBytes(
            $"""<?xml version="1.0" encoding="UTF-8"?><evento xmlns="http://www.sped.fazenda.gov.br/nfse" versao="1.02"><infEvento><chNFSe>{chave}</chNFSe><nProt>{prot}</nProt><tpEvento>e101101</tpEvento></infEvento></evento>""");

        return Task.FromResult(new NfseCancelamentoResultado(
            Sucesso: true,
            Protocolo: prot,
            XmlEvento: xml,
            MensagemErro: null));
    }

    private static string MontarImovelMock(NfseEmissaoPedido pedido)
    {
        var imovel = pedido.Imovel;
        if (imovel is null)
            return "";

        var cMun = Escape(imovel.CodigoMunicipioIbge ?? pedido.Prestador.CodigoMunicipioIbge ?? "3550308");
        var pCop = imovel.PercentualCopropriedade.ToString("F2", CultureInfo.InvariantCulture);
        // Valor Total da Operação = valor líquido + IBS + CBS.
        var trib = pedido.TributosIbsCbs;
        var vTot = decimal.Round(
                pedido.ValorServico + (trib?.ValorCbs ?? 0m) + (trib?.ValorIbs ?? 0m),
                2,
                MidpointRounding.AwayFromZero)
            .ToString("F2", CultureInfo.InvariantCulture);
        var insc = string.IsNullOrWhiteSpace(imovel.InscricaoImobiliaria)
            ? ""
            : $"<inscImobFisc>{Escape(imovel.InscricaoImobiliaria.Trim())}</inscImobFisc>";
        var cep = new string((imovel.Cep ?? "").Where(char.IsDigit).ToArray());
        var end = string.IsNullOrWhiteSpace(imovel.Logradouro) || string.IsNullOrWhiteSpace(imovel.Bairro) || cep.Length != 8
            ? ""
            : $"<end><CEP>{cep}</CEP><xLgr>{Escape(imovel.Logradouro.Trim())}</xLgr><nro>{Escape(string.IsNullOrWhiteSpace(imovel.Numero) ? "S/N" : imovel.Numero.Trim())}</nro><xBairro>{Escape(imovel.Bairro.Trim())}</xBairro></end>";
        var ajustes = MontarAjustesMock(imovel);
        var unid = string.IsNullOrEmpty(insc) && string.IsNullOrEmpty(end)
            ? ""
            : $"<gUnidImob>{insc}{end}{ajustes}</gUnidImob>";

        return $"<imovel><cMun>{cMun}</cMun><gLocacao><pCopropriedade>{pCop}</pCopropriedade><vTotOper>{vTot}</vTotOper></gLocacao>{unid}</imovel>";
    }

    private static string MontarAjustesMock(NfseDadosImovel imovel)
    {
        var partes = new List<string>();
        void Add(string tipo, decimal valor, string? descricao = null)
        {
            if (valor <= 0) return;
            var desc = string.IsNullOrWhiteSpace(descricao) ? "" : $"<xTpAjusteBCLocImoveis>{Escape(descricao)}</xTpAjusteBCLocImoveis>";
            partes.Add($"<gAjusteBCLocImoveis><tpAjusteBCLocImoveis>{tipo}</tpAjusteBCLocImoveis>{desc}<vAjusteBCLocImoveis>{valor.ToString("F2", CultureInfo.InvariantCulture)}</vAjusteBCLocImoveis></gAjusteBCLocImoveis>");
        }

        Add("01", imovel.ValorIptu);
        Add("03", imovel.ValorCondominio);
        if (SomenteNbs(imovel.CodigoNbs) == NfseCodigosPadrao.CodigoNbsResidencial)
            Add("04", imovel.ValorRedutorSocial);
        Add("99", imovel.ValorOutrasParcelas, "Taxa administrativa inclusa na cobranca");
        return string.Concat(partes);
    }

    private static string? SomenteNbs(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : new string(valor.Where(char.IsDigit).ToArray());

    private static string Escape(string s) =>
        System.Security.SecurityElement.Escape(s) ?? s;

    /// <summary>Chave de 50 posições; o layout 1.02 admite letras no código aleatório e no CNPJ.</summary>
    internal static string NormalizarChave(string? chave)
    {
        if (string.IsNullOrWhiteSpace(chave))
            return "";
        var limpa = new string(chave.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        return limpa.StartsWith("NFS", StringComparison.Ordinal) && limpa.Length == 53
            ? limpa[3..]
            : limpa;
    }
}
