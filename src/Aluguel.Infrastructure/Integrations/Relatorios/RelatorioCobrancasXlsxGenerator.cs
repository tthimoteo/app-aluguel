using Aluguel.Application.Abstractions;
using Aluguel.Application.Relatorios;
using ClosedXML.Excel;

namespace Aluguel.Infrastructure.Integrations.Relatorios;

/// <summary>Planilha da aba Cobranças: uma linha por cobrança e, ao final, a linha de totais.</summary>
public sealed class RelatorioCobrancasXlsxGenerator : IRelatorioCobrancasXlsxGenerator
{
    private const string FormatoMoeda = "\"R$\" #,##0.00";
    private const string FormatoData = "dd/mm/yyyy";

    private static readonly string[] Cabecalho =
    [
        "Competência", "Vencimento", "Locador", "Imóvel", "Tipo", "Finalidade", "Área (setor)", "Locatário",
        "Status", "Valor faturado", "CBS", "IBS", "Valor pago", "Data pagamento",
    ];

    // Colunas de valores somadas na linha de totais (1-based).
    private const int ColValorFaturado = 10;
    private const int ColCbs = 11;
    private const int ColIbs = 12;
    private const int ColValorPago = 13;

    public byte[] Gerar(RelatorioCobrancasDto relatorio, DateTimeOffset geradoEm)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Cobranças");

        for (var c = 0; c < Cabecalho.Length; c++)
            ws.Cell(1, c + 1).Value = Cabecalho[c];
        var cab = ws.Range(1, 1, 1, Cabecalho.Length);
        cab.Style.Font.Bold = true;
        cab.Style.Font.FontColor = XLColor.White;
        cab.Style.Fill.BackgroundColor = XLColor.FromHtml("#2C3E50");

        var linha = 2;
        foreach (var i in relatorio.Itens)
        {
            ws.Cell(linha, 1).Value = i.Competencia;
            ws.Cell(linha, 2).Value = i.Vencimento.ToDateTime(TimeOnly.MinValue);
            ws.Cell(linha, 3).Value = i.LocadorNome;
            ws.Cell(linha, 4).Value = i.ImovelNome;
            ws.Cell(linha, 5).Value = RotuloTipo(i.TipoImovel);
            ws.Cell(linha, 6).Value = i.Finalidade ?? "";
            ws.Cell(linha, 7).Value = i.AreaSetor ?? "";
            ws.Cell(linha, 8).Value = i.LocatarioNome ?? "";
            ws.Cell(linha, 9).Value = i.Status;
            ws.Cell(linha, ColValorFaturado).Value = i.ValorFaturado;
            ws.Cell(linha, ColCbs).Value = i.Cbs;
            ws.Cell(linha, ColIbs).Value = i.Ibs;
            if (i.ValorPago is { } pago) ws.Cell(linha, ColValorPago).Value = pago;
            if (i.DataPagamento is { } dp) ws.Cell(linha, 14).Value = dp.ToDateTime(TimeOnly.MinValue);
            linha++;
        }

        var t = relatorio.Totais;
        ws.Cell(linha, 1).Value = $"Total ({t.Quantidade} cobrança{(t.Quantidade == 1 ? "" : "s")})";
        ws.Cell(linha, ColValorFaturado).Value = t.ValorFaturado;
        ws.Cell(linha, ColCbs).Value = t.Cbs;
        ws.Cell(linha, ColIbs).Value = t.Ibs;
        ws.Cell(linha, ColValorPago).Value = t.ValorPago;
        var total = ws.Range(linha, 1, linha, Cabecalho.Length);
        total.Style.Font.Bold = true;
        total.Style.Fill.BackgroundColor = XLColor.FromHtml("#F8F9FA");
        total.Style.Border.TopBorder = XLBorderStyleValues.Thin;

        ws.Range(2, ColValorFaturado, linha, ColValorPago).Style.NumberFormat.Format = FormatoMoeda;
        ws.Range(2, 2, linha, 2).Style.NumberFormat.Format = FormatoData;
        ws.Range(2, 14, linha, 14).Style.NumberFormat.Format = FormatoData;

        if (relatorio.Itens.Count > 0)
            ws.Range(1, 1, linha - 1, Cabecalho.Length).SetAutoFilter();
        ws.SheetView.FreezeRows(1);
        ws.Columns(1, Cabecalho.Length).AdjustToContents(1, linha);

        AdicionarFiltros(wb, relatorio, geradoEm);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static void AdicionarFiltros(XLWorkbook wb, RelatorioCobrancasDto relatorio, DateTimeOffset geradoEm)
    {
        var f = relatorio.Filtro;
        var ws = wb.Worksheets.Add("Filtros");
        var linhas = new (string Campo, string Valor)[]
        {
            ("Relatório", "Cobranças"),
            ("Gerado em (UTC)", geradoEm.ToString("dd/MM/yyyy HH:mm")),
            ("Período (início da competência)", Periodo(f.DataInicio, f.DataFim)),
            ("Locador", f.ClienteId is null ? "Todos" : relatorio.Itens.FirstOrDefault()?.LocadorNome ?? "Selecionado"),
            ("Tipo", f.Tipo is { } tipo ? RotuloTipo(tipo.ToString()) : "Todos"),
            ("Finalidade", f.Finalidade ?? "Todas"),
            ("Área (setor)", f.AreaSetor ?? "Todas"),
            ("Status", f.Status?.ToString() ?? "Todos"),
        };
        for (var i = 0; i < linhas.Length; i++)
        {
            ws.Cell(i + 1, 1).Value = linhas[i].Campo;
            ws.Cell(i + 1, 2).Value = linhas[i].Valor;
        }
        ws.Column(1).Style.Font.Bold = true;
        ws.Columns(1, 2).AdjustToContents();
    }

    private static string Periodo(DateOnly? de, DateOnly? ate) => (de, ate) switch
    {
        (null, null) => "Todo o histórico",
        ({ } d, null) => $"A partir de {d:dd/MM/yyyy}",
        (null, { } a) => $"Até {a:dd/MM/yyyy}",
        ({ } d, { } a) => $"{d:dd/MM/yyyy} a {a:dd/MM/yyyy}",
    };

    private static string RotuloTipo(string tipo) => tipo switch
    {
        "Galpao" => "Galpão",
        _ => tipo,
    };
}
