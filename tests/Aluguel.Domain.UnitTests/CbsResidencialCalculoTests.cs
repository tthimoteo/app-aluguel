using Aluguel.Domain.Fiscal;
using Aluguel.Domain.Imoveis;
using FluentAssertions;
using Xunit;

namespace Aluguel.Domain.UnitTests;

public class CbsResidencialCalculoTests
{
    [Fact]
    public void Tarifa_social_aplica_desconto_e_aliquota_11_3()
    {
        var r = CbsResidencialCalculo.Calcular(3500m, OpcaoTributariaCbsResidencial.TarifaSocial);

        r.DescontoAplicado.Should().Be(600m);
        r.BaseCalculo.Should().Be(2900m);
        r.AliquotaPercentual.Should().Be(11.3m);
        r.ValorCbs.Should().Be(327.70m); // 2900 * 11.3%
    }

    [Fact]
    public void Sem_tarifa_social_usa_aliquota_3_65_sobre_aluguel()
    {
        var r = CbsResidencialCalculo.Calcular(3500m, OpcaoTributariaCbsResidencial.SemTarifaSocial);

        r.DescontoAplicado.Should().Be(0m);
        r.BaseCalculo.Should().Be(3500m);
        r.AliquotaPercentual.Should().Be(3.65m);
        r.ValorCbs.Should().Be(127.75m); // 3500 * 3.65%
    }

    [Fact]
    public void Desconto_nao_ultrapassa_aluguel()
    {
        var r = CbsResidencialCalculo.Calcular(400m, OpcaoTributariaCbsResidencial.TarifaSocial);
        r.DescontoAplicado.Should().Be(400m);
        r.BaseCalculo.Should().Be(0m);
        r.ValorCbs.Should().Be(0m);
    }

    [Fact]
    public void Parametros_customizados_sao_respeitados()
    {
        var p = new CbsResidencialParametros(500m, 10m, 2m);
        var com = CbsResidencialCalculo.Calcular(2000m, OpcaoTributariaCbsResidencial.TarifaSocial, p);
        var sem = CbsResidencialCalculo.Calcular(2000m, OpcaoTributariaCbsResidencial.SemTarifaSocial, p);

        com.BaseCalculo.Should().Be(1500m);
        com.ValorCbs.Should().Be(150m);
        sem.ValorCbs.Should().Be(40m);
    }

    [Fact]
    public void Imovel_residencial_por_proposito_ou_tipo()
    {
        var porProposito = new Imovel(Guid.NewGuid(), Guid.NewGuid(), "Loja", TipoImovel.Comercial);
        porProposito.DefinirCobranca("01/2026", PropositoLocacao.Residencial, 10, null, null);
        ImovelCbsResidencial.EhLocacaoResidencial(porProposito).Should().BeTrue();

        var porTipo = new Imovel(Guid.NewGuid(), Guid.NewGuid(), "Apto", TipoImovel.Residencial);
        ImovelCbsResidencial.EhLocacaoResidencial(porTipo).Should().BeTrue();

        var comercial = new Imovel(Guid.NewGuid(), Guid.NewGuid(), "Sala", TipoImovel.Sala);
        comercial.DefinirCobranca("01/2026", PropositoLocacao.Comercial, 10, null, null);
        ImovelCbsResidencial.EhLocacaoResidencial(comercial).Should().BeFalse();
    }

    [Fact]
    public void Opcao_cbs_fica_ligada_ao_contrato_e_pode_ser_limpa()
    {
        var imovel = new Imovel(Guid.NewGuid(), Guid.NewGuid(), "Apto", TipoImovel.Residencial);
        var contratoId = Guid.NewGuid();

        imovel.DefinirOpcaoTributariaCbs(OpcaoTributariaCbsResidencial.TarifaSocial, contratoId);
        imovel.OpcaoTributariaCbs.Should().Be(OpcaoTributariaCbsResidencial.TarifaSocial);
        imovel.ContratoIdOpcaoTributariaCbs.Should().Be(contratoId);

        imovel.LimparOpcaoTributariaCbs();
        imovel.OpcaoTributariaCbs.Should().BeNull();
        imovel.ContratoIdOpcaoTributariaCbs.Should().BeNull();
    }
}
