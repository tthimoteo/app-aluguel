namespace Aluguel.Domain.Fiscal;

/// <summary>Parâmetros de CBS residencial (configuráveis via <c>Nfse:CbsResidencial</c>).</summary>
public sealed record CbsResidencialParametros(
    decimal DescontoTarifaSocial,
    decimal AliquotaTarifaSocialPercentual,
    decimal AliquotaSemTarifaSocialPercentual);

/// <summary>Resultado do cálculo de CBS sobre o aluguel residencial.</summary>
public sealed record CbsResidencialResultado(
    OpcaoTributariaCbsResidencial Opcao,
    decimal ValorAluguel,
    decimal DescontoAplicado,
    decimal BaseCalculo,
    decimal AliquotaPercentual,
    decimal ValorCbs);

/// <summary>
/// Cálculo de CBS para locação residencial.
/// Tarifa social: base = max(0, aluguel − desconto), alíquota configurável (padrão 11,3%).
/// Sem tarifa: base = aluguel, alíquota configurável (padrão 3,65%).
/// </summary>
public static class CbsResidencialCalculo
{
    public static readonly CbsResidencialParametros Padrao = new(
        DescontoTarifaSocial: 600m,
        AliquotaTarifaSocialPercentual: 11.3m,
        AliquotaSemTarifaSocialPercentual: 3.65m);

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
        var aliquota = p.AliquotaTarifaSocialPercentual;
        var cbs = decimal.Round(baseCalculo * aliquota / 100m, 2, MidpointRounding.AwayFromZero);
        return new CbsResidencialResultado(
            OpcaoTributariaCbsResidencial.TarifaSocial,
            aluguel,
            desconto,
            baseCalculo,
            aliquota,
            cbs);
    }

    private static CbsResidencialResultado CalcularSemTarifa(decimal aluguel, CbsResidencialParametros p)
    {
        var baseCalculo = decimal.Round(aluguel, 2, MidpointRounding.AwayFromZero);
        var aliquota = p.AliquotaSemTarifaSocialPercentual;
        var cbs = decimal.Round(baseCalculo * aliquota / 100m, 2, MidpointRounding.AwayFromZero);
        return new CbsResidencialResultado(
            OpcaoTributariaCbsResidencial.SemTarifaSocial,
            aluguel,
            DescontoAplicado: 0m,
            baseCalculo,
            aliquota,
            cbs);
    }
}
