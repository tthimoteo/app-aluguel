using Aluguel.Application.Abstractions;
using Aluguel.Application.Auditoria;
using Aluguel.Application.Common.Acesso;
using Aluguel.Application.Usuarios;
using Aluguel.Domain.Auditoria;
using MediatR;

namespace Aluguel.Application.Usuarios.AlterarSenhaUsuario;

/// <summary>
/// Redefine a senha de um usuário. Somente o Administrador (§6).
/// A senha é da identidade e vale para todos os clientes vinculados à pessoa.
/// </summary>
public sealed record AlterarSenhaUsuarioCommand(
    Guid Id,
    Guid? ClienteId,
    string NovaSenha) : IRequest<bool>;

public sealed class AlterarSenhaUsuarioCommandHandler(
    IUsuarioService usuarios,
    ICurrentUser currentUser,
    IAuthService auth,
    IAuditoriaService auditoria)
    : IRequestHandler<AlterarSenhaUsuarioCommand, bool>
{
    public async Task<bool> Handle(AlterarSenhaUsuarioCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.EhAdministrador)
            throw new InvalidOperationException("Somente o Administrador pode alterar a senha de um usuário.");

        var clienteId = await EscopoVinculo.ExigirClienteComAcessoAsync(
            currentUser, request.ClienteId, auth, cancellationToken, exigirGestor: true);

        var existente = await usuarios.ObterPorIdAsync(request.Id, clienteId, cancellationToken);
        if (existente is null || !AcessoUsuarios.PodeGerenciar(currentUser, existente, clienteId))
            return false;

        var ok = await usuarios.RedefinirSenhaAsync(request.Id, request.NovaSenha, cancellationToken);
        if (!ok)
            return false;

        await auditoria.RegistrarAsync(
            AcaoAuditoria.Alteracao, TabelaAuditoria.Usuario, existente.Id, clienteId,
            valoresAntes: null,
            valoresDepois: null,
            resumo: $"Senha redefinida para o usuário «{existente.Nome}»",
            cancellationToken: cancellationToken);

        return true;
    }
}
