using Aluguel.Application.Abstractions;
using Aluguel.Application.Manutencao.LimparDadosOperacionais;
using Microsoft.EntityFrameworkCore;

namespace Aluguel.Infrastructure.Persistence;

/// <summary>Limpeza destrutiva controlada do banco (uso administrativo pontual).</summary>
public sealed class ManutencaoDadosService(AppDbContext db) : IManutencaoDadosService
{
    public async Task<LimparDadosOperacionaisResultado> LimparDadosOperacionaisAsync(
        CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // Desvincula usuários de clientes (a FK existe mesmo com NULL; TRUNCATE cliente CASCADE
        // apagaria asp_net_users — por isso usamos DELETE/TRUNCATE sem CASCADE no cliente).
        await db.Database.ExecuteSqlRawAsync(
            """UPDATE identity.asp_net_users SET cliente_id = NULL;""", ct);

        await db.Database.ExecuteSqlRawAsync(
            """
            TRUNCATE TABLE
              app.documento_fiscal,
              app.boleto,
              app.pagamento,
              app.despesa,
              app.nota_fiscal_servico,
              app.contrato,
              app.inquilino,
              app.imovel,
              app.opcao_imovel,
              app.pagamento_plano,
              app.auditoria_assinatura,
              app.assinatura,
              app.certificado_digital,
              app.integracao_boleto_cliente,
              app.usuario_cliente,
              app.audit_log
            RESTART IDENTITY CASCADE;
            """, ct);

        // DELETE (não TRUNCATE): Postgres bloqueia TRUNCATE de cliente enquanto existir a FK
        // asp_net_users.cliente_id, mesmo com valores NULL. CASCADE apagaria os users.
        await db.Database.ExecuteSqlRawAsync("""DELETE FROM app.cliente;""", ct);

        await db.Database.ExecuteSqlRawAsync(
            """TRUNCATE TABLE identity.refresh_token RESTART IDENTITY CASCADE;""", ct);

        await db.Database.ExecuteSqlRawAsync(
            """
            DELETE FROM identity.asp_net_users
            WHERE email IS DISTINCT FROM 'admin@aluguel.local';
            """, ct);

        await db.Database.ExecuteSqlRawAsync(
            """
            UPDATE identity.asp_net_users
            SET cliente_id = NULL, status = 'Ativo'
            WHERE email = 'admin@aluguel.local';
            """, ct);

        await db.Database.ExecuteSqlRawAsync(
            """
            DELETE FROM app.tenant t
            WHERE t.subdominio <> 'demo'
              AND NOT EXISTS (SELECT 1 FROM app.cliente c WHERE c.tenant_id = t.id);
            """, ct);

        await tx.CommitAsync(ct);

        var usuarios = await db.Users.AsNoTracking().CountAsync(ct);
        var clientes = await db.Clientes.IgnoreQueryFilters().AsNoTracking().CountAsync(ct);
        var admin = await db.Users.AsNoTracking()
            .Where(u => u.Email == "admin@aluguel.local")
            .Select(u => u.Email)
            .FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException(
                "Limpeza concluída, mas o usuário admin@aluguel.local não foi encontrado.");

        return new LimparDadosOperacionaisResultado(usuarios, clientes, admin);
    }
}
