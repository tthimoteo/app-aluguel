using Aluguel.Application.Abstractions;
using Aluguel.Application.Common.Acesso;
using Aluguel.Domain.Fiscal;
using MediatR;

namespace Aluguel.Application.Cobrancas.ObterCobranca;

public sealed record ObterCobrancaQuery(Guid Id) : IRequest<CobrancaDetalheDto?>;

public sealed class ObterCobrancaQueryHandler(
    ICobrancaRepository cobrancas,
    IClienteRepository clientes,
    IPlanoRepository planos,
    ICurrentUser currentUser,
    IAuthService auth)
    : IRequestHandler<ObterCobrancaQuery, CobrancaDetalheDto?>
{
    public async Task<CobrancaDetalheDto?> Handle(ObterCobrancaQuery request, CancellationToken cancellationToken)
    {
        var detalhe = await cobrancas.ObterDetalheAsync(request.Id, cancellationToken);
        if (detalhe is null
            || detalhe.StatusNfse == nameof(StatusNfse.Cancelada)
            || !await EscopoVinculo.PodeAcessarAsync(currentUser, detalhe.ClienteId, auth, cancellationToken))
            return null;

        await AcessoCobranca.GarantirPlanoPermiteAsync(
            currentUser, clientes, planos, detalhe.ClienteId, cancellationToken);

        return detalhe;
    }
}
