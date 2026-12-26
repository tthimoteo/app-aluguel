using Aluguel.Application.Abstractions;
using Aluguel.Application.Common.Acesso;
using Aluguel.Domain.Imoveis;
using FluentValidation;
using MediatR;

namespace Aluguel.Application.Imoveis.GestaoOpcoesImovel;

/// <summary>Item da gestão: valores padrão (fixos) e cadastrados pelo locador (editáveis).</summary>
public sealed record OpcaoImovelItemDto(Guid? Id, string Tipo, string Nome, bool Padrao, int QuantidadeImoveis);

public sealed record OpcoesImovelGestaoDto(
    IReadOnlyList<OpcaoImovelItemDto> Finalidades,
    IReadOnlyList<OpcaoImovelItemDto> AreasSetor);

public sealed record RemocaoOpcaoImovelDto(int ImoveisAfetados);

// ---------- Listar ----------

public sealed record ListarGestaoOpcoesImovelQuery(Guid? ClienteId) : IRequest<OpcoesImovelGestaoDto>;

public sealed class ListarGestaoOpcoesImovelQueryHandler(
    IOpcaoImovelRepository repositorio,
    ICurrentUser currentUser,
    IAuthService auth)
    : IRequestHandler<ListarGestaoOpcoesImovelQuery, OpcoesImovelGestaoDto>
{
    public async Task<OpcoesImovelGestaoDto> Handle(ListarGestaoOpcoesImovelQuery request, CancellationToken ct)
    {
        var clienteId = await EscopoVinculo.ExigirClienteComAcessoAsync(
            currentUser, request.ClienteId, auth, ct, exigirGestor: true);
        var cadastradas = await repositorio.ListarAsync(clienteId, ct);
        var uso = await repositorio.ContarUsoAsync(clienteId, ct);
        return new OpcoesImovelGestaoDto(
            Montar(TipoOpcaoImovel.Finalidade, cadastradas, uso),
            Montar(TipoOpcaoImovel.AreaSetor, cadastradas, uso));
    }

    private static IReadOnlyList<OpcaoImovelItemDto> Montar(
        TipoOpcaoImovel tipo,
        IReadOnlyList<OpcaoImovel> cadastradas,
        IReadOnlyDictionary<(TipoOpcaoImovel Tipo, string Nome), int> uso)
    {
        int Qtd(string nome) => uso.TryGetValue((tipo, nome), out var q) ? q : 0;
        var padrao = OpcoesImovelPadrao.De(tipo)
            .Select(n => new OpcaoImovelItemDto(null, tipo.ToString(), n, true, Qtd(n)));
        var proprias = cadastradas
            .Where(o => o.Tipo == tipo)
            .OrderBy(o => o.Nome, StringComparer.CurrentCultureIgnoreCase)
            .Select(o => new OpcaoImovelItemDto(o.Id, tipo.ToString(), o.Nome, false, Qtd(o.Nome)));
        return [.. padrao, .. proprias];
    }
}

// ---------- Incluir ----------

public sealed record CriarOpcaoImovelCommand(Guid? ClienteId, TipoOpcaoImovel Tipo, string Nome)
    : IRequest<OpcaoImovelItemDto>;

public sealed class CriarOpcaoImovelCommandValidator : AbstractValidator<CriarOpcaoImovelCommand>
{
    public CriarOpcaoImovelCommandValidator()
    {
        RuleFor(x => x.Tipo).IsInEnum().WithMessage("Tipo inválido.");
        RuleFor(x => x.Nome)
            .NotEmpty().WithMessage("Informe o nome.")
            .MaximumLength(OpcaoImovel.TamanhoMaximoNome)
            .WithMessage($"O nome deve ter no máximo {OpcaoImovel.TamanhoMaximoNome} caracteres.");
    }
}

public sealed class CriarOpcaoImovelCommandHandler(
    IOpcaoImovelRepository repositorio,
    ICurrentUser currentUser,
    ICurrentTenant tenant,
    IAuthService auth)
    : IRequestHandler<CriarOpcaoImovelCommand, OpcaoImovelItemDto>
{
    public async Task<OpcaoImovelItemDto> Handle(CriarOpcaoImovelCommand request, CancellationToken ct)
    {
        var clienteId = await EscopoVinculo.ExigirClienteComAcessoAsync(
            currentUser, request.ClienteId, auth, ct, exigirGestor: true);
        var tenantId = tenant.TenantId
            ?? throw new InvalidOperationException("Tenant não resolvido no token da requisição.");

        var nova = new OpcaoImovel(tenantId, clienteId, request.Tipo, request.Nome);
        await RegrasOpcaoImovel.GarantirNomeLivreAsync(repositorio, clienteId, nova.Tipo, nova.NomeChave, null, ct);

        repositorio.Adicionar(nova);
        await repositorio.SalvarAlteracoesAsync(ct);
        return new OpcaoImovelItemDto(nova.Id, nova.Tipo.ToString(), nova.Nome, false, 0);
    }
}

