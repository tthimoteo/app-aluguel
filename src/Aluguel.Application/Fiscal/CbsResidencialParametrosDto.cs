namespace Aluguel.Application.Fiscal;

/// <summary>Parâmetros públicos da regra única de IBS/CBS residencial.</summary>
public sealed record CbsResidencialParametrosDto(
    decimal DescontoTarifaSocial,
    decimal AliquotaCbsOriginalPercentual,
    decimal AliquotaIbsOriginalPercentual,
    decimal PercentualReducaoAliquota,
    decimal AliquotaCbsEfetivaPercentual,
    decimal AliquotaIbsEfetivaPercentual);
