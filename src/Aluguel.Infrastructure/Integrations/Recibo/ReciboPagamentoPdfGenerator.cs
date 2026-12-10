using System.Globalization;
using Aluguel.Application.Abstractions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Aluguel.Infrastructure.Integrations.Recibo;

/// <summary>Recibo de pagamento em PDF (QuestPDF) para entrega ao inquilino.</summary>
public sealed class ReciboPagamentoPdfGenerator : IReciboPagamentoPdfGenerator
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    static ReciboPagamentoPdfGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Gerar(ReciboPagamentoModelo modelo)
    {
        ArgumentNullException.ThrowIfNull(modelo);

        var valor = modelo.ValorPago.ToString("C", PtBr);
        var data = modelo.DataPagamento.ToString("dd/MM/yyyy", PtBr);
        var inquilino = string.IsNullOrWhiteSpace(modelo.InquilinoNome) ? "—" : modelo.InquilinoNome.Trim();
        var locador = string.IsNullOrWhiteSpace(modelo.LocadorNome) ? "—" : modelo.LocadorNome.Trim();
        var imovel = string.IsNullOrWhiteSpace(modelo.ImovelNome) ? "—" : modelo.ImovelNome.Trim();

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily(Fonts.Arial).FontColor(Colors.Black));

                page.Header().Column(col =>
                {
                    col.Item().Text("LUCRARE").Bold().FontSize(16).FontColor(Color.FromHex("#2C3E50"));
                    col.Item().Text("Recibo de pagamento").FontSize(13).FontColor(Color.FromHex("#DB6838"));
                    col.Item().PaddingTop(6).LineHorizontal(1).LineColor(Color.FromHex("#E9ECEF"));
                });

                page.Content().PaddingTop(16).Column(col =>
                {
                    col.Spacing(10);
                    col.Item().Text(
                        $"Recebemos de {inquilino} a importância de {valor}, " +
                        $"referente à competência {modelo.Competencia} do imóvel {imovel}.");

                    col.Item().PaddingTop(8).Table(t =>
                    {
                        t.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(1);
                            c.RelativeColumn(2);
                        });

                        void Linha(string rotulo, string valorLinha)
                        {
                            t.Cell().PaddingVertical(3).Text(rotulo).FontColor(Colors.Grey.Darken2);
                            t.Cell().PaddingVertical(3).Text(valorLinha).SemiBold();
                        }

                        Linha("Competência", modelo.Competencia);
                        Linha("Data do pagamento", data);
                        Linha("Valor pago", valor);
                        Linha("Locador", locador);
                        Linha("Imóvel", imovel);
                        Linha("Inquilino", inquilino);
                        if (modelo.TemNfseEmitida && modelo.NumeroNfse is { } n)
                            Linha("NFS-e nº", n.ToString(CultureInfo.InvariantCulture));
                    });

                    col.Item().PaddingTop(24).Text(
                        "Este recibo comprova o pagamento da cobrança indicada. " +
                        (modelo.TemNfseEmitida
                            ? "A NFS-e correspondente está disponível em arquivo separado."
                            : "Esta cobrança não emitiu NFS-e."));
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Documento gerado pelo APP Aluguel · Lucrare").FontSize(8).FontColor(Colors.Grey.Medium);
                });
            });
        }).GeneratePdf();
    }
}
