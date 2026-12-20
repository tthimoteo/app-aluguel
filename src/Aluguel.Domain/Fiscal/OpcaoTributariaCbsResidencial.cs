namespace Aluguel.Domain.Fiscal;

/// <summary>
/// Regime de CBS para locação residencial. A regra vigente é única
/// (desconto na base + redução de 70% sobre as alíquotas originais).
/// </summary>
public enum OpcaoTributariaCbsResidencial
{
    /// <summary>
    /// Regra única: desconto na base (R$ 651) + redução de 70% sobre CBS 10,4% e IBS 0,1%.
    /// </summary>
    TarifaSocial = 1,

    /// <summary>Legado: alíquota reduzida sem desconto. Não é mais oferecida na UI.</summary>
    [Obsolete("Substituída pela regra única com desconto e redução de 70%.")]
    SemTarifaSocial = 2,
}
