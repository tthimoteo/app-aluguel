using Aluguel.Domain.Cobrancas;
using Aluguel.Domain.Contratos;
using FluentAssertions;
using Xunit;

namespace Aluguel.Domain.UnitTests;

public class CompetenciaCobrancaTests
{
    [Fact]
    public void Mensal_formata_mm_aaaa()
    {
        CompetenciaCobranca.Mensal(new DateOnly(2026, 3, 9)).Should().Be("03/2026");
    }

    [Fact]
    public void Semanal_usa_semana_iso()
    {
        // 9/mar/2026 é segunda da semana 11 de 2026
        var c = CompetenciaCobranca.Semanal(new DateOnly(2026, 3, 9));
        c.Should().StartWith("S");
        CompetenciaCobranca.Valida(c).Should().BeTrue();
        CompetenciaCobranca.EhSemanal(c).Should().BeTrue();
    }

    [Fact]
    public void Primeiro_dia_util_pula_fim_de_semana()
    {
        // 1/fev/2026 é domingo → primeiro útil = 2/fev (segunda)
        CompetenciaCobranca.PrimeiroDiaUtilDoMes(new DateOnly(2026, 2, 15))
            .Should().Be(new DateOnly(2026, 2, 2));
    }

    [Fact]
    public void Deve_gerar_mensal_no_primeiro_dia_util()
    {
        CompetenciaCobranca.DeveGerarAutomaticaHoje(new DateOnly(2026, 2, 2), PeriodicidadeCobranca.Mensal)
            .Should().BeTrue();
        CompetenciaCobranca.DeveGerarAutomaticaHoje(new DateOnly(2026, 2, 3), PeriodicidadeCobranca.Mensal)
            .Should().BeFalse();
    }

    [Fact]
    public void Deve_gerar_semanal_na_segunda()
    {
        CompetenciaCobranca.DeveGerarAutomaticaHoje(new DateOnly(2026, 3, 9), PeriodicidadeCobranca.Semanal)
            .Should().BeTrue();
        CompetenciaCobranca.DeveGerarAutomaticaHoje(new DateOnly(2026, 3, 10), PeriodicidadeCobranca.Semanal)
            .Should().BeFalse();
    }

    [Fact]
    public void Vencimento_semana_util_e_sexta()
    {
        var competencia = CompetenciaCobranca.Semanal(new DateOnly(2026, 3, 11)); // quarta, semana 11
        var venc = CompetenciaCobranca.CalcularVencimentoSemanal(competencia, TipoSemanaCobranca.SemanaUtil);
        venc.DayOfWeek.Should().Be(DayOfWeek.Friday);
        venc.Should().Be(new DateOnly(2026, 3, 13));
    }

    [Fact]
    public void Vencimento_semana_completa_e_sabado()
    {
        var competencia = CompetenciaCobranca.Semanal(new DateOnly(2026, 3, 11));
        var venc = CompetenciaCobranca.CalcularVencimentoSemanal(competencia, TipoSemanaCobranca.SemanaCompleta);
        venc.DayOfWeek.Should().Be(DayOfWeek.Saturday);
        venc.Should().Be(new DateOnly(2026, 3, 14));
    }

    [Fact]
    public void Vencimento_mensal_continua_no_mes_seguinte()
    {
        CompetenciaCobranca.CalcularVencimento("01/2026", 31).Should().Be(new DateOnly(2026, 2, 28));
    }

    [Fact]
    public void Competencias_ate_hoje_cobrem_meses_e_semanas_ja_iniciadas()
    {
        var hoje = new DateOnly(2026, 12, 13);
        CompetenciaCobranca.CompetenciasAte("11/2026", PeriodicidadeCobranca.Mensal, hoje)
            .Should().Equal("11/2026", "12/2026");

        var semanas = CompetenciaCobranca.CompetenciasAte("12/2026", PeriodicidadeCobranca.Semanal, hoje);
        semanas.Should().Equal("S50/2026");
        semanas.Should().NotContain("S51/2026");
    }

    [Fact]
    public void Competencia_corrente_e_somente_o_mes_ou_a_semana_da_data()
    {
        var hoje = new DateOnly(2026, 12, 13);
        CompetenciaCobranca.CompetenciaCorrente("01/2026", PeriodicidadeCobranca.Mensal, hoje)
            .Should().Be("12/2026");
        CompetenciaCobranca.CompetenciaCorrente("01/2026", PeriodicidadeCobranca.Semanal, hoje)
            .Should().Be("S50/2026");
        CompetenciaCobranca.CompetenciaCorrente("12/2026", PeriodicidadeCobranca.Mensal, new DateOnly(2026, 11, 30))
            .Should().BeNull();
    }

    [Fact]
    public void Semana_53_so_e_valida_quando_existe_no_ano_iso()
    {
        CompetenciaCobranca.Valida("S53/2025").Should().BeFalse();
        CompetenciaCobranca.Inicio("S53/2026").Should().Be(new DateOnly(2026, 12, 28));
    }
}
