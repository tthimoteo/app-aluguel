namespace Aluguel.Application.Fiscal;

/// <summary>Parâmetros públicos da regra de IBS/CBS residencial (longo e curto prazo).</summary>
public sealed record CbsResidencialParametrosDto(
    decimal DescontoTarifaSocial,
    decimal AliquotaCbsOriginalPercentual,
    decimal AliquotaIbsOriginalPercentual,
    decimal PercentualReducaoAliquota,
    decimal PercentualReducaoAliquotaCurtoPrazo,
    int DiasLimiteCurtoPrazo,
    decimal AliquotaCbsEfetivaPercentual,
    decimal AliquotaIbsEfetivaPercentual,
    decimal AliquotaCbsEfetivaCurtoPrazoPercentual,
    decimal AliquotaIbsEfetivaCurtoPrazoPercentual);
