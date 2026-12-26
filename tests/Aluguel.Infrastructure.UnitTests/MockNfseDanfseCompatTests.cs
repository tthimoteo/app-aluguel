using System.Text;
using Aluguel.Application.Abstractions;
using Aluguel.Infrastructure.Integrations.NfseNacional;
using FluentAssertions;
using Xunit;

namespace Aluguel.Infrastructure.UnitTests;

public class MockNfseDanfseCompatTests
{
    [Fact]
    public async Task EmitirAsync_XmlCompativelComDanfse()
    {
        var provider = new MockNfseNacionalProvider();
        var pedido = new NfseEmissaoPedido(
            Guid.NewGuid(),
            "11/2026",
            2500m,
            "Aluguel competência 11/2026",
            new NfsePartePrestador(
                "15809930000168", true, "123", "Prestador", null, null,
                "990301", "020201", "200027", "SimplesNacional", "3550308",
                null, null, null, null, null),
            new NfseParteTomador(
                "28958973870", false, "Tomador", null, null, null,
                "3550308", null, null, null, null, null),
            CertificadoPfx: [],
            SenhaCertificado: "",
            Imovel: new NfseDadosImovel(
                "3550308", "03159070", "Rua Faria Lobato", "137", null, "Vila Santa Clara",
                "3458756478", "110021000"));

        var r = await provider.EmitirAsync(pedido);
        Assert.True(r.Sucesso);
        Assert.NotNull(r.XmlNfse);
        var xml = Encoding.UTF8.GetString(r.XmlNfse!);
        xml.Should().Contain("inscImobFisc>3458756478<");
        var m = NfseDanfseXmlParser.Parse(r.XmlNfse!, r.ChaveAcesso, "11/2026");
        m.DanfseEspecial.Should().BeTrue();
        m.ImovelInscricao.Should().Be("3458756478");
        m.ImovelEndereco.Should().Contain("Faria Lobato");
        var pdf = new NfseDanfsePdfGenerator().Gerar(r.XmlNfse!, r.ChaveAcesso, "11/2026");
        Assert.True(pdf.Length > 1000);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf.AsSpan(0, 4)));
    }

    [Theory]
    [InlineData("12/2026", "3015.00", "R$ 3.015,00", false)] // IBS/CBS só informativos
    [InlineData("03/2027", "3073.24", "R$ 3.073,24", true)]  // 3015 + 57.69 + 0.55
    public async Task EmitirAsync_discrimina_cbs_e_ibs_no_xml_e_total(
        string competencia, string vTotNfXml, string totalDanfse, bool compoeTotal)
    {
        // Espelha o caso do DANFSe anexado: aluguel 2500 + condo 400 + IPTU 115 = 3015;
        // CBS 10,4% e IBS 0,1% só sobre o aluguel.
        var provider = new MockNfseNacionalProvider();
        var pedido = new NfseEmissaoPedido(
            Guid.NewGuid(),
            competencia,
            ValorServico: 3015m,
            DescricaoServico: $"Aluguel competência {competencia}: R$ 2500.00; Condomínio: R$ 400.00; IPTU: R$ 115.00",
            Prestador: new NfsePartePrestador(
                "15809930000168", true, null, "Prestador", null, null,
                "990301", "020201", "200027", "SimplesNacional", "3550308",
                null, null, null, null, null),
            Tomador: new NfseParteTomador(
                "28958973870", false, "Thiago Thimoteo", null, null, null,
                "3550308", null, null, null, null, null),
            CertificadoPfx: [],
            SenhaCertificado: "",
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

        var r = await provider.EmitirAsync(pedido);
        r.Sucesso.Should().BeTrue();
        var xml = Encoding.UTF8.GetString(r.XmlNfse!);
        xml.Should().Contain("<vBC>1849.00</vBC>");
        xml.Should().Contain("<pCBS>10.40</pCBS>");
        xml.Should().Contain("<pRedAliqCBS>70.00</pRedAliqCBS>");
        xml.Should().Contain("<pAliqEfetCBS>3.12</pAliqEfetCBS>");
        xml.Should().Contain("<pIBSUF>0.10</pIBSUF>");
        xml.Should().Contain("<pRedAliqUF>70.00</pRedAliqUF>");
        xml.Should().Contain("<pAliqEfetUF>0.03</pAliqEfetUF>");
        xml.Should().Contain("<vCBS>57.69</vCBS>");
        xml.Should().Contain("<vIBSTot>0.55</vIBSTot>");
        xml.Should().Contain($"<vTotNF>{vTotNfXml}</vTotNF>");
        xml.Should().Contain("<vLiq>3015.00</vLiq>");

        var m = NfseDanfseXmlParser.Parse(r.XmlNfse!, r.ChaveAcesso, competencia);
        m.ValorCbs.Should().Be("R$ 57,69");
        m.ValorTotalIbs.Should().Be("R$ 0,55");
        m.BaseCalculoIbsCbs.Should().Be("R$ 1.849,00");
        m.AliquotaCbs.Should().Be("10,4%");
        m.ReducaoAliqCbs.Should().Be("70%");
        m.AliquotaEfetivaCbs.Should().Be("3,12%");
        m.AliquotaIbsUf.Should().Be("0,1%");
        m.ReducaoAliqIbsUf.Should().Be("70%");
        m.AliquotaEfetivaIbsUf.Should().Be("0,03%");
        m.ValorServico.Should().Be("R$ 3.015,00");
        m.TotalIbsCbs.Should().Be("R$ 58,24");
        m.IbsCbsCompoemTotal.Should().Be(compoeTotal);
        m.ValorTotalNf.Should().Be(totalDanfse);

        var pdf = new NfseDanfsePdfGenerator().Gerar(r.XmlNfse!, r.ChaveAcesso, competencia);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf.AsSpan(0, 4)));
    }
}
