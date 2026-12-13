using Aluguel.Application.Abstractions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Aluguel.Infrastructure.Integrations.Cobranca;

public sealed class FalhasCobrancaPdfGenerator : IFalhasCobrancaPdfGenerator
{
    static FalhasCobrancaPdfGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Gerar(IReadOnlyList<FalhaCobrancaPdfItem> falhas)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.6f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily(Fonts.Arial).FontColor(Colors.Black));

                page.Header().Column(col =>
                {
                    col.Item().Text("LUNNO").Bold().FontSize(16).FontColor(Color.FromHex("#2C3E50"));
                    col.Item().Text("Cobranças não geradas").FontSize(13).FontColor(Color.FromHex("#DB6838"));
                    col.Item().PaddingTop(4).Text($"Gerado em {DateTime.Now:dd/MM/yyyy HH:mm}");
                });

                page.Content().PaddingTop(12).Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(2);
                        cols.RelativeColumn(2);
                        cols.RelativeColumn(1.2f);
                        cols.RelativeColumn(3);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Background("#34495e").Padding(4).Text("Imóvel").FontColor(Colors.White).Bold();
                        header.Cell().Background("#34495e").Padding(4).Text("Inquilino").FontColor(Colors.White).Bold();
                        header.Cell().Background("#34495e").Padding(4).Text("Competência").FontColor(Colors.White).Bold();
                        header.Cell().Background("#34495e").Padding(4).Text("Motivo").FontColor(Colors.White).Bold();
                    });

                    foreach (var falha in falhas)
                    {
                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(falha.ImovelNome);
                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(falha.InquilinoNome);
                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(falha.Competencia);
                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(falha.Motivo);
                    }
                });
            });
        }).GeneratePdf();
    }
}
