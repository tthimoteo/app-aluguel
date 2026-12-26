using Aluguel.Application.Abstractions;
using Aluguel.Application.Common.Acesso;
using MediatR;

namespace Aluguel.Application.Relatorios.ObterPainelRelatorios;

public sealed record ObterPainelRelatoriosQuery(
    int? Ano = null,
    int? Mes = null,
    DateOnly? DataInicio = null,
    DateOnly? DataFim = null,
    Guid? ClienteId = null,
    Guid? ImovelId = null,
    int? DiasAtrasoMinimos = null) : IRequest<RelatorioPainelDto>;

public sealed class ObterPainelRelatoriosQueryHandler(
    IRelatorioRepository relatorios,
    ICurrentUser currentUser,
    IAuthService auth) : IRequestHandler<ObterPainelRelatoriosQuery, RelatorioPainelDto>
{
    public async Task<RelatorioPainelDto> Handle(ObterPainelRelatoriosQuery request, CancellationToken cancellationToken)
    {
        var clienteId = await EscopoVinculo.ResolverListagemAsync(currentUser, request.ClienteId, auth, cancellationToken);
        if (!currentUser.EhAdministrador && clienteId is null)
            throw new InvalidOperationException("Selecione um cliente no contexto da sessão.");

        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);

        return await relatorios.ObterPainelAsync(
            clienteId,
            request.ImovelId,
            request.Ano,
            request.Mes,
            request.DataInicio,
            request.DataFim,
            request.DiasAtrasoMinimos,
            hoje,
            cancellationToken);
    }
}
