using System.Globalization;
using System.Text;
using Aluguel.Application.Abstractions;

namespace Aluguel.Infrastructure.Integrations.NfseNacional;

/// <summary>Emissão/cancelamento local simulados (CI / Ambient=Mock) — não chama a SEFIN.</summary>
public sealed class MockNfseNacionalProvider : INfseNacionalProvider
{
    public Task<NfseEmissaoResultado> EmitirAsync(NfseEmissaoPedido pedido, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(pedido);

        var numero = Math.Abs(BitConverter.ToInt64(pedido.NfseId.ToByteArray(), 0) % 900_000) + 100_000;
        // Chave só dígitos para o DANFSe/consulta pública.
        var chave = $"355030822{numero:D20}{DateTime.UtcNow:yyMMddHHmm}";
        if (chave.Length > 50) chave = chave[..50];

        var competencia = pedido.Competencia;
        var dCompet = "2026-11-01";
        if (competencia.Length >= 7
            && int.TryParse(competencia.AsSpan(0, 2), out var mes)
            && int.TryParse(competencia.AsSpan(3, 4), out var ano))
            dCompet = $"{ano:0000}-{mes:00}-01";

        var valorServico = pedido.ValorServico;
        var trib = pedido.TributosIbsCbs;
        var baseCalc = trib?.BaseCalculo ?? valorServico;
        var pCbs = trib?.AliquotaCbsPercentual ?? 0m;
        var pIbs = trib?.AliquotaIbsPercentual ?? 0m;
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
        var cInd = new string((pedido.Prestador.CodigoIndicadorOperacao ?? "020201").Where(char.IsDigit).ToArray());
        if (cInd.Length != 6) cInd = "020201";

        // XML compatível com NfseDanfseXmlParser: IBSCBS discriminado (vBC, alíquotas, vCBS, vIBS).
        var xml = Encoding.UTF8.GetBytes(
            $"""
            <?xml version="1.0" encoding="utf-8"?>
            <NFSe versao="1.01" xmlns="http://www.sped.fazenda.gov.br/nfse">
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
                      <pRedAliqUF>0.00</pRedAliqUF>
                      <pAliqEfetUF>{P(pIbs)}</pAliqEfetUF>
                    </uf>
                    <mun>
                      <pIBSMun>0.00</pIBSMun>
                      <pRedAliqMun>0.00</pRedAliqMun>
                      <pAliqEfetMun>0.00</pAliqEfetMun>
                    </mun>
                    <fed>
                      <pCBS>{P(pCbs)}</pCBS>
                      <pRedAliqCBS>0.00</pRedAliqCBS>
                      <pAliqEfetCBS>{P(pCbs)}</pAliqEfetCBS>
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
                <DPS versao="1.01">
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
                      <cIndOp>{cInd}</cIndOp>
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

        var chave = new string((pedido.ChaveAcesso ?? "").Where(char.IsDigit).ToArray());
        var prot = $"MOCK-CANC-{chave[^Math.Min(8, Math.Max(chave.Length, 1))..]}";
        var xml = Encoding.UTF8.GetBytes(
            $"""<?xml version="1.0" encoding="UTF-8"?><evento xmlns="http://www.sped.fazenda.gov.br/nfse"><infEvento><chNFSe>{pedido.ChaveAcesso}</chNFSe><nProt>{prot}</nProt><tpEvento>e101101</tpEvento></infEvento></evento>""");

        return Task.FromResult(new NfseCancelamentoResultado(
            Sucesso: true,
            Protocolo: prot,
            XmlEvento: xml,
            MensagemErro: null));
    }

    private static string Escape(string s) =>
        System.Security.SecurityElement.Escape(s) ?? s;
}
