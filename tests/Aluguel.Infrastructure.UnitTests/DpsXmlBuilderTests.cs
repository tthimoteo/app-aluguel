using Aluguel.Application.Abstractions;
using Aluguel.Domain.Fiscal;
using Aluguel.Infrastructure.Integrations.NfseNacional;
using FluentAssertions;
using Xunit;

namespace Aluguel.Infrastructure.UnitTests;

public class DpsXmlBuilderTests
{
    [Fact]
    public void MontarId_segue_layout_45_caracteres()
    {
        var id = DpsXmlBuilder.MontarId("3550308", "2", "15809930000168", "1", "100000000000001");
        id.Should().Be("DPS355030821580993000016800001100000000000001");
        id.Should().HaveLength(45);
    }

    [Fact]
    public void ResolverCodigosServico_codigo_longo_usa_padrao_lucrare()
    {
        var opts = new NfseOptions();
        var (nac, mun) = DpsXmlBuilder.ResolverCodigosServico("03158", opts);
        nac.Should().Be(NfseCodigosPadrao.CodigoTributacaoNacional);
        mun.Should().BeNull();
    }

    [Fact]
    public void ResolverCodigosServico_tres_digitos_vira_cTribMun()
    {
        var opts = new NfseOptions();
        var (nac, mun) = DpsXmlBuilder.ResolverCodigosServico("001", opts);
        nac.Should().Be(NfseCodigosPadrao.CodigoTributacaoNacional);
        mun.Should().Be("001");
    }

    [Fact]
    public void ResolverCodigosServico_seis_digitos_e_nacional()
    {
        var opts = new NfseOptions();
        var (nac, mun) = DpsXmlBuilder.ResolverCodigosServico(NfseCodigosPadrao.CodigoTributacaoNacional, opts);
        nac.Should().Be(NfseCodigosPadrao.CodigoTributacaoNacional);
        mun.Should().BeNull();
    }

