using Aluguel.Infrastructure.Integrations.NfseNacional;
using FluentAssertions;
using Xunit;

namespace Aluguel.Infrastructure.UnitTests;

public class NfseDanfsePdfGeneratorTests
{
    [Fact]
    public void Gerar_a_partir_do_xml_autorizado_sefin_produz_danfse_valido()
    {
        var xml = File.ReadAllBytes(FixturePath("nfse-autorizada-sefin.xml"));
        var gen = new NfseDanfsePdfGenerator();

        var pdf = gen.Gerar(xml);

        pdf.Should().NotBeEmpty();
        pdf.Length.Should().BeGreaterThan(5_000);
        System.Text.Encoding.ASCII.GetString(pdf.AsSpan(0, 5)).Should().Be("%PDF-");
        System.Text.Encoding.ASCII.GetString(pdf).Should().Contain("%%EOF");
    }

    [Fact]
    public void Parser_extrai_campos_obrigatorios_do_xml_autorizado()
    {
        var xml = File.ReadAllBytes(FixturePath("nfse-autorizada-sefin.xml"));
        var m = NfseDanfseXmlParser.Parse(xml, null, null);

        m.ChaveAcesso.Should().StartWith("3550308");
        m.ChaveAcesso.Should().HaveLength(50);
        m.NumeroNfse.Should().Be("1");
        m.Homologacao.Should().BeTrue();
        m.TributacaoNacionalCodigo.Should().Be("990301");
        m.CodigoNbs.Should().Be("110021000");
        m.Cst.Should().Be("200");
        m.ClassificacaoTributaria.Should().Be("200027");
        m.CodigoIndicadorOperacao.Should().Be("020201");
        m.SemIssqn.Should().BeTrue();
        m.Prestador.Documento.Should().Contain("15.809.930");
        m.Tomador.Should().NotBeNull();
        m.Tomador!.Nome.Should().Be("Thiago Thimoteo");
        m.ConsultaPublicaUrl.Should().Contain(m.ChaveAcesso);
        m.DescricaoServico.Should().NotBeNullOrWhiteSpace();
        // Fixture: vLiq=100, vIBS=0.03, vCBS=0.27 → líquido + IBS/CBS = 100.30
        // (SEFIN vTotNF = 100; DANFSe NT 008 soma líquido + tributos)
        m.ValorLiquido.Should().Be("R$ 100,00");
        m.TotalIbsCbs.Should().Be("R$ 0,30");
        m.ValorTotalNf.Should().Be("R$ 100,30");
        m.DanfseEspecial.Should().BeTrue();
        m.ImovelEndereco.Should().Contain("Faria Lobato");
    }

    [Fact]
    public void Parser_preserva_letras_da_chave_alfanumerica()
    {
        const string chave = "355030822158099300001680000000000001261080001AB129";
        var xml = File.ReadAllBytes(FixturePath("nfse-autorizada-sefin.xml"));
        var m = NfseDanfseXmlParser.Parse(xml, chave, null);

        m.ChaveAcesso.Should().Be(chave);
        m.ConsultaPublicaUrl.Should().Contain(chave);
    }

    [Fact]
    public void Gerar_pdf_da_locacao_usa_danfse_especial_v1()
    {
        var xml = File.ReadAllBytes(FixturePath("nfse-autorizada-sefin.xml"));
        var pdf = new NfseDanfsePdfGenerator().Gerar(xml);
        var texto = ExtrairTextoPdf(pdf);

        texto.Should().Contain("DANFSe Especial v1.0");
        texto.Should().Contain("Operação Não Sujeita ao ISSQN");
        texto.Should().Contain("FORNECEDOR");
        texto.Should().NotContain("TRIBUTAÇÃO MUNICIPAL");
    }

    [Fact]
    public void Gerar_xml_vazio_lanca()
    {
        var gen = new NfseDanfsePdfGenerator();
        var act = () => gen.Gerar(Array.Empty<byte>());
        act.Should().Throw<ArgumentException>();
    }

    private static string FixturePath(string name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
        File.Exists(path).Should().BeTrue($"fixture {path} deve existir");
        return path;
    }

    private static string ExtrairTextoPdf(byte[] pdf)
    {
        var tmp = Path.Combine(Path.GetTempPath(), $"danfse-{Guid.NewGuid():N}.pdf");
        File.WriteAllBytes(tmp, pdf);
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "pdftotext",
                Arguments = $"-layout \"{tmp}\" -",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            using var proc = System.Diagnostics.Process.Start(psi);
            proc.Should().NotBeNull();
            var saida = proc!.StandardOutput.ReadToEnd();
            proc.WaitForExit(15_000).Should().BeTrue();
            proc.ExitCode.Should().Be(0);
            return saida;
        }
        finally
        {
            File.Delete(tmp);
        }
    }
}
