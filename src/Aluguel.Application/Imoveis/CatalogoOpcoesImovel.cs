using Aluguel.Application.Abstractions;
using Aluguel.Domain.Imoveis;

namespace Aluguel.Application.Imoveis;

/// <summary>Opções de Finalidade e Área (setor) disponíveis para o locador (padrão + cadastradas).</summary>
public sealed record OpcoesImovelDto(IReadOnlyList<string> Finalidades, IReadOnlyList<string> AreasSetor);

/// <summary>
/// Junta os valores padrão com os cadastrados pelo locador e registra valores novos
/// informados no cadastro do imóvel. A gravação ocorre no mesmo <c>SaveChanges</c> do imóvel.
/// </summary>
public sealed class CatalogoOpcoesImovel(IOpcaoImovelRepository repositorio)
{
    public async Task<OpcoesImovelDto> ListarAsync(Guid clienteId, CancellationToken ct = default)
    {
        var cadastradas = await repositorio.ListarAsync(clienteId, ct);
        return new OpcoesImovelDto(
            Combinar(TipoOpcaoImovel.Finalidade, cadastradas),
            Combinar(TipoOpcaoImovel.AreaSetor, cadastradas));
    }

    /// <summary>
    /// Devolve o valor com a grafia já existente (padrão ou cadastrada) ou registra um novo.
    /// Vazio retorna <c>null</c>.
    /// </summary>
    public async Task<string?> ResolverAsync(
        Guid tenantId, Guid clienteId, TipoOpcaoImovel tipo, string? valor, CancellationToken ct = default)
    {
        var limpo = OpcoesImovelPadrao.Normalizar(valor);
        if (limpo is null) return null;
        var chave = OpcoesImovelPadrao.Chave(limpo);

        var padrao = OpcoesImovelPadrao.De(tipo).FirstOrDefault(p => OpcoesImovelPadrao.Chave(p) == chave);
        if (padrao is not null) return padrao;

        var existente = (await repositorio.ListarAsync(clienteId, ct))
            .FirstOrDefault(o => o.Tipo == tipo && o.NomeChave == chave);
        if (existente is not null) return existente.Nome;

        var nova = new OpcaoImovel(tenantId, clienteId, tipo, limpo);
        repositorio.Adicionar(nova);
        return nova.Nome;
    }

    private static IReadOnlyList<string> Combinar(TipoOpcaoImovel tipo, IReadOnlyList<OpcaoImovel> cadastradas)
    {
        var padrao = OpcoesImovelPadrao.De(tipo);
        var chavesPadrao = padrao.Select(OpcoesImovelPadrao.Chave).ToHashSet();
        var extras = cadastradas
            .Where(o => o.Tipo == tipo && !chavesPadrao.Contains(o.NomeChave))
            .Select(o => o.Nome)
            .OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase);
        return [.. padrao, .. extras];
    }
}
