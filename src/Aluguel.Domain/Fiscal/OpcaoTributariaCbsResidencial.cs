namespace Aluguel.Domain.Fiscal;

/// <summary>
/// Regime de CBS para locação residencial na 1ª NFS-e do imóvel (vigência do contrato).
/// </summary>
public enum OpcaoTributariaCbsResidencial
{
    /// <summary>Desconto de tarifa social na base + alíquota maior (ex.: R$ 600 e 11,3%).</summary>
    TarifaSocial = 1,

    /// <summary>Sem desconto social + alíquota de CBS (ex.: 10,4%).</summary>
    SemTarifaSocial = 2,
}
