using Aluguel.Application.Abstractions;
using Aluguel.Application.Common.Acesso;
using Aluguel.Domain.Assinaturas;
using MediatR;

namespace Aluguel.Application.Assinaturas.GerarCobrancaProximoVencimento;

/// <summary>
/// Gestor gera (ou reutiliza) o QR Code PIX do próximo vencimento / renovação do plano pago.
/// </summary>
public sealed record GerarCobrancaProximoVencimentoCommand
    : IRequest<GerarCobrancaProximoVencimentoResultado>;

public sealed record GerarCobrancaProximoVencimentoResultado(
    Guid AssinaturaId,
    Guid PagamentoId,
    string StatusAssinatura,
    string Mensagem,
    PagamentoPlanoDto Pagamento,
    DateTimeOffset? ProximaCobranca,
    DateTimeOffset? FimCicloPago);

public sealed class GerarCobrancaProximoVencimentoCommandHandler(
    IAssinaturaRepository assinaturas,
    IClienteRepository clientes,
    IPlanoRepository planos,
    IInterPixProvider pix,
    ICurrentUser currentUser,
    TimeProvider clock)
    : IRequestHandler<GerarCobrancaProximoVencimentoCommand, GerarCobrancaProximoVencimentoResultado>
{
    public async Task<GerarCobrancaProximoVencimentoResultado> Handle(
        GerarCobrancaProximoVencimentoCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.ClienteId is not { } clienteId)
            throw new InvalidOperationException("Cliente não resolvido na sessão.");
        if (!EscopoCliente.PodeAcessar(currentUser, clienteId))
            throw new InvalidOperationException("Sem permissão para este cliente.");

        var cliente = await clientes.ObterPorIdAsync(clienteId, cancellationToken)
            ?? throw new InvalidOperationException("Cliente não encontrado.");

        var assinatura = await assinaturas.ObterMaisRecentePorClienteAsync(clienteId, cancellationToken);
        var agora = clock.GetUtcNow();
        var assinaturaNova = false;

        if (assinatura is null)
        {
            if (cliente.PlanoId is null)
                throw new InvalidOperationException("Cliente sem plano para gerar cobrança.");

            var planoCliente = await planos.ObterPorIdAsync(cliente.PlanoId.Value, cancellationToken)
                ?? throw new InvalidOperationException("Plano do cliente não encontrado.");

            if (LimitesEfetivosDoPlano.EhPro(planoCliente)
                || planoCliente.Codigo.Equals(PlanoCodigo.Trial, StringComparison.OrdinalIgnoreCase)
                || planoCliente.ValorMensal is null or <= 0)
            {
                throw new InvalidOperationException(
                    "Somente planos Básico, Intermediário ou Avançado geram cobrança PIX de renovação.");
            }

            assinatura = new Assinatura(
                cliente.TenantId, cliente.Id, planoCliente.Id, planoCliente.ValorMensal.Value,
                StatusAssinatura.PendentePagamento);
            assinaturas.Adicionar(assinatura);
            assinaturaNova = true;
        }

        if (assinatura.CancelamentoPendente)
            throw new InvalidOperationException(
                "Há cancelamento solicitado. Revogue o cancelamento antes de gerar nova cobrança.");

        var plano = await planos.ObterPorIdAsync(assinatura.PlanoId, cancellationToken)
            ?? throw new InvalidOperationException("Plano da assinatura não encontrado.");

        if (LimitesEfetivosDoPlano.EhPro(plano))
            throw new InvalidOperationException(
                "O plano Pro é sob consulta e não gera cobrança PIX automática.");

        if (plano.Codigo.Equals(PlanoCodigo.Trial, StringComparison.OrdinalIgnoreCase)
            || assinatura.Status == StatusAssinatura.Trial)
            throw new InvalidOperationException(
                "No Trial, contrate um plano pago em Minha Conta para gerar cobrança.");

        if (plano.ValorMensal is null or <= 0)
            throw new InvalidOperationException($"Plano {plano.Nome} sem valor mensal para cobrança.");

        var pendente = assinatura.Pagamentos
            .Where(p => p.Status == StatusPagamentoPlano.Pendente)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefault();

        if (pendente is not null && !string.IsNullOrWhiteSpace(pendente.PixCopiaCola))
        {
            var beneficiarioExistente = pix.ObterBeneficiario();
            return new GerarCobrancaProximoVencimentoResultado(
                assinatura.Id,
                pendente.Id,
                assinatura.Status.ToString(),
                "Já existe um PIX pendente para o próximo vencimento.",
                AssinaturaPixHelper.ParaDto(pendente, clienteId, plano.Nome, beneficiarioExistente),
                assinatura.ProximaCobranca,
                assinatura.FimCicloPago);
        }

        if (!assinaturaNova)
        {
            if (assinatura.Status == StatusAssinatura.Ativa)
                assinatura.IniciarRenovacaoAguardandoPagamento(agora);
            else if (assinatura.Status == StatusAssinatura.Suspensa)
                assinatura.PrepararReativacaoAguardandoPagamento(agora);
            else if (assinatura.Status != StatusAssinatura.PendentePagamento)
            {
                throw new InvalidOperationException(
                    $"Não é possível gerar cobrança com assinatura em status {assinatura.Status}.");
            }
        }

        var (pagamento, _) = await AssinaturaPixHelper.CriarCobrancaPixAsync(
            assinatura,
            plano.Id,
            plano.ValorMensal.Value,
            $"Lucrare — renovação plano {plano.Nome} (30 dias)",
            assinaturaJaRastreada: !assinaturaNova,
            assinaturas,
            pix,
            agora,
            cancellationToken);

        assinaturas.AdicionarAuditoria(new AuditoriaAssinatura(
            assinatura.TenantId, clienteId, EventoAssinatura.Renovacao,
            assinaturaId: assinatura.Id,
            novoPlano: plano.Codigo,
            valor: plano.ValorMensal,
            descricao: $"QR Code PIX gerado pelo Gestor para o próximo vencimento (txid {pagamento.PixTxId})"));

        await assinaturas.SalvarAlteracoesAsync(cancellationToken);

        var beneficiario = pix.ObterBeneficiario();
        return new GerarCobrancaProximoVencimentoResultado(
            assinatura.Id,
            pagamento.Id,
            assinatura.Status.ToString(),
            "QR Code PIX gerado para o próximo vencimento. O ciclo de 30 dias reinicia após a confirmação do pagamento.",
            AssinaturaPixHelper.ParaDto(pagamento, clienteId, plano.Nome, beneficiario),
            assinatura.ProximaCobranca,
            assinatura.FimCicloPago);
    }
}
