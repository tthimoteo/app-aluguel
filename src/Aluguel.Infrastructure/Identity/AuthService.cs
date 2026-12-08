using System.Security.Cryptography;
using Aluguel.Application.Abstractions;
using Aluguel.Domain.Assinaturas;
using Aluguel.Domain.Clientes;
using Aluguel.Domain.Usuarios;
using Aluguel.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Aluguel.Infrastructure.Identity;

public class AuthService(
    UserManager<AppUser> userManager,
    IJwtTokenService jwt,
    AppDbContext db,
    IOptions<JwtOptions> options) : IAuthService
{
    private const string ErroCredenciais = "E-mail ou senha inválidos.";
    private readonly JwtOptions _options = options.Value;

    public async Task<ResultadoAuth> LoginAsync(string email, string senha, string? ip, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
            return ResultadoAuth.Falha(ErroCredenciais);

        if (await userManager.IsLockedOutAsync(user))
            return ResultadoAuth.Falha("Usuário temporariamente bloqueado por excesso de tentativas.");

        if (user.Status != StatusUsuario.Ativo)
            return ResultadoAuth.Falha("Usuário inativo ou bloqueado.");

        if (!await userManager.CheckPasswordAsync(user, senha))
        {
            await userManager.AccessFailedAsync(user);
            return ResultadoAuth.Falha(ErroCredenciais);
        }

        await userManager.ResetAccessFailedCountAsync(user);
        user.UltimoLogin = DateTimeOffset.UtcNow;
        await userManager.UpdateAsync(user);

        var contexto = await ResolverContextoAsync(user, clienteIdPreferido: null, ct);
        if (!contexto.Ok)
            return ResultadoAuth.Falha(contexto.Mensagem!);

        var tokens = await EmitirTokensAsync(user, contexto.ClienteId, contexto.Roles, ip, revogar: null, ct);
        return ResultadoAuth.Ok(tokens);
    }

    public async Task<ResultadoAuth> RefreshAsync(string refreshToken, string? ip, CancellationToken ct = default)
    {
        var hash = Hash(refreshToken);
        var atual = await db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (atual is null || !atual.Ativo)
            return ResultadoAuth.Falha("Refresh token inválido ou expirado.");

        var user = await userManager.FindByIdAsync(atual.UserId.ToString());
        if (user is null || user.Status != StatusUsuario.Ativo)
            return ResultadoAuth.Falha("Usuário inválido para renovação.");

        var contexto = await ResolverContextoAsync(user, atual.ClienteId, ct);
        if (!contexto.Ok)
            return ResultadoAuth.Falha(contexto.Mensagem!);

        var tokens = await EmitirTokensAsync(user, contexto.ClienteId, contexto.Roles, ip, revogar: atual, ct);
        return ResultadoAuth.Ok(tokens);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        var hash = Hash(refreshToken);
        var atual = await db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (atual is { Ativo: true })
        {
            atual.RevokedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<ResultadoAuth> SelecionarClienteAsync(Guid userId, Guid clienteId, string refreshToken,
        string? ip, CancellationToken ct = default)
    {
        var hash = Hash(refreshToken);
        var atual = await db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (atual is null || !atual.Ativo || atual.UserId != userId)
            return ResultadoAuth.Falha("Refresh token inválido ou expirado.");

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null || user.Status != StatusUsuario.Ativo)
            return ResultadoAuth.Falha("Usuário inválido.");

        var contexto = await ResolverContextoAsync(user, clienteId, ct);
        if (!contexto.Ok)
            return ResultadoAuth.Falha(contexto.Mensagem!);

        var tokens = await EmitirTokensAsync(user, contexto.ClienteId, contexto.Roles, ip, revogar: atual, ct);
        return ResultadoAuth.Ok(tokens);
    }

    public async Task<IReadOnlyList<VinculoClienteDto>> ListarVinculosAsync(Guid userId, CancellationToken ct = default)
    {
        var agora = DateTimeOffset.UtcNow;
        var vinculos = await (
            from v in db.UsuariosClientes.AsNoTracking()
            join c in db.Clientes.AsNoTracking() on v.ClienteId equals c.Id
            join p in db.Planos.AsNoTracking() on c.PlanoId equals p.Id into pj
            from p in pj.DefaultIfEmpty()
            where v.UsuarioId == userId && v.Status == StatusUsuario.Ativo
            orderby c.Nome, c.RazaoSocial
            select new
            {
                v.ClienteId,
                c.Nome,
                c.RazaoSocial,
                Perfil = v.Perfil,
                v.Status,
                ClienteStatus = c.Status,
                PlanoCodigo = p != null ? p.Codigo : null,
                CatalogoPermiteNfse = p != null && p.PermiteNfse,
                OverridePermiteNfse = c.PlanoPermiteNfse,
            }
        ).ToListAsync(ct);

        var resultado = new List<VinculoClienteDto>(vinculos.Count);
        foreach (var x in vinculos)
        {
            var assinatura = await db.Assinaturas.AsNoTracking()
                .Where(a => a.ClienteId == x.ClienteId)
                .OrderByDescending(a => a.UpdatedAt)
                .FirstOrDefaultAsync(ct);

            var nivel = PoliticaAcessoAssinatura.Avaliar(x.ClienteStatus, x.PlanoCodigo, assinatura, agora);
            resultado.Add(new VinculoClienteDto(
                x.ClienteId,
                string.IsNullOrWhiteSpace(x.Nome) ? x.RazaoSocial ?? "" : x.Nome!,
                x.Perfil.ToString(),
                x.Status.ToString(),
                LimitesEfetivosDoPlano.EhPro(x.PlanoCodigo)
                    ? (x.OverridePermiteNfse ?? x.CatalogoPermiteNfse)
                    : x.CatalogoPermiteNfse,
                AcessoRestrito: nivel == NivelAcessoAssinatura.RestritoPagamento,
                MotivoRestricao: nivel == NivelAcessoAssinatura.RestritoPagamento
                    ? PoliticaAcessoAssinatura.Mensagem(nivel, assinatura)
                    : null));
        }

        return resultado;
    }

    private async Task<ContextoAuth> ResolverContextoAsync(AppUser user, Guid? clienteIdPreferido, CancellationToken ct)
    {
        if (user.Perfil == PerfilUsuario.Administrador || await userManager.IsInRoleAsync(user, "Administrador"))
            return ContextoAuth.Admin();

        var vinculos = await db.UsuariosClientes.AsNoTracking()
            .Where(v => v.UsuarioId == user.Id && v.Status == StatusUsuario.Ativo)
            .ToListAsync(ct);

        if (vinculos.Count == 0)
            return ContextoAuth.Falha("Usuário sem cliente ativo.");

        var escolhido = clienteIdPreferido is { } cid
            ? vinculos.FirstOrDefault(v => v.ClienteId == cid)
            : vinculos.FirstOrDefault(v => v.ClienteId == user.ClienteId) ?? vinculos[0];

        if (escolhido is null)
            return ContextoAuth.Falha("Você não está vinculado a este cliente.");

        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.Id == escolhido.ClienteId, ct);
        if (cliente is null)
            return ContextoAuth.Falha("Cliente vinculado não encontrado.");

        string? planoCodigo = null;
        if (cliente.PlanoId is { } planoId)
        {
            planoCodigo = await db.Planos.AsNoTracking()
                .Where(p => p.Id == planoId)
                .Select(p => p.Codigo)
                .FirstOrDefaultAsync(ct);
        }

        var agora = DateTimeOffset.UtcNow;
        var assinatura = await db.Assinaturas
            .Where(a => a.ClienteId == escolhido.ClienteId)
            .OrderByDescending(a => a.UpdatedAt)
            .FirstOrDefaultAsync(ct);

        // Expira trial imediatamente no login (não espera o job horário).
        if (assinatura is { Status: StatusAssinatura.Trial }
            && !PoliticaAcessoAssinatura.TrialValido(assinatura, agora))
        {
            assinatura.ExpirarTrial(agora);
            db.AuditoriasAssinatura.Add(new AuditoriaAssinatura(
                assinatura.TenantId, cliente.Id, EventoAssinatura.Suspensao,
                assinaturaId: assinatura.Id,
                descricao: "Trial expirado no login após 7 dias sem contratação"));
            await db.SaveChangesAsync(ct);
        }

        var nivel = PoliticaAcessoAssinatura.Avaliar(cliente.Status, planoCodigo, assinatura, agora);
        if (nivel == NivelAcessoAssinatura.Negado)
            return ContextoAuth.Falha(PoliticaAcessoAssinatura.Mensagem(nivel, assinatura));

        // RestritoPagamento: login permitido; o middleware limita as rotas (CASO 5).
        return ContextoAuth.Cliente(escolhido.ClienteId, escolhido.Perfil.ToString());
    }

    private async Task<TokensAutenticacao> EmitirTokensAsync(
        AppUser user, Guid? clienteId, IReadOnlyList<string> roles, string? ip, RefreshToken? revogar,
        CancellationToken ct)
    {
        var access = jwt.CreateAccessToken(user.Id, user.Email!, user.Nome, user.TenantId, clienteId, roles);

        var (refreshRaw, refreshHash) = GerarRefreshToken();
        var refreshExpira = DateTimeOffset.UtcNow.AddDays(_options.RefreshTokenDays);

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            ClienteId = clienteId,
            TokenHash = refreshHash,
            ExpiresAt = refreshExpira,
            CreatedByIp = ip,
        });

        if (revogar is not null)
        {
            revogar.RevokedAt = DateTimeOffset.UtcNow;
            revogar.RevokedByIp = ip;
            revogar.ReplacedByTokenHash = refreshHash;
        }

        await db.SaveChangesAsync(ct);

        var clientes = await ListarVinculosAsync(user.Id, ct);
        var usuario = new UsuarioAutenticado(user.Id, user.Email!, user.Nome, user.TenantId, clienteId, roles, clientes);
        return new TokensAutenticacao(access.Token, access.ExpiresAtUtc, refreshRaw, refreshExpira, usuario);
    }

    private static (string raw, string hash) GerarRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        var raw = Base64UrlEncode(bytes);
        return (raw, Hash(raw));
    }

    private static string Hash(string value)
    {
        var bytes = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private readonly record struct ContextoAuth(bool Ok, string? Mensagem, Guid? ClienteId, IReadOnlyList<string> Roles)
    {
        public static ContextoAuth Admin() => new(true, null, null, ["Administrador"]);
        public static ContextoAuth Cliente(Guid clienteId, string perfil) => new(true, null, clienteId, [perfil]);
        public static ContextoAuth Falha(string mensagem) => new(false, mensagem, null, []);
    }
}
