using Aluguel.Application.Abstractions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Aluguel.Infrastructure.Integrations.Cobranca;

public sealed class ListagemCobrancasPdfGenerator : IListagemCobrancasPdfGenerator
{
    static ListagemCobrancasPdfGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Gerar(ListagemCobrancasPdf listagem)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1.4f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(9).FontFamily(Fonts.Arial).FontColor(Colors.Black));

                page.Header().Column(col =>
                {
                    col.Item().Text("LUNNO").Bold().FontSize(16).FontColor(Color.FromHex("#2C3E50"));
                    col.Item().Text("Listagem de cobranças").FontSize(13).FontColor(Color.FromHex("#DB6838"));
                    col.Item().PaddingTop(3).Text(listagem.ResumoFiltros);
                    col.Item().Text($"Gerado em {DateTime.Now:dd/MM/yyyy HH:mm} · {listagem.Total} cobrança(s)");
                    if (listagem.Total > listagem.Itens.Count)
                        col.Item().Text($"PDF limitado às primeiras {listagem.Itens.Count} cobranças.");
                });

                page.Content().PaddingTop(10).Element(content =>
                {
                    if (listagem.Itens.Count == 0)
                    {
                        content.Text("Nenhuma cobrança encontrada para os filtros.");
                        return;
                    }

                    content.Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(2.2f);
                            cols.RelativeColumn(2.2f);
                            cols.RelativeColumn(1.2f);
                            cols.RelativeColumn(1.1f);
                            cols.RelativeColumn(1.3f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background("#34495e").Padding(4).Text("Imóvel").FontColor(Colors.White).Bold();
                            header.Cell().Background("#34495e").Padding(4).Text("Inquilino").FontColor(Colors.White).Bold();
                            header.Cell().Background("#34495e").Padding(4).Text("Competência").FontColor(Colors.White).Bold();
                            header.Cell().Background("#34495e").Padding(4).Text("Pagamento").FontColor(Colors.White).Bold();
                            header.Cell().Background("#34495e").Padding(4).AlignRight().Text("Valor total").FontColor(Colors.White).Bold();
                        });

                        foreach (var item in listagem.Itens)
                        {
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(item.ImovelNome);
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(item.InquilinoNome);
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(item.Competencia);
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(item.Pagamento);
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).AlignRight().Text(item.ValorTotal);
                        }
                    });
                });
            });
        }).GeneratePdf();
    }
}
