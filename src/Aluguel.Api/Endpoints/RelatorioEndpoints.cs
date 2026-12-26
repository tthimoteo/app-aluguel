using Aluguel.Application.Relatorios;
using Aluguel.Application.Relatorios.ListarCobrancasRelatorio;
using Aluguel.Application.Relatorios.ObterPainelRelatorios;
using Aluguel.Domain.Imoveis;
using MediatR;

namespace Aluguel.Api.Endpoints;

public static class RelatorioEndpoints
{
    private static ListarCobrancasRelatorioQuery Filtro(
        DateOnly? dataInicio, DateOnly? dataFim, Guid? clienteId, string? tipo,
        string? finalidade, string? areaSetor, string? status) => new(
        dataInicio,
        dataFim,
        clienteId,
        Enum.TryParse<TipoImovel>(tipo, ignoreCase: true, out var t) ? t : null,
        finalidade,
        areaSetor,
        Enum.TryParse<StatusCobrancaRelatorio>(status, ignoreCase: true, out var s) ? s : null);

    public static IEndpointRouteBuilder MapRelatorioEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/relatorios")
            .WithTags("Relatórios")
            .RequireAuthorization();

        grupo.MapGet("/painel", async (
            int? ano,
            int? mes,
            DateOnly? dataInicio,
            DateOnly? dataFim,
            Guid? clienteId,
            Guid? imovelId,
            int? diasAtrasoMinimos,
            ISender sender,
            CancellationToken ct) =>
        {
            try
            {
                var dto = await sender.Send(new ObterPainelRelatoriosQuery(
                    ano, mes, dataInicio, dataFim, clienteId, imovelId, diasAtrasoMinimos), ct);
                return Results.Ok(dto);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { erro = ex.Message });
            }
        })
        .WithName("ObterPainelRelatorios");

        grupo.MapGet("/cobrancas", async (
            DateOnly? dataInicio, DateOnly? dataFim, Guid? clienteId, string? tipo,
            string? finalidade, string? areaSetor, string? status,
            ISender sender, CancellationToken ct) =>
        {
            var q = Filtro(dataInicio, dataFim, clienteId, tipo, finalidade, areaSetor, status);
            return Results.Ok(await sender.Send(q, ct));
        })
        .WithName("ListarCobrancasRelatorio");

        grupo.MapGet("/cobrancas.xlsx", async (
            DateOnly? dataInicio, DateOnly? dataFim, Guid? clienteId, string? tipo,
            string? finalidade, string? areaSetor, string? status,
            ISender sender, CancellationToken ct) =>
        {
            var q = Filtro(dataInicio, dataFim, clienteId, tipo, finalidade, areaSetor, status);
            var xlsx = await sender.Send(new ExportarCobrancasRelatorioXlsxQuery(q), ct);
            return Results.File(xlsx,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"relatorio-cobrancas-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
        })
        .WithName("ExportarCobrancasRelatorioXlsx");

        return app;
    }
}
