using Aluguel.Application.Abstractions;
using MediatR;

namespace Aluguel.Application.Manutencao.LimparDadosOperacionais;

/// <summary>
/// Apaga dados operacionais (clientes, vínculos, imóveis, cobranças/NF/boletos, usuários não-admin).
/// Mantém Administrador, roles, planos e tenant de catálogo. Somente Administrador.
/// </summary>
public sealed record LimparDadosOperacionaisCommand(string Confirmacao) : IRequest<LimparDadosOperacionaisResultado>;

public sealed record LimparDadosOperacionaisResultado(
    int UsuariosRestantes,
    int ClientesRestantes,
    string AdminEmail);

public sealed class LimparDadosOperacionaisCommandHandler(
    ICurrentUser currentUser,
    IManutencaoDadosService manutencao)
    : IRequestHandler<LimparDadosOperacionaisCommand, LimparDadosOperacionaisResultado>
{
    public const string TextoConfirmacao = "APAGAR-DADOS-OPERACIONAIS";

    public async Task<LimparDadosOperacionaisResultado> Handle(
        LimparDadosOperacionaisCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.EhAdministrador)
            throw new InvalidOperationException("Somente o Administrador pode limpar dados operacionais.");

        if (!string.Equals(request.Confirmacao?.Trim(), TextoConfirmacao, StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"Confirmação inválida. Envie exatamente: {TextoConfirmacao}");

        return await manutencao.LimparDadosOperacionaisAsync(cancellationToken);
    }
}
