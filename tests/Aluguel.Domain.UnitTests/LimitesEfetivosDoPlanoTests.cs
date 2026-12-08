using Aluguel.Domain.Assinaturas;
using FluentAssertions;
using Xunit;

namespace Aluguel.Domain.UnitTests;

public class LimitesEfetivosDoPlanoTests
{
    private static Plano Pro() =>
        new(Guid.NewGuid(), PlanoCodigo.Pro, "Pro", null, null, true, 0, null, permiteBoleto: true);

    private static Plano Basico() =>
        new(Guid.NewGuid(), PlanoCodigo.Basico, "Básico", 3, 1, true, 0, 49.99m);

    [Fact]
    public void Pro_usa_override_de_imoveis_e_nfse()
    {
        var p = Pro();
        LimitesEfetivosDoPlano.MaxImoveis(p, 8).Should().Be(8);
        LimitesEfetivosDoPlano.PermiteNfse(p, false).Should().BeFalse();
        LimitesEfetivosDoPlano.PermiteMaisImoveis(p, 8, 7).Should().BeTrue();
        LimitesEfetivosDoPlano.PermiteMaisImoveis(p, 8, 8).Should().BeFalse();
        LimitesEfetivosDoPlano.PermiteModuloCobranca(p, true).Should().BeTrue();
    }

    [Fact]
    public void Pro_sem_override_usa_catalogo()
    {
        var p = Pro();
        LimitesEfetivosDoPlano.MaxImoveis(p, null).Should().BeNull();
        LimitesEfetivosDoPlano.PermiteNfse(p, null).Should().BeTrue();
        LimitesEfetivosDoPlano.PermiteMaisImoveis(p, null, 100).Should().BeTrue();
    }

    [Fact]
    public void Catalogo_ignora_override()
    {
        var p = Basico();
        LimitesEfetivosDoPlano.MaxImoveis(p, 99).Should().Be(3);
        LimitesEfetivosDoPlano.PermiteNfse(p, false).Should().BeTrue();
    }
}
