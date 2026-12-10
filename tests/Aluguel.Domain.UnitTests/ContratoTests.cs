using Aluguel.Domain.Contratos;
using FluentAssertions;
using Xunit;

namespace Aluguel.Domain.UnitTests;

public class ContratoTests
{
    private static Contrato NovoAtivo() => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "CT-001",
        new DateOnly(2026, 1, 1), diaVencimento: 10, valorAluguel: 2500m,
        dataFimPrevista: new DateOnly(2026, 12, 31));

    [Fact]
    public void Novo_contrato_nasce_ativo()
    {
        NovoAtivo().Status.Should().Be(StatusContrato.Ativo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public void Dia_vencimento_fora_do_intervalo_lanca(int dia)
    {
        var act = () => new Contrato(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "CT-001", new DateOnly(2026, 1, 1), dia, 1000m);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Valor_nao_positivo_lanca()
    {
        var act = () => new Contrato(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "CT-001", new DateOnly(2026, 1, 1), 10, 0m);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Data_fim_anterior_ao_inicio_lanca()
    {
        var act = () => new Contrato(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "CT-001", new DateOnly(2026, 6, 1), 10, 1000m, dataFimPrevista: new DateOnly(2026, 1, 1));
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Encerrar_muda_status_para_encerrado()
    {
        var c = NovoAtivo();
        c.Encerrar();
        c.Status.Should().Be(StatusContrato.Encerrado);
    }

    [Fact]
    public void Cancelar_muda_status_para_cancelado()
    {
        var c = NovoAtivo();
        c.Cancelar();
        c.Status.Should().Be(StatusContrato.Cancelado);
    }

    [Fact]
    public void Encerrar_contrato_nao_ativo_lanca()
    {
        var c = NovoAtivo();
        c.Encerrar();
        c.Invoking(x => x.Encerrar()).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Cancelar_contrato_nao_ativo_lanca()
    {
        var c = NovoAtivo();
        c.Cancelar();
        c.Invoking(x => x.Encerrar()).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Atualizar_contrato_nao_ativo_lanca()
    {
        var c = NovoAtivo();
        c.Encerrar();
        c.Invoking(x => x.Atualizar(null, 5, 3000m, null, null, null,
                PeriodicidadeCobranca.Mensal, false, null, true))
            .Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Atualizar_ativo_aplica_alteracoes()
    {
        var c = NovoAtivo();
        c.Atualizar(new DateOnly(2027, 1, 1), 15, 3200m, 1m, 2m, "contracts/ct-001.pdf",
            PeriodicidadeCobranca.Semanal, true, 150m, false, TipoSemanaCobranca.SemanaCompleta);

        c.DiaVencimento.Should().Be(15);
        c.ValorAluguel.Should().Be(3200m);
        c.MultaAtrasoPct.Should().Be(2m);
        c.AnexoPath.Should().Be("contracts/ct-001.pdf");
        c.PeriodicidadeCobranca.Should().Be(PeriodicidadeCobranca.Semanal);
        c.TipoSemanaCobranca.Should().Be(TipoSemanaCobranca.SemanaCompleta);
        c.CobrancaAutomatica.Should().BeTrue();
        c.TaxaAdministrativa.Should().Be(150m);
        c.EmiteNfse.Should().BeFalse();
    }

    [Fact]
    public void Contrato_semanal_sem_tipo_assume_semana_util()
    {
        var c = new Contrato(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "CT-S",
            new DateOnly(2026, 1, 1), 1, 500m,
            periodicidadeCobranca: PeriodicidadeCobranca.Semanal);

        c.TipoSemanaCobranca.Should().Be(TipoSemanaCobranca.SemanaUtil);
    }

    [Fact]
    public void Contrato_mensal_nao_guarda_tipo_semana()
    {
        var c = NovoAtivo();
        c.Atualizar(null, 10, 2500m, null, null, null,
            PeriodicidadeCobranca.Mensal, false, null, true, TipoSemanaCobranca.SemanaUtil);
        c.TipoSemanaCobranca.Should().BeNull();
    }

    [Fact]
    public void Atualizar_sem_anexo_preserva_path_existente()
    {
        var c = NovoAtivo();
        c.DefinirAnexo("contracts/ct-001.pdf");
        c.Atualizar(null, 10, 2500m, null, null, null,
            PeriodicidadeCobranca.Mensal, false, null, true);
        c.AnexoPath.Should().Be("contracts/ct-001.pdf");
    }

    [Fact]
    public void DefinirAnexo_grava_path()
    {
        var c = NovoAtivo();
        c.DefinirAnexo("contracts/tenant/cliente/ct.pdf");
        c.AnexoPath.Should().Be("contracts/tenant/cliente/ct.pdf");
    }
}
