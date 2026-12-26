using Aluguel.Application.Abstractions;
using Aluguel.Domain.Imoveis;
using Microsoft.EntityFrameworkCore;

namespace Aluguel.Infrastructure.Persistence.Repositories;

/// <summary>Consultas escopadas por tenant via filtro global de <c>db.OpcoesImovel</c> e <c>db.Imoveis</c>.</summary>
public class OpcaoImovelRepository(AppDbContext db) : IOpcaoImovelRepository
{
    public async Task<IReadOnlyList<OpcaoImovel>> ListarAsync(Guid clienteId, CancellationToken ct = default)
    {
        var salvas = await db.OpcoesImovel
            .AsNoTracking()
            .Where(o => o.ClienteId == clienteId)
            .ToListAsync(ct);
        // Inclui as adicionadas nesta unidade de trabalho e ainda não salvas.
        var pendentes = db.ChangeTracker.Entries<OpcaoImovel>()
            .Where(e => e.State == EntityState.Added && e.Entity.ClienteId == clienteId)
            .Select(e => e.Entity);
        return [.. salvas, .. pendentes];
    }

    public Task<OpcaoImovel?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        db.OpcoesImovel.FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<IReadOnlyDictionary<(TipoOpcaoImovel Tipo, string Nome), int>> ContarUsoAsync(
        Guid clienteId, CancellationToken ct = default)
    {
        var imoveis = db.Imoveis.AsNoTracking().Where(i => i.ClienteId == clienteId);
        var finalidades = await imoveis
            .Where(i => i.Finalidade != null)
            .GroupBy(i => i.Finalidade!)
            .Select(g => new { Nome = g.Key, Qtd = g.Count() })
            .ToListAsync(ct);
        var areas = await imoveis
            .Where(i => i.AreaSetor != null)
            .GroupBy(i => i.AreaSetor!)
            .Select(g => new { Nome = g.Key, Qtd = g.Count() })
            .ToListAsync(ct);

        var uso = new Dictionary<(TipoOpcaoImovel, string), int>();
        foreach (var f in finalidades) uso[(TipoOpcaoImovel.Finalidade, f.Nome)] = f.Qtd;
        foreach (var a in areas) uso[(TipoOpcaoImovel.AreaSetor, a.Nome)] = a.Qtd;
        return uso;
    }

    public void Adicionar(OpcaoImovel opcao) => db.OpcoesImovel.Add(opcao);

    public async Task<int> RenomearAsync(OpcaoImovel opcao, string novoNome, CancellationToken ct = default)
    {
        var antigo = opcao.Nome;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        opcao.Renomear(novoNome);
        await db.SaveChangesAsync(ct);
        var afetados = await AtualizarImoveisAsync(opcao, antigo, opcao.Nome, ct);
        await tx.CommitAsync(ct);
        return afetados;
    }

    public async Task<int> RemoverAsync(OpcaoImovel opcao, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.OpcoesImovel.Remove(opcao);
        await db.SaveChangesAsync(ct);
        var afetados = await AtualizarImoveisAsync(opcao, opcao.Nome, null, ct);
        await tx.CommitAsync(ct);
        return afetados;
    }

    public Task<int> SalvarAlteracoesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    // Inclui imóveis removidos logicamente para não deixar o valor antigo órfão.
    private Task<int> AtualizarImoveisAsync(OpcaoImovel opcao, string de, string? para, CancellationToken ct)
    {
        var imoveis = db.Imoveis.IgnoreQueryFilters()
            .Where(i => i.TenantId == opcao.TenantId && i.ClienteId == opcao.ClienteId);
        var agora = DateTimeOffset.UtcNow;
        return opcao.Tipo == TipoOpcaoImovel.Finalidade
            ? imoveis.Where(i => i.Finalidade == de)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.Finalidade, para).SetProperty(i => i.UpdatedAt, agora), ct)
            : imoveis.Where(i => i.AreaSetor == de)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.AreaSetor, para).SetProperty(i => i.UpdatedAt, agora), ct);
    }
}
