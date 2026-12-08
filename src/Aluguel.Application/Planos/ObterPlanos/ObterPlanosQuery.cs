using Aluguel.Application.Abstractions;
using MediatR;

namespace Aluguel.Application.Planos.ObterPlanos;

/// <summary>
/// Lista planos ativos. O parâmetro <paramref name="IncluirSomenteAdministrador"/>
/// permanece por compatibilidade da API e não altera o filtro (não há plano exclusivo de admin).
/// </summary>
public sealed record ObterPlanosQuery(bool IncluirSomenteAdministrador = false)
    : IRequest<IReadOnlyList<PlanoDto>>;

public sealed class ObterPlanosQueryHandler(IPlanoRepository repositorio)
    : IRequestHandler<ObterPlanosQuery, IReadOnlyList<PlanoDto>>
{
    public async Task<IReadOnlyList<PlanoDto>> Handle(ObterPlanosQuery request, CancellationToken cancellationToken)
    {
        _ = request.IncluirSomenteAdministrador;
        var planos = await repositorio.ListarAtivosAsync(cancellationToken);
        return planos
            .Select(p => new PlanoDto(
                p.Id, p.Codigo, p.Nome, p.MaxImoveis, p.MaxUsuarios,
                p.PermiteNfse, p.PermiteBoleto, p.TrialDias, p.ValorMensal,
                SomenteAdministrador: false))
            .ToList();
    }
}
