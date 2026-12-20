namespace Aluguel.Domain.Fiscal;

/// <summary>Parâmetros de IBS/CBS residencial (configuráveis via <c>Nfse:CbsResidencial</c>).</summary>
public sealed record CbsResidencialParametros(
    decimal DescontoBaseCalculo,
    decimal AliquotaCbsOriginalPercentual,
    decimal AliquotaIbsOriginalPercentual,
    decimal PercentualReducaoAliquota);

/// <summary>Resultado do cálculo de IBS/CBS sobre o aluguel residencial.</summary>
public sealed record CbsResidencialResultado(
    OpcaoTributariaCbsResidencial Opcao,
    decimal ValorAluguel,
    decimal DescontoAplicado,
    decimal BaseCalculo,
    decimal AliquotaCbsOriginalPercentual,
    decimal AliquotaIbsOriginalPercentual,
    decimal PercentualReducaoAliquota,
    decimal AliquotaCbsEfetivaPercentual,
    decimal AliquotaIbsEfetivaPercentual,
    decimal ValorCbs,
    decimal ValorIbs)
{
    public decimal ValorTributos => ValorCbs + ValorIbs;

    /// <summary>Alíquota CBS original (sem redutor), persistida na NFS-e.</summary>
    public decimal AliquotaCbsPercentual => AliquotaCbsOriginalPercentual;

    /// <summary>Alíquota IBS original (sem redutor), persistida na NFS-e.</summary>
    public decimal AliquotaIbsPercentual => AliquotaIbsOriginalPercentual;
}

/// <summary>
/// Cálculo único de IBS/CBS para locação residencial:
/// desconto de R$ 651 na base; alíquotas originais CBS 10,4% e IBS 0,1%
/// com redução de 70% (alíquotas efetivas 3,12% e 0,03%).
/// </summary>
public static class CbsResidencialCalculo
{
    public static readonly CbsResidencialParametros Padrao = new(
        DescontoBaseCalculo: 651m,
        AliquotaCbsOriginalPercentual: 10.4m,
        AliquotaIbsOriginalPercentual: 0.1m,
        PercentualReducaoAliquota: 70m);

    public static CbsResidencialResultado Calcular(
        decimal valorAluguel,
        CbsResidencialParametros? parametros = null)
    {
        if (valorAluguel < 0)
            throw new ArgumentOutOfRangeException(nameof(valorAluguel), "Aluguel não pode ser negativo.");

        var p = parametros ?? Padrao;
        var desconto = Math.Min(Math.Max(0m, p.DescontoBaseCalculo), valorAluguel);
        var baseCalculo = decimal.Round(valorAluguel - desconto, 2, MidpointRounding.AwayFromZero);
        var fator = 1m - Math.Clamp(p.PercentualReducaoAliquota, 0m, 100m) / 100m;
        var aliqCbsEfetiva = decimal.Round(
            p.AliquotaCbsOriginalPercentual * fator, 4, MidpointRounding.AwayFromZero);
        var aliqIbsEfetiva = decimal.Round(
            p.AliquotaIbsOriginalPercentual * fator, 4, MidpointRounding.AwayFromZero);
        var cbs = decimal.Round(baseCalculo * aliqCbsEfetiva / 100m, 2, MidpointRounding.AwayFromZero);
        var ibs = decimal.Round(baseCalculo * aliqIbsEfetiva / 100m, 2, MidpointRounding.AwayFromZero);

        return new CbsResidencialResultado(
            OpcaoTributariaCbsResidencial.TarifaSocial,
            valorAluguel,
            desconto,
            baseCalculo,
            p.AliquotaCbsOriginalPercentual,
            p.AliquotaIbsOriginalPercentual,
            p.PercentualReducaoAliquota,
            aliqCbsEfetiva,
            aliqIbsEfetiva,
            cbs,
            ibs);
    }
}
