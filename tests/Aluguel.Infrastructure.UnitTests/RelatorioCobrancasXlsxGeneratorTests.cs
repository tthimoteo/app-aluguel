using Aluguel.Application.Relatorios;
using Aluguel.Domain.Imoveis;
using Aluguel.Infrastructure.Integrations.Relatorios;
using ClosedXML.Excel;
using FluentAssertions;
using Xunit;

namespace Aluguel.Infrastructure.UnitTests;

public class RelatorioCobrancasXlsxGeneratorTests
{
    private static LinhaRelatorioCobrancaDto Linha(string imovel, decimal valor, decimal? pago, string status) => new(
        Guid.NewGuid(), "01/2027", new DateOnly(2027, 1, 10), Guid.NewGuid(), "Cliente Alpha", Guid.NewGuid(),
        imovel, "Galpao", "Loja", "Térreo", "Fulano", valor, 12.34m, 0.12m, pago,
        pago is null ? null : new DateOnly(2027, 1, 8), status);

    [Fact]
    public void Gera_planilha_com_cabecalho_linhas_e_total_ao_final()
    {
        var itens = new List<LinhaRelatorioCobrancaDto>
        {
            Linha("Galpão 1", 1000m, 1000m, "Pago"),
            Linha("Galpão 2", 550.50m, null, "Atrasado"),
        };
        var filtro = new RelatorioCobrancasFiltroDto(
            new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31), null, TipoImovel.Galpao, "Loja", null, null);
        var relatorio = new RelatorioCobrancasDto(filtro, itens, RelatorioCobrancasDto.Somar(itens), [], []);

        var bytes = new RelatorioCobrancasXlsxGenerator().Gerar(relatorio, DateTimeOffset.UtcNow);

        using var wb = new XLWorkbook(new MemoryStream(bytes));
        var ws = wb.Worksheet("Cobranças");
        ws.Cell(1, 1).GetString().Should().Be("Competência");
        ws.Cell(1, 10).GetString().Should().Be("Valor faturado");
        ws.Cell(2, 4).GetString().Should().Be("Galpão 1");
        ws.Cell(2, 5).GetString().Should().Be("Galpão");
        ws.Cell(2, 2).GetDateTime().Should().Be(new DateTime(2027, 1, 10));
        ws.Cell(3, 13).IsEmpty().Should().BeTrue();

        ws.Cell(4, 1).GetString().Should().Be("Total (2 cobranças)");
        ws.Cell(4, 10).GetValue<decimal>().Should().Be(1550.50m);
        ws.Cell(4, 11).GetValue<decimal>().Should().Be(24.68m);
        ws.Cell(4, 12).GetValue<decimal>().Should().Be(0.24m);
        ws.Cell(4, 13).GetValue<decimal>().Should().Be(1000m);
        ws.Cell(4, 10).Style.NumberFormat.Format.Should().Contain("R$");
        ws.LastRowUsed()!.RowNumber().Should().Be(4);

        var filtros = wb.Worksheet("Filtros");
        filtros.Cell(3, 2).GetString().Should().Be("01/01/2027 a 31/01/2027");
        filtros.Cell(5, 2).GetString().Should().Be("Galpão");
    }

    [Fact]
    public void Lista_vazia_gera_apenas_total_zerado()
    {
        var filtro = new RelatorioCobrancasFiltroDto(null, null, null, null, null, null, StatusCobrancaRelatorio.Pago);
        var relatorio = new RelatorioCobrancasDto(filtro, [], RelatorioCobrancasDto.Somar([]), [], []);

        using var wb = new XLWorkbook(new MemoryStream(new RelatorioCobrancasXlsxGenerator().Gerar(relatorio, DateTimeOffset.UtcNow)));
        var ws = wb.Worksheet("Cobranças");
        ws.Cell(2, 1).GetString().Should().Be("Total (0 cobranças)");
        ws.Cell(2, 10).GetValue<decimal>().Should().Be(0m);
    }
}
