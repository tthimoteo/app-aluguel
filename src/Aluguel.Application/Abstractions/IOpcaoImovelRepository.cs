using Aluguel.Domain.Imoveis;

namespace Aluguel.Application.Abstractions;

/// <summary>Valores de Finalidade e Área (setor) cadastrados pelo usuário, por locador.</summary>
public interface IOpcaoImovelRepository
{
    Task<IReadOnlyList<OpcaoImovel>> ListarAsync(Guid clienteId, CancellationToken ct = default);

    void Adicionar(OpcaoImovel opcao);
}
