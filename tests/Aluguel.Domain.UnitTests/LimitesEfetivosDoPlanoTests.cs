using Aluguel.Domain.Assinaturas;
using FluentAssertions;
using Xunit;

namespace Aluguel.Domain.UnitTests;

public class LimitesEfetivosDoPlanoTests
{
    private static Plano Personalizado() =>
        new(Guid.NewGuid(), PlanoCodigo.Personalizado, "Personalizado", null, null, false, 0, null);

    private static Plano Basico() =>
        new(Guid.NewGuid(), PlanoCodigo.Basico, "Básico", 3, 1, true, 0, 49.99m);

    [Fact]
    public void Personalizado_usa_override_de_imoveis_e_nfse()
    {
        var p = Personalizado();
        LimitesEfetivosDoPlano.MaxImoveis(p, 8).Should().Be(8);
        LimitesEfetivosDoPlano.PermiteNfse(p, true).Should().BeTrue();
        LimitesEfetivosDoPlano.PermiteMaisImoveis(p, 8, 7).Should().BeTrue();
        LimitesEfetivosDoPlano.PermiteMaisImoveis(p, 8, 8).Should().BeFalse();
        LimitesEfetivosDoPlano.PermiteModuloCobranca(p, true).Should().BeTrue();
    }

    [Fact]
    public void Personalizado_sem_override_bloqueia_imoveis_e_nfse()
    {
        var p = Personalizado();
        LimitesEfetivosDoPlano.MaxImoveis(p, null).Should().Be(0);
        LimitesEfetivosDoPlano.PermiteNfse(p, null).Should().BeFalse();
        LimitesEfetivosDoPlano.PermiteMaisImoveis(p, null, 0).Should().BeFalse();
    }

    [Fact]
    public void Catalogo_ignora_override()
    {
        var p = Basico();
        LimitesEfetivosDoPlano.MaxImoveis(p, 99).Should().Be(3);
        LimitesEfetivosDoPlano.PermiteNfse(p, false).Should().BeTrue();
    }
}
