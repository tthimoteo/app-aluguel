using Aluguel.Domain.Assinaturas;
using Aluguel.Domain.Clientes;
using FluentAssertions;
using Xunit;

namespace Aluguel.Domain.UnitTests;

public class PoliticaAcessoAssinaturaTests
{
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid ClienteId = Guid.NewGuid();
    private static readonly Guid PlanoId = Guid.NewGuid();

    [Fact]
    public void Cliente_inativo_nega_acesso()
    {
        PoliticaAcessoAssinatura.Avaliar(
                StatusCliente.Inativo, PlanoCodigo.Pro, null, DateTimeOffset.UtcNow)
            .Should().Be(NivelAcessoAssinatura.Negado);
    }

    [Fact]
    public void Pro_ativo_tem_acesso_pleno_sem_assinatura()
    {
        PoliticaAcessoAssinatura.Avaliar(
                StatusCliente.Ativo, PlanoCodigo.Pro, null, DateTimeOffset.UtcNow)
            .Should().Be(NivelAcessoAssinatura.Pleno);
    }

    [Fact]
    public void Trial_valido_tem_acesso_pleno()
    {
        var a = new Assinatura(Tenant, ClienteId, PlanoId, 0m, StatusAssinatura.Trial);
        PoliticaAcessoAssinatura.Avaliar(
                StatusCliente.Ativo, PlanoCodigo.Trial, a, DateTimeOffset.UtcNow)
            .Should().Be(NivelAcessoAssinatura.Pleno);
    }

    [Fact]
    public void Trial_expirado_fica_restrito()
    {
        var a = new Assinatura(Tenant, ClienteId, PlanoId, 0m, StatusAssinatura.Trial);
        typeof(Assinatura).GetProperty(nameof(Assinatura.DataFimTrial))!
            .SetValue(a, DateTimeOffset.UtcNow.AddDays(-1));

        PoliticaAcessoAssinatura.Avaliar(
                StatusCliente.Ativo, PlanoCodigo.Trial, a, DateTimeOffset.UtcNow)
            .Should().Be(NivelAcessoAssinatura.RestritoPagamento);
    }

    [Fact]
    public void Plano_pago_ativa_tem_acesso_pleno()
    {
        var a = new Assinatura(Tenant, ClienteId, PlanoId, 49.99m, StatusAssinatura.Ativa);
        PoliticaAcessoAssinatura.Avaliar(
                StatusCliente.Ativo, PlanoCodigo.Basico, a, DateTimeOffset.UtcNow)
            .Should().Be(NivelAcessoAssinatura.Pleno);
    }

    [Fact]
    public void Plano_pago_suspensa_fica_restrito()
    {
        var a = new Assinatura(Tenant, ClienteId, PlanoId, 49.99m, StatusAssinatura.Ativa);
        a.SuspenderPorInadimplencia(DateTimeOffset.UtcNow);
        PoliticaAcessoAssinatura.Avaliar(
                StatusCliente.Ativo, PlanoCodigo.Basico, a, DateTimeOffset.UtcNow)
            .Should().Be(NivelAcessoAssinatura.RestritoPagamento);
    }

    [Fact]
    public void Plano_pago_sem_assinatura_admin_libera_enquanto_ativo()
    {
        PoliticaAcessoAssinatura.Avaliar(
                StatusCliente.Ativo, PlanoCodigo.Avancado, null, DateTimeOffset.UtcNow)
            .Should().Be(NivelAcessoAssinatura.Pleno);
    }

    [Fact]
    public void Pendente_dentro_de_7_dias_apos_vencimento_tem_acesso_pleno()
    {
        var vencimento = DateTimeOffset.Parse("2026-11-01T00:00:00Z");
        var a = new Assinatura(Tenant, ClienteId, PlanoId, 49.99m, StatusAssinatura.PendentePagamento);
        typeof(Assinatura).GetProperty(nameof(Assinatura.ProximaCobranca))!
            .SetValue(a, vencimento);
        typeof(Assinatura).GetProperty(nameof(Assinatura.InicioTolerancia))!
            .SetValue(a, vencimento);

        PoliticaAcessoAssinatura.Avaliar(
                StatusCliente.Ativo, PlanoCodigo.Basico, a, vencimento.AddDays(7))
            .Should().Be(NivelAcessoAssinatura.Pleno);
    }

    [Fact]
    public void Pendente_apos_7_dias_do_vencimento_fica_restrito()
    {
        var vencimento = DateTimeOffset.Parse("2026-11-01T00:00:00Z");
        var a = new Assinatura(Tenant, ClienteId, PlanoId, 49.99m, StatusAssinatura.PendentePagamento);
        typeof(Assinatura).GetProperty(nameof(Assinatura.ProximaCobranca))!
            .SetValue(a, vencimento);
        typeof(Assinatura).GetProperty(nameof(Assinatura.InicioTolerancia))!
            .SetValue(a, vencimento);

        PoliticaAcessoAssinatura.Avaliar(
                StatusCliente.Ativo, PlanoCodigo.Basico, a, vencimento.AddDays(7).AddSeconds(1))
            .Should().Be(NivelAcessoAssinatura.RestritoPagamento);
    }
}
