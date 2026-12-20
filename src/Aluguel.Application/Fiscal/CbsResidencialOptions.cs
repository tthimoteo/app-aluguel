using Aluguel.Domain.Fiscal;

namespace Aluguel.Application.Fiscal;

/// <summary>
/// Alíquotas e desconto de IBS/CBS para locação residencial.
/// Configurável em <c>Nfse:CbsResidencial</c>.
/// </summary>
public sealed class CbsResidencialOptions
{
    public const string SectionName = "Nfse:CbsResidencial";

    /// <summary>Desconto na base de cálculo (R$). Padrão 651.</summary>
    public decimal DescontoTarifaSocial { get; set; } = CbsResidencialCalculo.Padrao.DescontoBaseCalculo;

    /// <summary>Alíquota CBS original (%) sem redutor. Padrão 10,4.</summary>
    public decimal AliquotaTarifaSocialPercentual { get; set; } =
        CbsResidencialCalculo.Padrao.AliquotaCbsOriginalPercentual;

    /// <summary>Alíquota IBS original (%) sem redutor. Padrão 0,1.</summary>
    public decimal AliquotaIbsTarifaSocialPercentual { get; set; } =
        CbsResidencialCalculo.Padrao.AliquotaIbsOriginalPercentual;

    /// <summary>Redução percentual das alíquotas CBS e IBS. Padrão 70.</summary>
    public decimal PercentualReducaoAliquota { get; set; } =
        CbsResidencialCalculo.Padrao.PercentualReducaoAliquota;

    public CbsResidencialParametros ParaParametros() => new(
        DescontoTarifaSocial,
        AliquotaTarifaSocialPercentual,
        AliquotaIbsTarifaSocialPercentual,
        PercentualReducaoAliquota);
}
