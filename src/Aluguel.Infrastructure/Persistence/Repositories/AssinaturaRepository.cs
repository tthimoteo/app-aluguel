using Aluguel.Application.Abstractions;
using Aluguel.Domain.Assinaturas;
using Microsoft.EntityFrameworkCore;

namespace Aluguel.Infrastructure.Persistence.Repositories;

public class AssinaturaRepository(AppDbContext db) : IAssinaturaRepository
{
    private static readonly StatusAssinatura[] Vigentes =
    [
        StatusAssinatura.Trial,
        StatusAssinatura.PendentePagamento,
        StatusAssinatura.Ativa,
    ];

    public Task<Assinatura?> ObterVigentePorClienteAsync(Guid clienteId, CancellationToken ct = default) =>
        db.Assinaturas
            .Include(a => a.Pagamentos)
            .FirstOrDefaultAsync(a => a.ClienteId == clienteId && Vigentes.Contains(a.Status), ct);

    public Task<Assinatura?> ObterMaisRecentePorClienteAsync(Guid clienteId, CancellationToken ct = default) =>
        db.Assinaturas
            .Include(a => a.Pagamentos)
            .Where(a => a.ClienteId == clienteId)
            .OrderByDescending(a => a.UpdatedAt)
            .FirstOrDefaultAsync(ct);

    public Task<Assinatura?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        db.Assinaturas.Include(a => a.Pagamentos).FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<PagamentoPlano?> ObterPagamentoPorIdAsync(Guid pagamentoId, CancellationToken ct = default) =>
        db.PagamentosPlano.FirstOrDefaultAsync(p => p.Id == pagamentoId, ct);

    public Task<PagamentoPlano?> ObterPagamentoPorTxIdAsync(string pixTxId, CancellationToken ct = default) =>
        db.PagamentosPlano.FirstOrDefaultAsync(p => p.PixTxId == pixTxId, ct);

    public async Task<Assinatura?> ObterPorPagamentoIdAsync(Guid pagamentoId, CancellationToken ct = default)
    {
        var pagamento = await db.PagamentosPlano.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pagamentoId, ct);
        if (pagamento is null) return null;

        return await db.Assinaturas
            .Include(a => a.Pagamentos)
            .FirstOrDefaultAsync(a => a.Id == pagamento.AssinaturaId, ct);
    }

    public async Task<IReadOnlyList<Assinatura>> ListarParaProcessamentoCicloAsync(
        DateTimeOffset agora, bool forcarTodas, CancellationToken ct = default)
    {
        var query = db.Assinaturas
            .Include(a => a.Pagamentos)
            .Where(a =>
                a.Status == StatusAssinatura.Ativa
                || a.Status == StatusAssinatura.PendentePagamento
                || a.Status == StatusAssinatura.Trial);

        if (!forcarTodas)
        {
            query = query.Where(a =>
                (a.CancelamentoSolicitadoEm != null
                    && a.Status == StatusAssinatura.Ativa
                    && (a.FimCicloPago == null || a.FimCicloPago <= agora))
                || (a.Status == StatusAssinatura.Ativa
                    && a.CancelamentoSolicitadoEm == null
                    && a.ProximaCobranca != null
                    && a.ProximaCobranca <= agora)
                || (a.Status == StatusAssinatura.PendentePagamento
                    && (a.InicioTolerancia != null || a.UpdatedAt != default))
                || (a.Status == StatusAssinatura.Trial
                    && a.DataFimTrial != null
                    && a.DataFimTrial <= agora));
        }

        return await query.OrderBy(a => a.ProximaCobranca).ToListAsync(ct);
    }

    public void Adicionar(Assinatura assinatura) => db.Assinaturas.Add(assinatura);

    public void AdicionarPagamento(PagamentoPlano pagamento) => db.PagamentosPlano.Add(pagamento);

    public void AdicionarAuditoria(AuditoriaAssinatura auditoria) => db.AuditoriasAssinatura.Add(auditoria);

    public Task<int> SalvarAlteracoesAsync(CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);
}
