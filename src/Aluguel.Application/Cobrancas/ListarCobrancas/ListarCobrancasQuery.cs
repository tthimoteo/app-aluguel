using Aluguel.Application.Abstractions;
using Aluguel.Application.Clientes;
using Aluguel.Application.Common.Acesso;
using MediatR;

namespace Aluguel.Application.Cobrancas.ListarCobrancas;

public sealed record ListarCobrancasQuery(
    Guid? ClienteId,
    Guid? ImovelId,
    string? Competencia,
    int Skip = 0,
    int Take = 20,
    bool? Pago = null,
    DateOnly? DataInicio = null,
    DateOnly? DataFim = null) : IRequest<PaginaDto<CobrancaListItemDto>>;

public sealed class ListarCobrancasQueryHandler(
    ICobrancaRepository cobrancas,
    IClienteRepository clientes,
    IPlanoRepository planos,
    ICurrentUser currentUser,
    IAuthService auth)
    : IRequestHandler<ListarCobrancasQuery, PaginaDto<CobrancaListItemDto>>
{
    public async Task<PaginaDto<CobrancaListItemDto>> Handle(ListarCobrancasQuery request, CancellationToken cancellationToken)
    {
        Guid? clienteEscopo;
        IReadOnlyCollection<Guid>? clienteIds = null;

        if (currentUser.EhAdministrador)
        {
            clienteEscopo = request.ClienteId;
        }
        else if (request.ClienteId is { } pedido)
        {
            clienteEscopo = await EscopoVinculo.ResolverListagemAsync(
                currentUser, pedido, auth, cancellationToken);
        }
        else
        {
            clienteEscopo = null;
            if (currentUser.UserId is { } uid)
            {
                var vinculos = await auth.ListarVinculosAsync(uid, cancellationToken);
                clienteIds = vinculos
                    .Where(v => string.Equals(v.Status, "Ativo", StringComparison.OrdinalIgnoreCase))
                    .Select(v => v.ClienteId)
                    .Distinct()
                    .ToList();
            }
            if (clienteIds is null || clienteIds.Count == 0)
                clienteEscopo = currentUser.ClienteId;
        }

        if (!currentUser.EhAdministrador && clienteEscopo is null && (clienteIds is null || clienteIds.Count == 0))
            return new PaginaDto<CobrancaListItemDto>([], 0, request.Skip, request.Take);

        if (clienteEscopo is { } cid)
            await AcessoCobranca.GarantirPlanoPermiteAsync(currentUser, clientes, planos, cid, cancellationToken);

        var skip = Math.Max(0, request.Skip);
        var take = Math.Clamp(request.Take, 1, 100);
        var (itens, total) = await cobrancas.ListarAsync(
            clienteEscopo, request.ImovelId, request.Competencia, skip, take, cancellationToken,
            request.Pago, request.DataInicio, request.DataFim, clienteIds);

        return new PaginaDto<CobrancaListItemDto>(itens, total, skip, take);
    }
}