// ---------- Editar ----------

public sealed record AtualizarOpcaoImovelCommand(Guid Id, string Nome) : IRequest<OpcaoImovelItemDto?>;

public sealed class AtualizarOpcaoImovelCommandValidator : AbstractValidator<AtualizarOpcaoImovelCommand>
{
    public AtualizarOpcaoImovelCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Nome)
            .NotEmpty().WithMessage("Informe o nome.")
            .MaximumLength(OpcaoImovel.TamanhoMaximoNome)
            .WithMessage($"O nome deve ter no máximo {OpcaoImovel.TamanhoMaximoNome} caracteres.");
    }
}

/// <summary>Renomeia a opção; os imóveis do locador que usavam o nome antigo passam a usar o novo.</summary>
public sealed class AtualizarOpcaoImovelCommandHandler(
    IOpcaoImovelRepository repositorio,
    ICurrentUser currentUser,
    IAuthService auth)
    : IRequestHandler<AtualizarOpcaoImovelCommand, OpcaoImovelItemDto?>
{
    public async Task<OpcaoImovelItemDto?> Handle(AtualizarOpcaoImovelCommand request, CancellationToken ct)
    {
        var opcao = await repositorio.ObterPorIdAsync(request.Id, ct);
        if (opcao is null) return null;
        await EscopoVinculo.ExigirClienteComAcessoAsync(currentUser, opcao.ClienteId, auth, ct, exigirGestor: true);

        var chave = OpcoesImovelPadrao.Chave(OpcoesImovelPadrao.Normalizar(request.Nome)
            ?? throw new ArgumentException("Informe o nome."));
        await RegrasOpcaoImovel.GarantirNomeLivreAsync(repositorio, opcao.ClienteId, opcao.Tipo, chave, opcao.Id, ct);

        var afetados = await repositorio.RenomearAsync(opcao, request.Nome, ct);
        return new OpcaoImovelItemDto(opcao.Id, opcao.Tipo.ToString(), opcao.Nome, false, afetados);
    }
}

// ---------- Remover ----------

public sealed record RemoverOpcaoImovelCommand(Guid Id) : IRequest<RemocaoOpcaoImovelDto?>;

/// <summary>Remove sem validar dependências; os imóveis que usavam o valor ficam com o campo em branco.</summary>
public sealed class RemoverOpcaoImovelCommandHandler(
    IOpcaoImovelRepository repositorio,
    ICurrentUser currentUser,
    IAuthService auth)
    : IRequestHandler<RemoverOpcaoImovelCommand, RemocaoOpcaoImovelDto?>
{
    public async Task<RemocaoOpcaoImovelDto?> Handle(RemoverOpcaoImovelCommand request, CancellationToken ct)
    {
        var opcao = await repositorio.ObterPorIdAsync(request.Id, ct);
        if (opcao is null) return null;
        await EscopoVinculo.ExigirClienteComAcessoAsync(currentUser, opcao.ClienteId, auth, ct, exigirGestor: true);

        var afetados = await repositorio.RemoverAsync(opcao, ct);
        return new RemocaoOpcaoImovelDto(afetados);
    }
}

internal static class RegrasOpcaoImovel
{
    public static async Task GarantirNomeLivreAsync(
        IOpcaoImovelRepository repositorio, Guid clienteId, TipoOpcaoImovel tipo, string chave, Guid? ignorarId,
        CancellationToken ct)
    {
        if (OpcoesImovelPadrao.De(tipo).Any(p => OpcoesImovelPadrao.Chave(p) == chave))
            throw new InvalidOperationException("Esse nome já existe entre os valores padrão.");
        var cadastradas = await repositorio.ListarAsync(clienteId, ct);
        if (cadastradas.Any(o => o.Tipo == tipo && o.NomeChave == chave && o.Id != ignorarId))
            throw new InvalidOperationException("Já existe uma opção com esse nome para este locador.");
    }
}
