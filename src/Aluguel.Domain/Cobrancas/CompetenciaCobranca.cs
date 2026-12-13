using System.Globalization;
using Aluguel.Domain.Contratos;
using Aluguel.Domain.Financeiro;

namespace Aluguel.Domain.Cobrancas;

/// <summary>
/// Utilitários de competência e calendário de cobrança (mensal MM/AAAA, semanal Sww/AAAA — semana ISO).
/// </summary>
public static class CompetenciaCobranca
{
    public static string Mensal(DateOnly data) =>
        $"{data.Month:D2}/{data.Year}";

    /// <summary>Competência semanal no formato Sww/AAAA (semana ISO).</summary>
    public static string Semanal(DateOnly data)
    {
        var (ano, semana) = IsoWeek(data);
        return $"S{semana:D2}/{ano}";
    }

    public static string ParaData(DateOnly data, PeriodicidadeCobranca periodicidade) =>
        periodicidade == PeriodicidadeCobranca.Semanal ? Semanal(data) : Mensal(data);

    public static bool EhMensal(string competencia) =>
        competencia.Length == 7 && competencia[2] == '/' && competencia[0] != 'S';

    public static bool EhSemanal(string competencia) =>
        competencia.Length == 8 && competencia[0] == 'S' && competencia[3] == '/';

    public static bool Valida(string competencia) =>
        EhMensal(competencia)
            ? Numero(competencia.AsSpan(0, 2), out var mes) && mes is >= 1 and <= 12
              && Numero(competencia.AsSpan(3, 4), out var ano) && ano is >= 2000 and <= 2100
            : EhSemanal(competencia)
              && Numero(competencia.AsSpan(4, 4), out var anoS) && anoS is >= 2000 and <= 2100
              && Numero(competencia.AsSpan(1, 2), out var sem) && sem >= 1 && sem <= ISOWeek.GetWeeksInYear(anoS);

    private static bool Numero(ReadOnlySpan<char> texto, out int valor) =>
        int.TryParse(texto, NumberStyles.None, CultureInfo.InvariantCulture, out valor);

    /// <summary>Data fiscal: primeiro dia do mês ou segunda-feira da semana ISO.</summary>
    public static DateOnly Inicio(string competencia)
    {
        if (!Valida(competencia))
            throw new ArgumentException("Competência inválida.", nameof(competencia));
        var ano = int.Parse(competencia.AsSpan(^4), CultureInfo.InvariantCulture);
        if (EhSemanal(competencia))
            return DiaDaSemanaIso(ano, int.Parse(competencia.AsSpan(1, 2), CultureInfo.InvariantCulture), DayOfWeek.Monday);
        return new DateOnly(ano, int.Parse(competencia.AsSpan(0, 2), CultureInfo.InvariantCulture), 1);
    }

    public static DateOnly CalcularVencimentoMensal(string competencia, int dia) =>
        CobrancaVencimento.Calcular(competencia, dia);

    /// <summary>
    /// Vencimento semanal: sexta (semana útil) ou sábado (semana completa) da semana ISO.
    /// </summary>
    public static DateOnly CalcularVencimentoSemanal(
        string competencia,
        TipoSemanaCobranca tipoSemana = TipoSemanaCobranca.SemanaUtil)
    {
        var semana = int.Parse(competencia.AsSpan(1, 2), CultureInfo.InvariantCulture);
        var ano = int.Parse(competencia.AsSpan(4, 4), CultureInfo.InvariantCulture);
        var dia = tipoSemana == TipoSemanaCobranca.SemanaCompleta
            ? DayOfWeek.Saturday
            : DayOfWeek.Friday;
        return DiaDaSemanaIso(ano, semana, dia);
    }

    public static DateOnly CalcularVencimento(
        string competencia,
        int diaVencimentoMensal,
        TipoSemanaCobranca? tipoSemana = null) =>
        EhSemanal(competencia)
            ? CalcularVencimentoSemanal(competencia, tipoSemana ?? TipoSemanaCobranca.SemanaUtil)
            : CalcularVencimentoMensal(competencia, diaVencimentoMensal);

