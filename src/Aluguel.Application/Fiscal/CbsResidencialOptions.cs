using Aluguel.Domain.Fiscal;

namespace Aluguel.Application.Fiscal;

/// <summary>
/// Alíquotas e desconto de CBS para locação residencial.
/// Configurável em <c>Nfse:CbsResidencial</c> (facilita mudança nos próximos anos).
/// </summary>
public sealed class CbsResidencialOptions
{
    public const string SectionName = "Nfse:CbsResidencial";

    /// <summary>Desconto de tarifa social na base (R$). Padrão 600.</summary>
    public decimal DescontoTarifaSocial { get; set; } = CbsResidencialCalculo.Padrao.DescontoTarifaSocial;

    /// <summary>Alíquota CBS (%) com tarifa social. Padrão 11,3.</summary>
    public decimal AliquotaTarifaSocialPercentual { get; set; } =
        CbsResidencialCalculo.Padrao.AliquotaTarifaSocialPercentual;

    /// <summary>Alíquota CBS (%) sem tarifa social. Padrão 3,65.</summary>
    public decimal AliquotaSemTarifaSocialPercentual { get; set; } =
        CbsResidencialCalculo.Padrao.AliquotaSemTarifaSocialPercentual;

    public CbsResidencialParametros ParaParametros() => new(
        DescontoTarifaSocial,
        AliquotaTarifaSocialPercentual,
        AliquotaSemTarifaSocialPercentual);
}
