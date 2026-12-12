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

    [Fact]
    public async Task EmitirAsync_discrimina_cbs_e_ibs_no_xml_e_total()
    {
        // Espelha o caso do DANFSe anexado: aluguel 2500 + condo 400 + IPTU 115 = 3015;
        // CBS 10,4% e IBS 0,1% só sobre o aluguel.
        var provider = new MockNfseNacionalProvider();
        var pedido = new NfseEmissaoPedido(
            Guid.NewGuid(),
            "12/2026",
            ValorServico: 3015m,
            DescricaoServico: "Aluguel competência 12/2026: R$ 2500.00; Condomínio: R$ 400.00; IPTU: R$ 115.00; CBS: R$ 260.00; IBS: R$ 2.50",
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
                BaseCalculo: 2500m,
                AliquotaCbsPercentual: 10.4m,
                AliquotaIbsPercentual: 0.1m,
                ValorCbs: 260.00m,
                ValorIbs: 2.50m));

        var r = await provider.EmitirAsync(pedido);
        r.Sucesso.Should().BeTrue();
        var xml = Encoding.UTF8.GetString(r.XmlNfse!);
        xml.Should().Contain("<vBC>2500.00</vBC>");
        xml.Should().Contain("<pCBS>10.40</pCBS>");
        xml.Should().Contain("<vCBS>260.00</vCBS>");
        xml.Should().Contain("<vIBSTot>2.50</vIBSTot>");
        xml.Should().Contain("<vTotNF>3277.50</vTotNF>"); // 3015 + 260.00 + 2.50
        xml.Should().Contain("<vLiq>3015.00</vLiq>");

        var m = NfseDanfseXmlParser.Parse(r.XmlNfse!, r.ChaveAcesso, "12/2026");
        m.ValorCbs.Should().Be("R$ 260,00");
        m.ValorTotalIbs.Should().Be("R$ 2,50");
        m.BaseCalculoIbsCbs.Should().Be("R$ 2.500,00");
        m.AliquotaCbs.Should().Be("10,4%");
        m.ValorServico.Should().Be("R$ 3.015,00");
        m.TotalIbsCbs.Should().Be("R$ 262,50");
        m.ValorTotalNf.Should().Be("R$ 3.277,50");
    }
}