    [Theory]
    [InlineData("10/2026", "2026-10-01")]
    [InlineData("S01/2026", "2025-12-29")]
    public void Montar_gera_xml_com_codigos_padrao_lucrare_e_ibscbs(string competencia, string dataFiscal)
    {
        var opts = new NfseOptions
        {
            Ambiente = "ProducaoRestrita",
            PercentualTotTribSn = 6.00m,
            IncluirIbsCbs = true,
            EnviarImPrestador = false,
        };

        var pedido = new NfseEmissaoPedido(
            Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            competencia,
            1500.50m,
            $"Aluguel competência {competencia}",
            new NfsePartePrestador(
                "15809930000168", true, "45556059", "PRESTADOR TESTE",
                "11999999999", "prestador@teste.com",
                NfseCodigosPadrao.CodigoTributacaoNacional,
                NfseCodigosPadrao.CodigoIndicadorOperacao,
                NfseCodigosPadrao.ClassificacaoTributaria,
                "SimplesNacional",
                "3550308", "03159070", "Rua Faria Lobato", "137", null, "Vila Santa Clara"),
            new NfseParteTomador(
                "52998224725", false, "Tomador Teste", null,
                "11888888888", "toma@teste.com", "3550308",
                "01310100", "Av Paulista", "1000", null, "Bela Vista"),
            Array.Empty<byte>(),
            "senha",
            new NfseDadosImovel(
                CodigoMunicipioIbge: "3550308",
                Cep: "03159070",
                Logradouro: "Rua Faria Lobato",
                Numero: "137",
                Complemento: null,
                Bairro: "Vila Santa Clara",
                InscricaoImobiliaria: "3458756478",
                CodigoNbs: NfseCodigosPadrao.CodigoNbsResidencial,
                ValorIptu: 115m,
                ValorCondominio: 400m,
                ValorOutrasParcelas: 50m,
                ValorRedutorSocial: 651m));

        var xml = DpsXmlBuilder.Montar(pedido, opts, "100000000000001",
            new DateTimeOffset(2026, 10, 24, 15, 0, 0, TimeSpan.FromHours(-3)), out var idDps);

        idDps.Should().StartWith("DPS3550308");
        xml.Should().Contain($"<dCompet>{dataFiscal}</dCompet>");
        xml.Should().Contain("infDPS");
        xml.Should().Contain("finNFSe>0<");
        xml.Should().Contain("indDest>0<");
        xml.Should().Contain("opSimpNac>3<");
        xml.Should().Contain($"cTribNac>{NfseCodigosPadrao.CodigoTributacaoNacional}<");
        xml.Should().Contain($"cIndOp>{NfseCodigosPadrao.CodigoIndicadorOperacao}<");
        xml.Should().Contain($"cClassTrib>{NfseCodigosPadrao.ClassificacaoTributaria}<");
        xml.Should().Contain($"cNBS>{NfseCodigosPadrao.CodigoNbsResidencial}<");
        xml.Should().Contain("versao=\"1.02\"");
        xml.Should().Contain("IBSCBS");
        xml.Should().Contain("<indFinal>1</indFinal>");
        xml.Should().Contain("gLocacao");
        xml.Should().Contain("pCopropriedade>100.00<");
        xml.Should().Contain("vTotOper>1500.50<");
        xml.Should().NotContain("<IM>");
        xml.Should().Contain("inscImobFisc>3458756478<");
        xml.Should().Contain("<tpAjusteBCLocImoveis>01</tpAjusteBCLocImoveis>");
        xml.Should().Contain("<vAjusteBCLocImoveis>115.00</vAjusteBCLocImoveis>");
        xml.Should().Contain("<tpAjusteBCLocImoveis>03</tpAjusteBCLocImoveis>");
        xml.Should().Contain("<vAjusteBCLocImoveis>400.00</vAjusteBCLocImoveis>");
        xml.Should().Contain("<tpAjusteBCLocImoveis>04</tpAjusteBCLocImoveis>");
        xml.Should().Contain("<vAjusteBCLocImoveis>651.00</vAjusteBCLocImoveis>");
        xml.Should().Contain("<tpAjusteBCLocImoveis>99</tpAjusteBCLocImoveis>");
        xml.Should().Contain("<xTpAjusteBCLocImoveis>Taxa administrativa inclusa na cobranca</xTpAjusteBCLocImoveis>");
        xml.Should().NotContain("emitRepres");
        xml.Should().NotContain("indRepres");
        xml.Should().NotContain("regApIBSCBSSN");
        xml.Should().NotContain("cAtvSN");
        xml.Should().NotContain("<prest><CNPJ>15809930000168</CNPJ><xNome>");
        xml.Should().Contain($"CST>200<");
        xml.Should().Contain("tribISSQN>4<");
        xml.Should().Contain($"Id=\"{idDps}\"");
        xml.IndexOf("finNFSe", StringComparison.Ordinal).Should().BeLessThan(
            xml.IndexOf("cLocEmi", StringComparison.Ordinal));
        // NT 009 release 2: indDest na raiz de infDPS, após toma e antes de serv (E1235).
        xml.IndexOf("</toma>", StringComparison.Ordinal).Should().BeLessThan(
            xml.IndexOf("<indDest>", StringComparison.Ordinal));
        xml.IndexOf("<indDest>", StringComparison.Ordinal).Should().BeLessThan(
            xml.IndexOf("<serv>", StringComparison.Ordinal));
        // indDest não permanece dentro de IBSCBS.
        var ibs = xml[xml.IndexOf("<IBSCBS>", StringComparison.Ordinal)..];
        ibs.Should().NotContain("<indDest>");
        xml.IndexOf("cNBS>", StringComparison.Ordinal).Should().BeLessThan(
            xml.IndexOf("xDescServ>", StringComparison.Ordinal));
        ibs.IndexOf("<cMun>", StringComparison.Ordinal)
            .Should().BeLessThan(ibs.IndexOf("gLocacao>", StringComparison.Ordinal));
        ibs.IndexOf("<indFinal>", StringComparison.Ordinal)
            .Should().BeLessThan(ibs.IndexOf("<cIndOp>", StringComparison.Ordinal));
        NfseSchema.Validar(xml, "DPS_v1.02.xsd").Should().BeEmpty();
    }

