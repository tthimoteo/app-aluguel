using Aluguel.Domain.Assinaturas;
using Aluguel.Domain.Clientes;
using Aluguel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Aluguel.Api.Middleware;

/// <summary>
/// CASO 5: com assinatura suspensa/trial expirado/pagamento vencido, bloqueia a API
/// exceto Auth, planos, assinaturas e cadastro do próprio cliente (Minha Conta).
/// </summary>
public sealed class AssinaturaSuspensaGuardMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AppDbContext db)
    {
        var user = context.User;
        if (user.Identity?.IsAuthenticated != true
            || user.IsInRole("Administrador")
            || RotaLiberada(context.Request.Path))
        {
            await next(context);
            return;
        }

        var clienteClaim = user.FindFirst("cliente_id")?.Value;
        if (!Guid.TryParse(clienteClaim, out var clienteId))
        {
            await next(context);
            return;
        }

        var cliente = await db.Clientes.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == clienteId, context.RequestAborted);
        if (cliente is null)
        {
            await next(context);
            return;
        }

        string? planoCodigo = null;
        if (cliente.PlanoId is { } planoId)
        {
            planoCodigo = await db.Planos.AsNoTracking()
                .Where(p => p.Id == planoId)
                .Select(p => p.Codigo)
                .FirstOrDefaultAsync(context.RequestAborted);
        }

        var assinatura = await db.Assinaturas
            .AsNoTracking()
            .Where(a => a.ClienteId == clienteId)
            .OrderByDescending(a => a.UpdatedAt)
            .FirstOrDefaultAsync(context.RequestAborted);

        var nivel = PoliticaAcessoAssinatura.Avaliar(
            cliente.Status, planoCodigo, assinatura, DateTimeOffset.UtcNow);

        if (nivel == NivelAcessoAssinatura.Pleno)
        {
            await next(context);
            return;
        }

        if (nivel == NivelAcessoAssinatura.Negado)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new
            {
                erro = PoliticaAcessoAssinatura.Mensagem(nivel, assinatura),
                codigo = "CLIENTE_INATIVO",
            });
            return;
        }

        context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
        await context.Response.WriteAsJsonAsync(new
        {
            erro = PoliticaAcessoAssinatura.Mensagem(nivel, assinatura),
            codigo = "ASSINATURA_SUSPENSA",
        });
    }

    private static bool RotaLiberada(PathString path)
    {
        var p = path.Value ?? "";
        if (p.StartsWith("/health", StringComparison.OrdinalIgnoreCase))
            return true;
        if (p.StartsWith("/api/auth", StringComparison.OrdinalIgnoreCase))
            return true;
        if (p.StartsWith("/api/planos", StringComparison.OrdinalIgnoreCase))
            return true;
        if (p.StartsWith("/api/assinaturas", StringComparison.OrdinalIgnoreCase))
            return true;
        // Minha Conta: leitura/atualização do próprio cliente e certificado A1.
        if (p.StartsWith("/api/clientes", StringComparison.OrdinalIgnoreCase))
            return true;
        if (p.StartsWith("/api/certificados", StringComparison.OrdinalIgnoreCase))
            return true;
        if (p.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase))
            return true;
        return false;
    }
}
