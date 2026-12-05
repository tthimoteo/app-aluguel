namespace Aluguel.Application.Fiscal;

/// <summary>Parâmetros públicos de CBS residencial (simulação na UI).</summary>
public sealed record CbsResidencialParametrosDto(
    decimal DescontoTarifaSocial,
    decimal AliquotaTarifaSocialPercentual,
    decimal AliquotaSemTarifaSocialPercentual);