    [Fact]
    public void Montar_vTotOper_iguala_vServ_mesmo_com_ibs_cbs_E0433()
    {
        // SEFIN E0433: locação 99.03 exige vServ = vTotOper × pCopropriedade.
        // IBS/CBS entram no total faturado, não em vTotOper.
        var opts = new NfseOptions { Ambiente = "ProducaoRestrita", IncluirIbsCbs = true };
        var pedido = new NfseEmissaoPedido(
            Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            "12/2026",
            ValorServico: 3015m,
            DescricaoServico: "Aluguel",
            Prestador: new NfsePartePrestador(
                "15809930000168", true, null, "PRESTADOR",
                null, null, "990301", "020101", "200027", "SimplesNacional",
                "3550308", "03159070", "Rua A", "1", null, "Centro"),
            Tomador: new NfseParteTomador(
                "52998224725", false, "Tomador", null,
                null, null, "3550308",
                "01310100", "Av Paulista", "1000", null, "Bela Vista"),
            CertificadoPfx: [],
            SenhaCertificado: "senha",
            Imovel: new NfseDadosImovel(
                "3550308", "03159070", "Rua A", "1", null, "Centro",
                "123", NfseCodigosPadrao.CodigoNbsResidencial, ValorRedutorSocial: 651m),
            TributosIbsCbs: new NfseTributosIbsCbs(
                BaseCalculo: 1849m,
                AliquotaCbsOriginalPercentual: 10.4m,
                AliquotaIbsOriginalPercentual: 0.1m,
                PercentualReducaoCbs: 70m,
                PercentualReducaoIbs: 70m,
                AliquotaCbsEfetivaPercentual: 3.12m,
                AliquotaIbsEfetivaPercentual: 0.03m,
                ValorCbs: 57.69m,
                ValorIbs: 0.55m));

        var xml = DpsXmlBuilder.Montar(
            pedido, opts, "100000000000001",
            new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.FromHours(-3)), out _);