    /// <summary>Primeiro dia útil (seg–sex) do mês da data informada.</summary>
    public static DateOnly PrimeiroDiaUtilDoMes(DateOnly referencia)
    {
        var d = new DateOnly(referencia.Year, referencia.Month, 1);
        while (EhFimDeSemana(d))
            d = d.AddDays(1);
        return d;
    }

    public static bool EhFimDeSemana(DateOnly data) =>
        data.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    public static bool EhSegunda(DateOnly data) => data.DayOfWeek == DayOfWeek.Monday;

    public static bool DeveGerarAutomaticaHoje(DateOnly hoje, PeriodicidadeCobranca periodicidade) =>
        periodicidade == PeriodicidadeCobranca.Semanal
            ? EhSegunda(hoje)
            : hoje == PrimeiroDiaUtilDoMes(hoje);

    public static string RotuloVencimentoSemanal(TipoSemanaCobranca? tipo) =>
        tipo == TipoSemanaCobranca.SemanaCompleta
            ? "Sábado (semana completa)"
            : "Sexta-feira (semana útil)";

    /// <summary>
    /// Competências já iniciadas até <paramref name="hoje"/>, a partir da competência inicial do imóvel.
    /// Semanal: semanas ISO cuja segunda-feira já chegou e não é anterior ao início da competência inicial.
    /// </summary>
    public static IReadOnlyList<string> CompetenciasAte(
        string competenciaInicial,
        PeriodicidadeCobranca periodicidade,
        DateOnly hoje)
    {
        if (!Valida(competenciaInicial) || !EhMensal(competenciaInicial))
            return [];

        var inicio = Inicio(competenciaInicial);
        var lista = new List<string>();
        if (periodicidade == PeriodicidadeCobranca.Semanal)
        {
            var segunda = inicio;
            while (segunda.DayOfWeek != DayOfWeek.Monday)
                segunda = segunda.AddDays(1);
            while (segunda <= hoje)
            {
                lista.Add(Semanal(segunda));
                segunda = segunda.AddDays(7);
            }
            return lista;
        }

        var mes = new DateOnly(inicio.Year, inicio.Month, 1);
        var ultimo = new DateOnly(hoje.Year, hoje.Month, 1);
        while (mes <= ultimo)
        {
            lista.Add(Mensal(mes));
            mes = mes.AddMonths(1);
        }
        return lista;
    }

    /// <summary>
    /// Competência da data corrente: mês atual na cobrança mensal e semana ISO atual na semanal.
    /// Devolve nulo quando essa competência é anterior à competência inicial do imóvel.
    /// </summary>
    public static string? CompetenciaCorrente(
        string competenciaInicial,
        PeriodicidadeCobranca periodicidade,
        DateOnly hoje)
    {
        if (!Valida(competenciaInicial) || !EhMensal(competenciaInicial))
            return null;

        var atual = ParaData(hoje, periodicidade);
        if (Inicio(atual) < Inicio(competenciaInicial))
            return null;
        return atual;
    }

    public static DateOnly HojeSaoPaulo(TimeProvider? clock = null)
    {
        var agora = (clock ?? TimeProvider.System).GetUtcNow();
        var tz = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "E. South America Standard Time" : "America/Sao_Paulo");
        var local = TimeZoneInfo.ConvertTimeFromUtc(agora.UtcDateTime, tz);
        return DateOnly.FromDateTime(local);
    }

    private static (int Ano, int Semana) IsoWeek(DateOnly data)
    {
        var dt = data.ToDateTime(TimeOnly.MinValue);
        var semana = ISOWeek.GetWeekOfYear(dt);
        var ano = ISOWeek.GetYear(dt);
        return (ano, semana);
    }

    private static DateOnly DiaDaSemanaIso(int ano, int semana, DayOfWeek dia)
    {
        var data = ISOWeek.ToDateTime(ano, semana, dia);
        return DateOnly.FromDateTime(data);
    }
}
