using Aluguel.Domain.Common;

namespace Aluguel.Domain.Assinaturas;

/// <summary>Códigos dos planos comerciais (especificação §3).</summary>
public static class PlanoCodigo
{
    public const string Trial = "TRIAL";
    public const string Basico = "BASICO";
    public const string Intermediario = "INTERMEDIARIO";
    public const string Avancado = "AVANCADO";
    public const string Pro = "PRO";
    /// <summary>Plano alocado somente pelo Administrador, com limites definidos por cliente.</summary>
    public const string Personalizado = "PERSONALIZADO";
}

/// <summary>Plano de assinatura do SaaS. Limites nulos significam "ilimitado/sob consulta" (Pro).</summary>
public class Plano : Entity
{
    public string Codigo { get; private set; } = default!;
    public string Nome { get; private set; } = default!;
    public int? MaxImoveis { get; private set; }
    public int? MaxUsuarios { get; private set; }
    public bool PermiteNfse { get; private set; }
    /// <summary>Geração de boleto bancário de cobrança de aluguel (Avançado/Pro).</summary>
    public bool PermiteBoleto { get; private set; }
    public int TrialDias { get; private set; }
    public decimal? ValorMensal { get; private set; }
    public bool Ativo { get; private set; } = true;
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;

    private Plano() { }

    public Plano(Guid id, string codigo, string nome, int? maxImoveis, int? maxUsuarios,
        bool permiteNfse, int trialDias, decimal? valorMensal, bool permiteBoleto = false)
    {
        Id = id;
        Codigo = codigo;
        Nome = nome;
        MaxImoveis = maxImoveis;
        MaxUsuarios = maxUsuarios;
        PermiteNfse = permiteNfse;
        PermiteBoleto = permiteBoleto;
        TrialDias = trialDias;
        ValorMensal = valorMensal;
    }

    /// <summary>Indica se o cliente pode cadastrar mais um imóvel dado o total atual.</summary>
    public bool PermiteMaisImoveis(int totalAtual) => MaxImoveis is null || totalAtual < MaxImoveis;

    /// <summary>Indica se o cliente pode cadastrar mais um usuário dado o total atual.</summary>
    public bool PermiteMaisUsuarios(int totalAtual) => MaxUsuarios is null || totalAtual < MaxUsuarios;

    /// <summary>Utilização atual de imóveis cabe no plano (downgrade — CASO 2).</summary>
    public bool SuportaUtilizacaoImoveis(int totalAtual) => MaxImoveis is null || totalAtual <= MaxImoveis;

    /// <summary>Utilização atual de usuários cabe no plano (downgrade — CASO 2).</summary>
    public bool SuportaUtilizacaoUsuarios(int totalAtual) => MaxUsuarios is null || totalAtual <= MaxUsuarios;

    /// <summary>
    /// Módulo Cobrança (histórico + emissão de NFS-e): liberado quando o plano permite NFS-e.
    /// Boleto é flag à parte (<see cref="PermiteBoleto"/>).
    /// </summary>
    public bool PermiteModuloCobranca => PermiteNfse;
}
