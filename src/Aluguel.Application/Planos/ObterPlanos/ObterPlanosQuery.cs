using Aluguel.Application.Abstractions;
using Aluguel.Domain.Assinaturas;
using MediatR;

namespace Aluguel.Application.Planos.ObterPlanos;

/// <summary>
/// Lista planos ativos. Personalizado só entra quando <paramref name="IncluirSomenteAdministrador"/> é true.
/// </summary>
public sealed record ObterPlanosQuery(bool IncluirSomenteAdministrador = false)
    : IRequest<IReadOnlyList<PlanoDto>>;

public sealed class ObterPlanosQueryHandler(IPlanoRepository repositorio)
    : IRequestHandler<ObterPlanosQuery, IReadOnlyList<PlanoDto>>
{
    public async Task<IReadOnlyList<PlanoDto>> Handle(ObterPlanosQuery request, CancellationToken cancellationToken)
    {
        var planos = await repositorio.ListarAtivosAsync(cancellationToken);
        return planos
            .Where(p => request.IncluirSomenteAdministrador || !LimitesEfetivosDoPlano.EhPersonalizado(p))
            .Select(p => new PlanoDto(
                p.Id, p.Codigo, p.Nome, p.MaxImoveis, p.MaxUsuarios,
                p.PermiteNfse, p.PermiteBoleto, p.TrialDias, p.ValorMensal,
                SomenteAdministrador: LimitesEfetivosDoPlano.EhPersonalizado(p)))
            .ToList();
    }
}
