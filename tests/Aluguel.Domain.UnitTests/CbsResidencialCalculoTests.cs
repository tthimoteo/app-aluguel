using Aluguel.Domain.Fiscal;
using Aluguel.Domain.Imoveis;
using FluentAssertions;
using Xunit;

namespace Aluguel.Domain.UnitTests;

public class CbsResidencialCalculoTests
{
    [Fact]
    public void Tarifa_social_aplica_desconto_cbs_e_ibs()
    {
        var r = CbsResidencialCalculo.Calcular(3500m, OpcaoTributariaCbsResidencial.TarifaSocial);

        r.DescontoAplicado.Should().Be(651m);
        r.BaseCalculo.Should().Be(2849m);
        r.AliquotaCbsPercentual.Should().Be(10.4m);
        r.AliquotaIbsPercentual.Should().Be(0.1m);
        r.ValorCbs.Should().Be(296.30m); // 2849 * 10.4%
        r.ValorIbs.Should().Be(2.85m);   // 2849 * 0.1%
        r.ValorTributos.Should().Be(299.15m);
    }

    [Fact]
    public void Sem_tarifa_social_usa_cbs_3_12_e_ibs_sobre_aluguel()
    {
        var r = CbsResidencialCalculo.Calcular(3500m, OpcaoTributariaCbsResidencial.SemTarifaSocial);

        r.DescontoAplicado.Should().Be(0m);
        r.BaseCalculo.Should().Be(3500m);
        r.AliquotaCbsPercentual.Should().Be(3.12m);
        r.AliquotaIbsPercentual.Should().Be(0.1m);
        r.ValorCbs.Should().Be(109.20m); // 3500 * 3.12%
        r.ValorIbs.Should().Be(3.50m);   // 3500 * 0.1%
        r.ValorTributos.Should().Be(112.70m);
    }

    [Fact]
    public void Desconto_nao_ultrapassa_aluguel()
    {
        var r = CbsResidencialCalculo.Calcular(400m, OpcaoTributariaCbsResidencial.TarifaSocial);
        r.DescontoAplicado.Should().Be(400m);
        r.BaseCalculo.Should().Be(0m);
        r.ValorCbs.Should().Be(0m);
        r.ValorIbs.Should().Be(0m);
    }

    [Fact]
    public void Parametros_customizados_sao_respeitados()
    {
        var p = new CbsResidencialParametros(500m, 10m, 1m, 2m, 0.5m);
        var com = CbsResidencialCalculo.Calcular(2000m, OpcaoTributariaCbsResidencial.TarifaSocial, p);
        var sem = CbsResidencialCalculo.Calcular(2000m, OpcaoTributariaCbsResidencial.SemTarifaSocial, p);

        com.BaseCalculo.Should().Be(1500m);
        com.ValorCbs.Should().Be(150m);
        com.ValorIbs.Should().Be(15m);
        sem.ValorCbs.Should().Be(40m);
        sem.ValorIbs.Should().Be(10m);
    }

    [Fact]
    public void Nota_inclui_ibs_e_cbs_no_valor_faturado()
    {
        var nfse = new NotaFiscalServico(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "01/2027",
            valorServico: 2908m, valorAluguel: 2000m, valorIptu: 113m, valorCondominio: 795m);

        var calc = CbsResidencialCalculo.Calcular(2000m, OpcaoTributariaCbsResidencial.SemTarifaSocial);
        nfse.DefinirCalculoCbsResidencial(calc);

        nfse.ValorCbs.Should().Be(62.40m); // 2000 * 3.12%
        nfse.ValorIbs.Should().Be(2m);     // 2000 * 0.1%
        nfse.ValorFaturado.Should().Be(2972.40m); // 2908 + 62.40 + 2
    }

    [Fact]
    public void Total_faturado_segue_o_liquido_mais_ibs_e_cbs_da_nfse()
    {
        var nfse = new NotaFiscalServico(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "12/2026",
            valorServico: 2123.65m, valorAluguel: 2000m, valorIptu: 113.65m, valorCondominio: 0m);

        var calc = CbsResidencialCalculo.Calcular(2000m, OpcaoTributariaCbsResidencial.SemTarifaSocial);
        nfse.DefinirCalculoCbsResidencial(calc);
        nfse.ValorFaturado.Should().Be(2188.05m);

        nfse.AplicarTotaisDaNfse(2123.65m, 67.20m, 0.60m);

        nfse.ValorCbs.Should().Be(67.20m);
        nfse.ValorIbs.Should().Be(0.60m);
        nfse.ValorFaturado.Should().Be(2191.45m);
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