        xml.Should().Contain("<vServ>3015.00</vServ>");
        xml.Should().Contain("<vTotOper>3015.00</vTotOper>");
        xml.Should().NotContain("<vTotOper>3073.24</vTotOper>");
    }

    [Fact]
    public void Montar_emissao_usa_municipio_do_emitente_mesmo_com_imovel_em_outra_cidade()
    {
        var opts = new NfseOptions { Ambiente = "ProducaoRestrita", IncluirIbsCbs = true };
        var pedido = new NfseEmissaoPedido(
            Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            "12/2026",
            2000m,
            "Aluguel competência 12/2026",
            new NfsePartePrestador(
                "15809930000168", true, null, "PRESTADOR TESTE",
                null, null, "990301", "020101", "200027", "SimplesNacional",
                "3550308", "03159070", "Rua Faria Lobato", "137", null, "Vila Santa Clara"),
            new NfseParteTomador(
                "52998224725", false, "Tomador Teste", null,
                null, null, "3304557",
                "20040002", "Av Rio Branco", "1", null, "Centro"),
            Array.Empty<byte>(),
            "senha",
            new NfseDadosImovel(
                "3304557", "20040002", "Av Rio Branco", "1", null, "Centro",
                "123", NfseCodigosPadrao.CodigoNbsResidencial));

        var xml = DpsXmlBuilder.Montar(pedido, opts, "100000000000001",
            new DateTimeOffset(2026, 12, 12, 15, 0, 0, TimeSpan.FromHours(-3)), out var idDps);

        idDps.Should().StartWith("DPS3550308");
        xml.Should().Contain("<cLocEmi>3550308</cLocEmi>");
        xml.Should().Contain("<cLocPrestacao>3550308</cLocPrestacao>");
        xml.Should().Contain("<imovel><cMun>3304557</cMun>");
        NfseSchema.Validar(xml, "DPS_v1.02.xsd").Should().BeEmpty();
    }

    [Fact]
    public void Montar_locacao_troca_cIndOp_legado_020201_pelo_020101()
    {
        var opts = new NfseOptions { Ambiente = "ProducaoRestrita", IncluirIbsCbs = true };
        var pedido = new NfseEmissaoPedido(
            Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            "10/2026",
            1500.50m,
            "Aluguel competência 10/2026",
            new NfsePartePrestador(
                "15809930000168", true, null, "PRESTADOR TESTE",
                null, null,
                "990301",
                "020201",
                "200027",
                "SimplesNacional",
                "3550308", "03159070", "Rua Faria Lobato", "137", null, "Vila Santa Clara"),
            new NfseParteTomador(
                "52998224725", false, "Tomador Teste", null,
                null, null, "3550308",
                "01310100", "Av Paulista", "1000", null, "Bela Vista"),
            Array.Empty<byte>(),
            "senha",
            new NfseDadosImovel(
                "3550308", "03159070", "Rua Faria Lobato", "137", "Apto 12", "Vila Santa Clara",
                "3458756478", NfseCodigosPadrao.CodigoNbsResidencial));

        var xml = DpsXmlBuilder.Montar(pedido, opts, "100000000000001",
            new DateTimeOffset(2026, 12, 10, 15, 0, 0, TimeSpan.FromHours(-3)), out _);

        xml.Should().Contain("<cLocEmi>3550308</cLocEmi>");
        xml.Should().Contain("<cTribNac>990301</cTribNac>");
        xml.Should().Contain("<cIndOp>020101</cIndOp>");
        xml.Should().NotContain("<cIndOp>020201</cIndOp>");
        xml.Should().Contain("<xCpl>Apto 12</xCpl>");
        xml.Should().Contain("<CST>200</CST>");
        xml.Should().Contain("<cClassTrib>200027</cClassTrib>");
        xml.Should().Contain("<finNFSe>0</finNFSe>");
        xml.Should().Contain("<indFinal>1</indFinal>");
        NfseSchema.Validar(xml, "DPS_v1.02.xsd").Should().BeEmpty();
    }

    [Fact]
    public void Montar_tomador_pj_marca_indFinal_zero()
    {
        var opts = new NfseOptions { Ambiente = "ProducaoRestrita", IncluirIbsCbs = true };
        var pedido = new NfseEmissaoPedido(
            Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            "10/2026",
            1500.50m,
            "Aluguel comercial",
            new NfsePartePrestador(
                "15809930000168", true, null, "PRESTADOR TESTE",
                null, null,
                NfseCodigosPadrao.CodigoTributacaoNacional,
                NfseCodigosPadrao.CodigoIndicadorOperacao,
                NfseCodigosPadrao.ClassificacaoTributaria,
                "SimplesNacional",
                "3550308", "03159070", "Rua Faria Lobato", "137", null, "Vila Santa Clara"),
            new NfseParteTomador(
                "15809930000168", true, "Tomador PJ", null,
                null, null, "3550308",
                "01310100", "Av Paulista", "1000", null, "Bela Vista"),
            Array.Empty<byte>(),
            "senha",
            new NfseDadosImovel(
                "3550308", "03159070", "Rua Faria Lobato", "137", null, "Vila Santa Clara",
                "IMOB-01", NfseCodigosPadrao.CodigoNbsResidencial));

        var xml = DpsXmlBuilder.Montar(pedido, opts, "100000000000001",
            new DateTimeOffset(2026, 10, 24, 15, 0, 0, TimeSpan.FromHours(-3)), out _);

        xml.Should().Contain("<indFinal>0</indFinal>");
        NfseSchema.Validar(xml, "DPS_v1.02.xsd").Should().BeEmpty();
    }

    [Fact]
    public void Montar_prestador_pf_usa_cpf_sem_inscricao_municipal()
    {
        var opts = new NfseOptions
        {
            Ambiente = "ProducaoRestrita",
            IncluirIbsCbs = true,
            EnviarImPrestador = true, // mesmo com flag ligada, PF não envia IM
        };

        var pedido = new NfseEmissaoPedido(
            Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
            "10/2026",
            2000m,
            "Aluguel competência 10/2026",
            new NfsePartePrestador(
                "12345678901", false, "999999", "LOCADOR PF",
                "11999999999", "pf@teste.com",
                NfseCodigosPadrao.CodigoTributacaoNacional,
                NfseCodigosPadrao.CodigoIndicadorOperacao,
                NfseCodigosPadrao.ClassificacaoTributaria,
                "NaoInformado",
                "3550308", "01310100", "Av Paulista", "100", null, "Bela Vista"),
            new NfseParteTomador(
                "52998224725", false, "Tomador Teste", null,
                null, null, "3550308",
                "01310100", "Av Paulista", "1000", null, "Bela Vista"),
            Array.Empty<byte>(),
            "senha",
            new NfseDadosImovel(
                "3550308", "01310100", "Av Paulista", "100", null, "Bela Vista",
                null, NfseCodigosPadrao.CodigoNbsResidencial));

        var id = NfsePrestadorIdentificacao.DeParte(pedido.Prestador);
        id.Cpf.Should().Be("12345678901");
        id.Cnpj.Should().BeNull();
        id.InscricaoMunicipal.Should().BeNull();

        var xml = DpsXmlBuilder.Montar(pedido, opts, "100000000000001",
            new DateTimeOffset(2026, 10, 24, 15, 0, 0, TimeSpan.FromHours(-3)), out var idDps);

        idDps.Should().StartWith("DPS35503081"); // município + tpInsc CPF
        idDps.Should().Contain("00012345678901"); // CPF com 14 posições no Id
        xml.Should().Contain("<CPF>12345678901</CPF>");
        xml.Should().NotContain("<CNPJ>");
        // Prestador PF: sem IM mesmo com EnviarImPrestador=true e IM preenchida no cadastro.
        xml.Should().NotContain("<IM>");
    }

    [Fact]
    public void GerarNumeroDps_sempre_15_digitos_sem_zero_inicial()
    {
        for (var i = 0; i < 50; i++)
        {
            var n = DpsXmlBuilder.GerarNumeroDps(Guid.NewGuid());
            n.Should().HaveLength(15);
            n[0].Should().NotBe('0');
            n.Should().MatchRegex("^[1-9][0-9]{14}$");
        }
    }

    [Fact]
    public async Task MockProvider_emite_com_sucesso()
    {
        var provider = new MockNfseNacionalProvider();
        var pedido = new NfseEmissaoPedido(
            Guid.NewGuid(), "11/2026", 100m, "Teste",
            new NfsePartePrestador(
                "15809930000168", true, "1", "P", null, null,
                NfseCodigosPadrao.CodigoTributacaoNacional,
                NfseCodigosPadrao.CodigoIndicadorOperacao,
                NfseCodigosPadrao.ClassificacaoTributaria,
                "SimplesNacional", "3550308", null, null, null, null, null),
            new NfseParteTomador("52998224725", false, "T", null, null, null, null, null, null, null, null, null),
            Array.Empty<byte>(), "x");

        var r = await provider.EmitirAsync(pedido);
        r.Sucesso.Should().BeTrue();
        r.XmlNfse.Should().NotBeNullOrEmpty();
        r.ChaveAcesso.Should().NotBeNullOrWhiteSpace();
        r.ChaveAcesso.Should().HaveLength(50);
        var xml = System.Text.Encoding.UTF8.GetString(r.XmlNfse!);
        xml.Should().Contain("versao=\"1.02\"");
        xml.Should().Contain("<indFinal>1</indFinal>");
    }
}
