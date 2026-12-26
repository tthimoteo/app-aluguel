using Aluguel.Application.Abstractions;
using Aluguel.Application.Common.Acesso;
using MediatR;

namespace Aluguel.Application.Imoveis.ListarOpcoesImovel;

/// <summary>Finalidades e Áreas (setor) disponíveis para o locador: padrão + cadastradas.</summary>
public sealed record ListarOpcoesImovelQuery(Guid? ClienteId) : IRequest<OpcoesImovelDto>;

public sealed class ListarOpcoesImovelQueryHandler(
    CatalogoOpcoesImovel catalogo,
    ICurrentUser currentUser,
    IAuthService auth)
    : IRequestHandler<ListarOpcoesImovelQuery, OpcoesImovelDto>
{
    public async Task<OpcoesImovelDto> Handle(ListarOpcoesImovelQuery request, CancellationToken cancellationToken)
    {
        var clienteId = await EscopoVinculo.ExigirClienteComAcessoAsync(
            currentUser, request.ClienteId, auth, cancellationToken, exigirGestor: false);
        return await catalogo.ListarAsync(clienteId, cancellationToken);
    }
}
