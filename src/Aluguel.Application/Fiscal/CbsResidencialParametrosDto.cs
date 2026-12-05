namespace Aluguel.Application.Fiscal;

/// <summary>Parâmetros públicos de IBS/CBS residencial (simulação na UI).</summary>
public sealed record CbsResidencialParametrosDto(
    decimal DescontoTarifaSocial,
    decimal AliquotaTarifaSocialPercentual,
    decimal AliquotaIbsTarifaSocialPercentual,
    decimal AliquotaSemTarifaSocialPercentual,
    decimal AliquotaIbsSemTarifaSocialPercentual);
