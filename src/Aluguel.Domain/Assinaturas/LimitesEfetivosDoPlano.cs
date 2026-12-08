namespace Aluguel.Domain.Assinaturas;

/// <summary>
/// Resolve limites efetivos do plano do cliente. No catálogo fixo usa os campos do <see cref="Plano"/>;
/// no Pro usa overrides do Administrador no cliente quando informados, senão o catálogo.
/// </summary>
public static class LimitesEfetivosDoPlano
{
    public static bool EhPro(Plano plano) =>
        string.Equals(plano.Codigo, PlanoCodigo.Pro, StringComparison.OrdinalIgnoreCase);

    public static bool EhPro(string? codigo) =>
        string.Equals(codigo, PlanoCodigo.Pro, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Máximo de imóveis: no Pro, override do Administrador (se houver) ou limite do catálogo;
    /// nos demais planos, sempre o catálogo.
    /// </summary>
    public static int? MaxImoveis(Plano plano, int? maxImoveisOverride) =>
        EhPro(plano) ? maxImoveisOverride ?? plano.MaxImoveis : plano.MaxImoveis;

    public static bool PermiteNfse(Plano plano, bool? permiteNfseOverride) =>
        EhPro(plano) ? (permiteNfseOverride ?? plano.PermiteNfse) : plano.PermiteNfse;

    public static bool PermiteMaisImoveis(Plano plano, int? maxImoveisOverride, int totalAtual)
    {
        var max = MaxImoveis(plano, maxImoveisOverride);
        return max is null || totalAtual < max;
    }

    public static bool SuportaUtilizacaoImoveis(Plano plano, int? maxImoveisOverride, int totalAtual)
    {
        var max = MaxImoveis(plano, maxImoveisOverride);
        return max is null || totalAtual <= max;
    }

    public static bool PermiteModuloCobranca(Plano plano, bool? permiteNfseOverride) =>
        PermiteNfse(plano, permiteNfseOverride);
}
