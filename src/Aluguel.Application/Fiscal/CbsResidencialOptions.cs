using Aluguel.Domain.Fiscal;

namespace Aluguel.Application.Fiscal;

/// <summary>
/// Alíquotas e desconto de IBS/CBS para locação residencial.
/// Configurável em <c>Nfse:CbsResidencial</c> (facilita mudança nos próximos anos).
/// </summary>
public sealed class CbsResidencialOptions
{
    public const string SectionName = "Nfse:CbsResidencial";

    /// <summary>Desconto de tarifa social na base (R$). Padrão 600.</summary>
    public decimal DescontoTarifaSocial { get; set; } = CbsResidencialCalculo.Padrao.DescontoTarifaSocial;

    /// <summary>Alíquota CBS (%) com tarifa social. Padrão 11,3.</summary>
    public decimal AliquotaTarifaSocialPercentual { get; set; } =
        CbsResidencialCalculo.Padrao.AliquotaCbsTarifaSocialPercentual;

    /// <summary>Alíquota IBS (%) com tarifa social. Padrão 0,1 (transição 2027).</summary>
    public decimal AliquotaIbsTarifaSocialPercentual { get; set; } =
        CbsResidencialCalculo.Padrao.AliquotaIbsTarifaSocialPercentual;

    /// <summary>Alíquota CBS (%) sem tarifa social. Padrão 3,65.</summary>
    public decimal AliquotaSemTarifaSocialPercentual { get; set; } =
        CbsResidencialCalculo.Padrao.AliquotaCbsSemTarifaSocialPercentual;

    /// <summary>
    /// Alíquota IBS (%) sem tarifa social. Padrão 0 — o 3,65% costuma representar o conjunto IBS+CBS;
    /// use este campo para desmembrar quando a legislação/definições internas pedirem.
    /// </summary>
    public decimal AliquotaIbsSemTarifaSocialPercentual { get; set; } =
        CbsResidencialCalculo.Padrao.AliquotaIbsSemTarifaSocialPercentual;

    public CbsResidencialParametros ParaParametros() => new(
        DescontoTarifaSocial,
        AliquotaTarifaSocialPercentual,
        AliquotaIbsTarifaSocialPercentual,
        AliquotaSemTarifaSocialPercentual,
        AliquotaIbsSemTarifaSocialPercentual);
}
