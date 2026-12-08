namespace Aluguel.Domain.Assinaturas;

/// <summary>
/// Resolve limites efetivos do plano do cliente. No catálogo fixo usa os campos do <see cref="Plano"/>;
/// no Personalizado usa os overrides definidos pelo Administrador no cliente.
/// </summary>
public static class LimitesEfetivosDoPlano
{
    public static bool EhPersonalizado(Plano plano) =>
        string.Equals(plano.Codigo, PlanoCodigo.Personalizado, StringComparison.OrdinalIgnoreCase);

    public static bool EhPersonalizado(string? codigo) =>
        string.Equals(codigo, PlanoCodigo.Personalizado, StringComparison.OrdinalIgnoreCase);

    /// <summary>Máximo de imóveis: override do Personalizado (0 se ainda não configurado) ou limite do catálogo.</summary>
    public static int? MaxImoveis(Plano plano, int? maxImoveisPersonalizado) =>
        EhPersonalizado(plano) ? maxImoveisPersonalizado ?? 0 : plano.MaxImoveis;

    public static bool PermiteNfse(Plano plano, bool? permiteNfsePersonalizado) =>
        EhPersonalizado(plano) ? (permiteNfsePersonalizado ?? false) : plano.PermiteNfse;

    public static bool PermiteMaisImoveis(Plano plano, int? maxImoveisPersonalizado, int totalAtual)
    {
        var max = MaxImoveis(plano, maxImoveisPersonalizado);
        return max is null || totalAtual < max;
    }

    public static bool SuportaUtilizacaoImoveis(Plano plano, int? maxImoveisPersonalizado, int totalAtual)
    {
        var max = MaxImoveis(plano, maxImoveisPersonalizado);
        return max is null || totalAtual <= max;
    }

    public static bool PermiteModuloCobranca(Plano plano, bool? permiteNfsePersonalizado) =>
        PermiteNfse(plano, permiteNfsePersonalizado);
}
