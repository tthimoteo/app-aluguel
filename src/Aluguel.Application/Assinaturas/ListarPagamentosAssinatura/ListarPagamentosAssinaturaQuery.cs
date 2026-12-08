using Aluguel.Application.Abstractions;
using Aluguel.Application.Common.Acesso;
using Aluguel.Domain.Assinaturas;
using MediatR;

namespace Aluguel.Application.Assinaturas.ListarPagamentosAssinatura;

public sealed record ListarPagamentosAssinaturaQuery
    : IRequest<ListarPagamentosAssinaturaResultado?>;

public sealed record ListarPagamentosAssinaturaResultado(
    AssinaturaAtualDto Assinatura,
    IReadOnlyList<PagamentoPlanoDto> Pagamentos);

public sealed class ListarPagamentosAssinaturaQueryHandler(
    IAssinaturaRepository assinaturas,
    IClienteRepository clientes,
    IPlanoRepository planos,
    IInterPixProvider pix,
    ICurrentUser currentUser)
    : IRequestHandler<ListarPagamentosAssinaturaQuery, ListarPagamentosAssinaturaResultado?>
{
    public async Task<ListarPagamentosAssinaturaResultado?> Handle(
        ListarPagamentosAssinaturaQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.ClienteId is not { } clienteId)
            return null;
        if (!EscopoCliente.PodeAcessar(currentUser, clienteId))
            return null;

        var cliente = await clientes.ObterPorIdAsync(clienteId, cancellationToken);
        if (cliente is null)
            return null;

        var assinatura = await assinaturas.ObterMaisRecentePorClienteAsync(clienteId, cancellationToken)
            ?? await assinaturas.ObterVigentePorClienteAsync(clienteId, cancellationToken);

        if (assinatura is null)
        {
            if (cliente.PlanoId is null)
                return null;

            var planoSemAssinatura = await planos.ObterPorIdAsync(cliente.PlanoId.Value, cancellationToken);
            var sintetico = new AssinaturaAtualDto(
                Guid.Empty,
                cliente.Id,
                cliente.PlanoId.Value,
                planoSemAssinatura?.Nome ?? "Plano",
                planoSemAssinatura?.Codigo ?? "",
                "SemCiclo",
                planoSemAssinatura?.ValorMensal ?? 0m,
                null,
                null,
                null,
                null,
                null,
                false,
                false);
            return new ListarPagamentosAssinaturaResultado(sintetico, []);
        }

        var plano = await planos.ObterPorIdAsync(assinatura.PlanoId, cancellationToken);
        Plano? agendado = null;
        if (assinatura.PlanoAgendadoId is { } aid)
            agendado = await planos.ObterPorIdAsync(aid, cancellationToken);

        var beneficiario = pix.ObterBeneficiario();
        var planoNomes = new Dictionary<Guid, string>();
        if (plano is not null)
            planoNomes[plano.Id] = plano.Nome;

        var pagamentos = new List<PagamentoPlanoDto>();
        foreach (var p in assinatura.Pagamentos.OrderByDescending(x => x.CreatedAt))
        {
            if (!planoNomes.TryGetValue(p.PlanoDestinoId, out var nomePlano))
            {
                var pl = await planos.ObterPorIdAsync(p.PlanoDestinoId, cancellationToken);
                nomePlano = pl?.Nome ?? "Plano";
                planoNomes[p.PlanoDestinoId] = nomePlano;
            }

            pagamentos.Add(AssinaturaPixHelper.ParaDto(p, clienteId, nomePlano, beneficiario));
        }

        var atual = new AssinaturaAtualDto(
            assinatura.Id,
            assinatura.ClienteId,
            assinatura.PlanoId,
            plano?.Nome ?? "Plano",
            plano?.Codigo ?? "",
            assinatura.Status.ToString(),
            assinatura.ValorMensal,
            assinatura.ProximaCobranca,
            assinatura.FimCicloPago,
            assinatura.PlanoAgendadoId,
            agendado?.Nome,
            assinatura.CancelamentoSolicitadoEm,
            assinatura.CancelamentoPendente,
            assinatura.DowngradeAgendado);

        return new ListarPagamentosAssinaturaResultado(atual, pagamentos);
    }
}
