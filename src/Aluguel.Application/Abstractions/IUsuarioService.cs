using Aluguel.Application.Usuarios;
using Aluguel.Domain.Usuarios;

namespace Aluguel.Application.Abstractions;

/// <summary>
/// Porta de acesso aos usuários do cliente (implementada na Infrastructure sobre o ASP.NET Identity).
/// A identidade (e-mail/senha/CPF) é única no tenant; a vinculação a cada cliente é <c>usuario_cliente</c> (CASO 1).
/// </summary>
public interface IUsuarioService
{
    Task<UsuarioDto?> ObterPorIdAsync(Guid id, Guid? clienteId, CancellationToken ct = default);

    /// <param name="status">Status do vínculo com o cliente; <c>null</c> lista todos.</param>
    Task<IReadOnlyList<UsuarioDto>> ListarAsync(Guid clienteId, string? termo,
        int skip, int take, CancellationToken ct = default, StatusUsuario? status = null);

    Task<int> ContarAsync(Guid clienteId, string? termo, CancellationToken ct = default,
        StatusUsuario? status = null);

    /// <summary>Quantidade de vínculos ativos do cliente (limite de plano / CASO 2).</summary>
    Task<int> ContarUsuariosAtivosAsync(Guid clienteId, CancellationToken ct = default);

    Task<bool> EmailEmUsoAsync(string email, Guid? ignorarId, CancellationToken ct = default);

    /// <summary>True se já existe identidade (ASP.NET Identity) com este CPF, em qualquer tenant.</summary>
    Task<bool> CpfIdentidadeEmUsoAsync(string cpf, CancellationToken ct = default);

    Task<bool> CpfEmUsoNoClienteAsync(Guid clienteId, string cpf, Guid? ignorarId, CancellationToken ct = default);

    /// <summary>Localiza a identidade pelo CPF no tenant. <paramref name="clienteId"/> indica se já está neste cliente.</summary>
    Task<UsuarioPorCpfDto?> ObterPorCpfAsync(string cpf, Guid clienteId, CancellationToken ct = default);

    /// <summary>True se o cliente ainda está abaixo do limite de usuários do seu plano (UC002).</summary>
    Task<bool> PodeAdicionarUsuarioAsync(Guid clienteId, CancellationToken ct = default);

    Task<UsuarioDto> CriarAsync(NovoUsuario dados, CancellationToken ct = default);

    Task<UsuarioDto?> AtualizarAsync(Guid id, Guid clienteId, AtualizacaoUsuario dados, CancellationToken ct = default);

    /// <summary>
    /// Redefine a senha da identidade (ASP.NET Identity). Usado pelo Administrador;
    /// a senha é única por pessoa (compartilhada entre vínculos de cliente).
    /// </summary>
    Task<bool> RedefinirSenhaAsync(Guid id, string novaSenha, CancellationToken ct = default);

    /// <summary>Desativa a vinculação com o cliente (Status = Inativo), preservando a identidade.</summary>
    Task<bool> RemoverAsync(Guid id, Guid clienteId, CancellationToken ct = default);
}
