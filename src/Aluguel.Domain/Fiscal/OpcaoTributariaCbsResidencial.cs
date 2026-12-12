namespace Aluguel.Domain.Fiscal;

/// <summary>
/// Regime de CBS para locação residencial na 1ª NFS-e do imóvel (vigência do contrato).
/// </summary>
public enum OpcaoTributariaCbsResidencial
{
    /// <summary>Desconto de tarifa social na base + CBS de 10,4% (ex.: R$ 651).</summary>
    TarifaSocial = 1,

    /// <summary>Sem desconto social + CBS de 3,12%.</summary>
    SemTarifaSocial = 2,
}
