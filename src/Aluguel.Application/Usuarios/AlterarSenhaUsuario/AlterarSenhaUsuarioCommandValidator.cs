using FluentValidation;

namespace Aluguel.Application.Usuarios.AlterarSenhaUsuario;

public sealed class AlterarSenhaUsuarioCommandValidator : AbstractValidator<AlterarSenhaUsuarioCommand>
{
    public AlterarSenhaUsuarioCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Usuário é obrigatório.");

        RuleFor(x => x.NovaSenha)
            .NotEmpty().WithMessage("A senha é obrigatória.")
            .MinimumLength(10).WithMessage("A senha deve ter ao menos 10 caracteres.");
    }
}
