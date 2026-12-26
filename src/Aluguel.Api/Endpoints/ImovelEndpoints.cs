using Aluguel.Application.Abstractions;
using Aluguel.Application.Autorizacao;
using Aluguel.Application.Clientes;
using Aluguel.Application.Common.Acesso;
using Aluguel.Application.Imoveis.AtualizarImovel;
using Aluguel.Application.Imoveis.CriarImovel;
using Aluguel.Application.Imoveis.DefinirCobrancaImovel;
using Aluguel.Application.Imoveis.GestaoOpcoesImovel;
using Aluguel.Application.Imoveis.ListarImoveis;
using Aluguel.Application.Imoveis.ListarOpcoesImovel;
using Aluguel.Application.Imoveis.ObterImovelPorId;
using Aluguel.Application.Imoveis.RemoverImovel;
using Aluguel.Domain.Common;
using Aluguel.Domain.Fiscal;
using Aluguel.Domain.Imoveis;
using MediatR;

namespace Aluguel.Api.Endpoints;

public sealed record CriarImovelRequest(
    Guid? ClienteId,
    string Nome,
    TipoImovel Tipo,
    string? NumeroIptu,
    string? NumeroMatricula,
    EnderecoInput? Endereco,
    string? Finalidade = null,
    string? AreaSetor = null);

public sealed record AtualizarImovelRequest(
    string Nome,
    TipoImovel Tipo,
    string? NumeroIptu,
    string? NumeroMatricula,
    StatusAtivoInativo Status,
    EnderecoInput? Endereco,
    string? Finalidade = null,
    string? AreaSetor = null);

public sealed record DefinirCobrancaImovelRequest(
    string? CompetenciaInicial,
    PropositoLocacao? PropositoLocacao,
    int? DiaVencimentoCobranca,
    decimal? DespesasCondominiais,
    decimal? ValorIptu,
    OpcaoTributariaCbsResidencial? OpcaoTributariaCbs = null);

public sealed record CriarOpcaoImovelRequest(Guid? ClienteId, TipoOpcaoImovel Tipo, string Nome);

public sealed record AtualizarOpcaoImovelRequest(string Nome);

public static class ImovelEndpoints
{
    public static IEndpointRouteBuilder MapImovelEndpoints(this IEndpointRouteBuilder app)
    {
        // Leitura liberada a qualquer perfil autenticado (Analista consulta); escrita: Administrador/Gestor.
        var grupo = app.MapGroup("/api/imoveis")
            .WithTags("Imóveis")
            .RequireAuthorization();

        grupo.MapGet("/", async (Guid? clienteId, string? termo, string? tipo, string? status,
            int? skip, int? take, ISender sender, CancellationToken ct) =>
        {
            TipoImovel? tipoImovel = Enum.TryParse<TipoImovel>(tipo, ignoreCase: true, out var t) ? t : null;
            StatusAtivoInativo? statusFiltro = Enum.TryParse<StatusAtivoInativo>(status, ignoreCase: true, out var s) ? s : null;
            var pagina = await sender.Send(
                new ListarImoveisQuery(clienteId, termo, tipoImovel, statusFiltro, skip ?? 0, take ?? 20), ct);
            return Results.Ok(pagina);
        })
        .WithName("ListarImoveis");

        grupo.MapGet("/opcoes", async (Guid? clienteId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ListarOpcoesImovelQuery(clienteId), ct)))
        .WithName("ListarOpcoesImovel");

        // Gestão dos tipos cadastrados pelo locador (Administrador/Gestor).
        grupo.MapGet("/opcoes/gestao", async (Guid? clienteId, ISender sender, CancellationToken ct) =>
            Results.Ok(await sender.Send(new ListarGestaoOpcoesImovelQuery(clienteId), ct)))
        .WithName("ListarGestaoOpcoesImovel")
        .RequireAuthorization(Politicas.GerenciaCadastros);

        grupo.MapPost("/opcoes", async (CriarOpcaoImovelRequest req, ISender sender, CancellationToken ct) =>
        {
            var dto = await sender.Send(new CriarOpcaoImovelCommand(req.ClienteId, req.Tipo, req.Nome), ct);
            return Results.Created($"/api/imoveis/opcoes/{dto.Id}", dto);
        })
        .WithName("CriarOpcaoImovel")
        .RequireAuthorization(Politicas.GerenciaCadastros);

        grupo.MapPut("/opcoes/{id:guid}", async (Guid id, AtualizarOpcaoImovelRequest req, ISender sender, CancellationToken ct) =>
        {
            var dto = await sender.Send(new AtualizarOpcaoImovelCommand(id, req.Nome), ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        })
        .WithName("AtualizarOpcaoImovel")
        .RequireAuthorization(Politicas.GerenciaCadastros);

        grupo.MapDelete("/opcoes/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var dto = await sender.Send(new RemoverOpcaoImovelCommand(id), ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        })
        .WithName("RemoverOpcaoImovel")
        .RequireAuthorization(Politicas.GerenciaCadastros);

        grupo.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var imovel = await sender.Send(new ObterImovelPorIdQuery(id), ct);
            return imovel is null ? Results.NotFound() : Results.Ok(imovel);
        })
        .WithName("ObterImovelPorId");

        grupo.MapPost("/", async (CriarImovelRequest req, ICurrentUser currentUser,
            IAuthService auth, ISender sender, CancellationToken ct) =>
        {
            // Administrador informa o cliente; Gestor cadastra no informado se for Gestor daquele vínculo.
            var clienteId = await EscopoVinculo.ExigirClienteComAcessoAsync(
                currentUser, req.ClienteId, auth, ct, exigirGestor: true);

            var dto = await sender.Send(new CriarImovelCommand(
                clienteId, req.Nome, req.Tipo, req.NumeroIptu, req.NumeroMatricula, req.Endereco,
                req.Finalidade, req.AreaSetor), ct);
            return Results.Created($"/api/imoveis/{dto.Id}", dto);
        })
        .WithName("CriarImovel")
        .RequireAuthorization(Politicas.GerenciaCadastros);

        grupo.MapPut("/{id:guid}", async (Guid id, AtualizarImovelRequest req, ISender sender, CancellationToken ct) =>
        {
            var dto = await sender.Send(new AtualizarImovelCommand(
                id, req.Nome, req.Tipo, req.NumeroIptu, req.NumeroMatricula, req.Status, req.Endereco,
                req.Finalidade, req.AreaSetor), ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        })
        .WithName("AtualizarImovel")
        .RequireAuthorization(Politicas.GerenciaCadastros);

        grupo.MapPut("/{id:guid}/cobranca", async (Guid id, DefinirCobrancaImovelRequest req, ISender sender, CancellationToken ct) =>
        {
            var dto = await sender.Send(new DefinirCobrancaImovelCommand(
                id,
                req.CompetenciaInicial,
                req.PropositoLocacao,
                req.DiaVencimentoCobranca,
                req.DespesasCondominiais,
                req.ValorIptu,
                req.OpcaoTributariaCbs), ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        })
        .WithName("DefinirCobrancaImovel")
        .RequireAuthorization(Politicas.GerenciaCadastros);

        grupo.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var removido = await sender.Send(new RemoverImovelCommand(id), ct);
            return removido ? Results.NoContent() : Results.NotFound();
        })
        .WithName("RemoverImovel")
        .RequireAuthorization(Politicas.GerenciaCadastros);

        return app;
    }
}
