using Aluguel.Application.Autorizacao;
using Aluguel.Application.Manutencao.LimparDadosOperacionais;
using MediatR;

namespace Aluguel.Api.Endpoints;

public sealed record LimparDadosOperacionaisRequest(string Confirmacao);

public static class ManutencaoEndpoints
{
    public static IEndpointRouteBuilder MapManutencaoEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/admin/manutencao")
            .WithTags("Manutenção")
            .RequireAuthorization(p => p.RequireRole(Perfis.Administrador));

        grupo.MapPost("/limpar-dados-operacionais", async (
            LimparDadosOperacionaisRequest req, ISender sender, CancellationToken ct) =>
        {
            try
            {
                var resultado = await sender.Send(
                    new LimparDadosOperacionaisCommand(req.Confirmacao), ct);
                return Results.Ok(resultado);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { erro = ex.Message });
            }
        })
        .WithName("LimparDadosOperacionais");

        return app;
    }
}
