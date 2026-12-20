namespace Aluguel.Domain.Fiscal;

/// <summary>Parâmetros de IBS/CBS residencial (configuráveis via <c>Nfse:CbsResidencial</c>).</summary>
public sealed record CbsResidencialParametros(
    decimal DescontoBaseCalculo,
    decimal AliquotaCbsOriginalPercentual,
    decimal AliquotaIbsOriginalPercentual,
    decimal PercentualReducaoAliquota,
    decimal PercentualReducaoAliquotaCurtoPrazo = 40m,
    int DiasLimiteCurtoPrazo = 90);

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
/// Cálculo de IBS/CBS para locação residencial:
/// desconto de R$ 651 na base; alíquotas originais CBS 10,4% e IBS 0,1%
/// com redução de 70% (contrato ≥ 90 dias) ou 40% (contrato &lt; 90 dias).
/// </summary>
public static class CbsResidencialCalculo
{
    public static readonly CbsResidencialParametros Padrao = new(
        DescontoBaseCalculo: 651m,
        AliquotaCbsOriginalPercentual: 10.4m,
        AliquotaIbsOriginalPercentual: 0.1m,
        PercentualReducaoAliquota: 70m,
        PercentualReducaoAliquotaCurtoPrazo: 40m,
        DiasLimiteCurtoPrazo: 90);

    /// <summary>
    /// Diferença em dias entre início e fim do contrato (<c>fim - início</c>).
    /// Sem data fim, considera prazo indeterminado (não é curto prazo).
    /// </summary>
    public static int? DuracaoEmDias(DateOnly dataInicio, DateOnly? dataFim)
    {
        if (dataFim is null) return null;
        return dataFim.Value.DayNumber - dataInicio.DayNumber;
    }

    /// <summary>
    /// Contrato com período inferior a <paramref name="diasLimite"/> dias
    /// (padrão 90). Sem data fim → false (usa redução plena).
    /// </summary>
    public static bool EhContratoCurtoPrazo(
        DateOnly dataInicio,
        DateOnly? dataFim,
        int diasLimite = 90)
    {
        var dias = DuracaoEmDias(dataInicio, dataFim);
        return dias is not null && dias.Value < diasLimite;
    }

    /// <summary>
    /// Resolve o percentual de redução: 40% se o período for &lt; 90 dias; senão 70%.
    /// </summary>
    public static decimal ResolverPercentualReducao(
        DateOnly dataInicio,
        DateOnly? dataFim,
        CbsResidencialParametros? parametros = null)
    {
        var p = parametros ?? Padrao;
        return EhContratoCurtoPrazo(dataInicio, dataFim, p.DiasLimiteCurtoPrazo)
            ? p.PercentualReducaoAliquotaCurtoPrazo
            : p.PercentualReducaoAliquota;
    }

    /// <summary>
    /// Devolve os parâmetros com a redução já resolvida para o período do contrato.
    /// </summary>
    public static CbsResidencialParametros ParaPeriodoContrato(
        DateOnly dataInicio,
        DateOnly? dataFim,
        CbsResidencialParametros? parametros = null)
    {
        var p = parametros ?? Padrao;
        var reducao = ResolverPercentualReducao(dataInicio, dataFim, p);
        return p with { PercentualReducaoAliquota = reducao };
    }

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

    /// <summary>Calcula IBS/CBS aplicando a redução conforme o período do contrato.</summary>
    public static CbsResidencialResultado CalcularParaContrato(
        decimal valorAluguel,
        DateOnly dataInicio,
        DateOnly? dataFim,
        CbsResidencialParametros? parametros = null)
    {
        return Calcular(valorAluguel, ParaPeriodoContrato(dataInicio, dataFim, parametros));
    }
}
