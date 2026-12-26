using Aluguel.Application.Abstractions;
using Aluguel.Domain.Imoveis;
using Microsoft.EntityFrameworkCore;

namespace Aluguel.Infrastructure.Persistence.Repositories;

/// <summary>Consultas escopadas por tenant via filtro global de <c>db.OpcoesImovel</c>.</summary>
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

    public void Adicionar(OpcaoImovel opcao) => db.OpcoesImovel.Add(opcao);
}
