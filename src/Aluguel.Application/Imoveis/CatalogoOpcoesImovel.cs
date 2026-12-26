using Aluguel.Application.Abstractions;
using Aluguel.Domain.Imoveis;

namespace Aluguel.Application.Imoveis;

/// <summary>Opções de Finalidade e Área (setor) do locador.</summary>
public sealed record OpcoesImovelDto(IReadOnlyList<string> Finalidades, IReadOnlyList<string> AreasSetor);

/// <summary>
/// Lista as opções do locador e registra valores novos informados no cadastro do imóvel.
/// A gravação ocorre no mesmo <c>SaveChanges</c> do imóvel.
/// </summary>
public sealed class CatalogoOpcoesImovel(IOpcaoImovelRepository repositorio)
{
    public async Task<OpcoesImovelDto> ListarAsync(Guid clienteId, CancellationToken ct = default)
    {
        var opcoes = await repositorio.ListarAsync(clienteId, ct);
        return new OpcoesImovelDto(Nomes(TipoOpcaoImovel.Finalidade, opcoes), Nomes(TipoOpcaoImovel.AreaSetor, opcoes));
    }

    /// <summary>
    /// Devolve o valor com a grafia já cadastrada para o locador ou registra um novo.
    /// Vazio retorna <c>null</c>.
    /// </summary>
    public async Task<string?> ResolverAsync(
        Guid tenantId, Guid clienteId, TipoOpcaoImovel tipo, string? valor, CancellationToken ct = default)
    {
        var limpo = OpcoesImovelPadrao.Normalizar(valor);
        if (limpo is null) return null;
        var chave = OpcoesImovelPadrao.Chave(limpo);

        var existente = (await repositorio.ListarAsync(clienteId, ct))
            .FirstOrDefault(o => o.Tipo == tipo && o.NomeChave == chave);
        if (existente is not null) return existente.Nome;

        var nova = new OpcaoImovel(tenantId, clienteId, tipo, limpo);
        repositorio.Adicionar(nova);
        return nova.Nome;
    }

    internal static IReadOnlyList<string> Nomes(TipoOpcaoImovel tipo, IReadOnlyList<OpcaoImovel> opcoes) =>
        Ordenar(opcoes.Where(o => o.Tipo == tipo)).Select(o => o.Nome).ToList();

    internal static IEnumerable<OpcaoImovel> Ordenar(IEnumerable<OpcaoImovel> opcoes) =>
        opcoes.OrderBy(o => o.Nome, StringComparer.Create(new System.Globalization.CultureInfo("pt-BR"), ignoreCase: true));
}
