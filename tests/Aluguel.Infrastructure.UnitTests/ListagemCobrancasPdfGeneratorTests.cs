using Aluguel.Application.Abstractions;
using Aluguel.Infrastructure.Integrations.Cobranca;
using FluentAssertions;
using Xunit;

namespace Aluguel.Infrastructure.UnitTests;

public class ListagemCobrancasPdfGeneratorTests
{
    [Fact]
    public void Gerar_produz_pdf_da_listagem()
    {
        var gen = new ListagemCobrancasPdfGenerator();
        var pdf = gen.Gerar(new ListagemCobrancasPdf(
            "Situação: pendentes · Período de cobrança: 01/12/2026 a 31/12/2026",
            1,
            [
                new ListagemCobrancaPdfItem(
                    "Apto Rio de Janeiro",
                    "Inquilino Demo",
                    "12/2026",
                    "Pendente",
                    "R$ 2.191,45"),
            ]));

        pdf.Should().NotBeEmpty();
        System.Text.Encoding.ASCII.GetString(pdf.AsSpan(0, 5)).Should().Be("%PDF-");
        System.Text.Encoding.ASCII.GetString(pdf).Should().Contain("%%EOF");
    }
}
