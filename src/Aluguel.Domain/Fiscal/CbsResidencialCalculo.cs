namespace Aluguel.Domain.Fiscal;

/// <summary>Parâmetros de IBS/CBS residencial (configuráveis via <c>Nfse:CbsResidencial</c>).</summary>
public sealed record CbsResidencialParametros(
    decimal DescontoTarifaSocial,
    decimal AliquotaCbsTarifaSocialPercentual,
    decimal AliquotaIbsTarifaSocialPercentual,
    decimal AliquotaCbsSemTarifaSocialPercentual,
    decimal AliquotaIbsSemTarifaSocialPercentual);

/// <summary>Resultado do cálculo de IBS/CBS sobre o aluguel residencial.</summary>
public sealed record CbsResidencialResultado(
    OpcaoTributariaCbsResidencial Opcao,
    decimal ValorAluguel,
    decimal DescontoAplicado,
    decimal BaseCalculo,
    decimal AliquotaCbsPercentual,
    decimal AliquotaIbsPercentual,
    decimal ValorCbs,
    decimal ValorIbs)
{
    public decimal ValorTributos => ValorCbs + ValorIbs;
}

/// <summary>
/// Cálculo de IBS/CBS para locação residencial.
/// Tarifa social: base = max(0, aluguel − desconto); CBS a 30% da alíquota cheia (3,12%) e IBS próprio.
/// Sem tarifa: base = aluguel; CBS e IBS com alíquotas próprias (padrão CBS 10,4% + IBS 0,1%).
/// </summary>
public static class CbsResidencialCalculo
{
    public static readonly CbsResidencialParametros Padrao = new(
        DescontoTarifaSocial: 651m,
        AliquotaCbsTarifaSocialPercentual: 3.12m,
        AliquotaIbsTarifaSocialPercentual: 0.1m,
        AliquotaCbsSemTarifaSocialPercentual: 10.4m,
        AliquotaIbsSemTarifaSocialPercentual: 0.1m);

    public static CbsResidencialResultado Calcular(
        decimal valorAluguel,
        OpcaoTributariaCbsResidencial opcao,
        CbsResidencialParametros? parametros = null)
    {
        if (valorAluguel < 0)
            throw new ArgumentOutOfRangeException(nameof(valorAluguel), "Aluguel não pode ser negativo.");

        var p = parametros ?? Padrao;
        return opcao switch
        {
            OpcaoTributariaCbsResidencial.TarifaSocial => CalcularTarifaSocial(valorAluguel, p),
            OpcaoTributariaCbsResidencial.SemTarifaSocial => CalcularSemTarifa(valorAluguel, p),
            _ => throw new ArgumentOutOfRangeException(nameof(opcao), opcao, "Opção tributária inválida."),
        };
    }

    private static CbsResidencialResultado CalcularTarifaSocial(decimal aluguel, CbsResidencialParametros p)
    {
        var desconto = Math.Min(Math.Max(0m, p.DescontoTarifaSocial), aluguel);
        var baseCalculo = decimal.Round(aluguel - desconto, 2, MidpointRounding.AwayFromZero);
        return Montar(
            OpcaoTributariaCbsResidencial.TarifaSocial,
            aluguel,
            desconto,
            baseCalculo,
            p.AliquotaCbsTarifaSocialPercentual,
            p.AliquotaIbsTarifaSocialPercentual);
    }

    private static CbsResidencialResultado CalcularSemTarifa(decimal aluguel, CbsResidencialParametros p)
    {
        var baseCalculo = decimal.Round(aluguel, 2, MidpointRounding.AwayFromZero);
        return Montar(
            OpcaoTributariaCbsResidencial.SemTarifaSocial,
            aluguel,
            desconto: 0m,
            baseCalculo,
            p.AliquotaCbsSemTarifaSocialPercentual,
            p.AliquotaIbsSemTarifaSocialPercentual);
    }

    private static CbsResidencialResultado Montar(
        OpcaoTributariaCbsResidencial opcao,
        decimal aluguel,
        decimal desconto,
        decimal baseCalculo,
        decimal aliquotaCbs,
        decimal aliquotaIbs)
    {
        var cbs = decimal.Round(baseCalculo * aliquotaCbs / 100m, 2, MidpointRounding.AwayFromZero);
        var ibs = decimal.Round(baseCalculo * aliquotaIbs / 100m, 2, MidpointRounding.AwayFromZero);
        return new CbsResidencialResultado(
            opcao,
            aluguel,
            desconto,
            baseCalculo,
            aliquotaCbs,
            aliquotaIbs,
            cbs,
            ibs);
    }
}
