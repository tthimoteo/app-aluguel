namespace Aluguel.Domain.Fiscal;

/// <summary>
/// Regime de CBS para locação residencial na 1ª NFS-e do imóvel (vigência do contrato).
/// </summary>
public enum OpcaoTributariaCbsResidencial
{
    /// <summary>Desconto de tarifa social na base + CBS reduzida a 30% da alíquota cheia (ex.: R$ 651 e 3,12%).</summary>
    TarifaSocial = 1,

    /// <summary>Sem desconto social + alíquota de CBS (ex.: 10,4%).</summary>
    SemTarifaSocial = 2,
}
