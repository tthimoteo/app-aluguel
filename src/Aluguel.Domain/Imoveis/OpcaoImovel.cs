using Aluguel.Domain.Common;

namespace Aluguel.Domain.Imoveis;

/// <summary>Lista de valores do cadastro do imóvel comercial que o usuário pode ampliar.</summary>
public enum TipoOpcaoImovel
{
    Finalidade = 1,
    AreaSetor = 2,
}

/// <summary>
/// Valor de Finalidade ou Área (setor) do imóvel comercial, por locador (cliente).
/// Todo locador começa com os valores de <see cref="OpcoesImovelPadrao"/>, que podem ser
/// editados ou removidos como qualquer outro.
/// </summary>
public class OpcaoImovel : Entity, ITenantOwned
{
    public const int TamanhoMaximoNome = 60;

    public Guid TenantId { get; private set; }
    public Guid ClienteId { get; private set; }
    public TipoOpcaoImovel Tipo { get; private set; }
    public string Nome { get; private set; } = default!;
    /// <summary>Nome normalizado (maiúsculas, espaços simples) para evitar duplicidade.</summary>
    public string NomeChave { get; private set; } = default!;
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;

    private OpcaoImovel() { }

    public OpcaoImovel(Guid tenantId, Guid clienteId, TipoOpcaoImovel tipo, string nome)
    {
        if (!Enum.IsDefined(tipo))
            throw new ArgumentOutOfRangeException(nameof(tipo));
        var limpo = OpcoesImovelPadrao.Normalizar(nome)
                    ?? throw new ArgumentException("Nome da opção é obrigatório.", nameof(nome));

        TenantId = tenantId;
        ClienteId = clienteId;
        Tipo = tipo;
        Nome = limpo;
        NomeChave = OpcoesImovelPadrao.Chave(limpo);
    }

    public void Renomear(string nome)
    {
        var limpo = OpcoesImovelPadrao.Normalizar(nome)
                    ?? throw new ArgumentException("Nome da opção é obrigatório.", nameof(nome));
        Nome = limpo;
        NomeChave = OpcoesImovelPadrao.Chave(limpo);
    }
}

/// <summary>Valores iniciais de Finalidade e Área (setor), copiados para cada locador novo.</summary>
public static class OpcoesImovelPadrao
{
    public static readonly IReadOnlyList<string> Finalidades = ["Loja", "Galpão", "Estoque", "Loja + Estoque"];

    public static readonly IReadOnlyList<string> AreasSetor = ["Térreo", "Galeria", "1º andar"];

    public static IReadOnlyList<string> De(TipoOpcaoImovel tipo) =>
        tipo == TipoOpcaoImovel.Finalidade ? Finalidades : AreasSetor;

    /// <summary>Cópias dos valores iniciais para um locador recém-criado.</summary>
    public static IEnumerable<OpcaoImovel> CriarPara(Guid tenantId, Guid clienteId) =>
        Finalidades.Select(n => new OpcaoImovel(tenantId, clienteId, TipoOpcaoImovel.Finalidade, n))
            .Concat(AreasSetor.Select(n => new OpcaoImovel(tenantId, clienteId, TipoOpcaoImovel.AreaSetor, n)));

    /// <summary>Remove espaços extras; vazio vira <c>null</c>.</summary>
    public static string? Normalizar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        var limpo = string.Join(' ', valor.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        if (limpo.Length > OpcaoImovel.TamanhoMaximoNome)
            throw new ArgumentException(
                $"O valor deve ter no máximo {OpcaoImovel.TamanhoMaximoNome} caracteres.", nameof(valor));
        return limpo;
    }

    public static string Chave(string nome) => nome.ToUpperInvariant();
}
