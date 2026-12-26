using Aluguel.Domain.Imoveis;

namespace Aluguel.Application.Abstractions;

/// <summary>Valores de Finalidade e Área (setor) cadastrados pelo usuário, por locador.</summary>
public interface IOpcaoImovelRepository
{
    Task<IReadOnlyList<OpcaoImovel>> ListarAsync(Guid clienteId, CancellationToken ct = default);

    Task<OpcaoImovel?> ObterPorIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Quantidade de imóveis (não removidos) do locador por valor de Finalidade e de Área (setor).</summary>
    Task<IReadOnlyDictionary<(TipoOpcaoImovel Tipo, string Nome), int>> ContarUsoAsync(
        Guid clienteId, CancellationToken ct = default);

    void Adicionar(OpcaoImovel opcao);

    /// <summary>
    /// Renomeia a opção e troca o valor antigo pelo novo nos imóveis do locador, na mesma transação.
    /// Retorna a quantidade de imóveis alterados.
    /// </summary>
    Task<int> RenomearAsync(OpcaoImovel opcao, string novoNome, CancellationToken ct = default);

    /// <summary>
    /// Remove a opção e deixa em branco o campo correspondente nos imóveis do locador que a usavam,
    /// na mesma transação. Retorna a quantidade de imóveis alterados.
    /// </summary>
    Task<int> RemoverAsync(OpcaoImovel opcao, CancellationToken ct = default);

    Task<int> SalvarAlteracoesAsync(CancellationToken ct = default);
}
