using Aluguel.Domain.Fiscal;
using Aluguel.Domain.Imoveis;
using FluentAssertions;
using Xunit;

namespace Aluguel.Domain.UnitTests;

public class CbsResidencialCalculoTests
{
    [Fact]
    public void Regra_unica_aplica_desconto_e_reducao_de_70_porcento()
    {
        var r = CbsResidencialCalculo.Calcular(3500m);

        r.DescontoAplicado.Should().Be(651m);
        r.BaseCalculo.Should().Be(2849m);
        r.AliquotaCbsOriginalPercentual.Should().Be(10.4m);
        r.AliquotaIbsOriginalPercentual.Should().Be(0.1m);
        r.PercentualReducaoAliquota.Should().Be(70m);
        r.AliquotaCbsEfetivaPercentual.Should().Be(3.12m);
        r.AliquotaIbsEfetivaPercentual.Should().Be(0.03m);
        r.ValorCbs.Should().Be(88.89m); // 2849 * 3.12%
        r.ValorIbs.Should().Be(0.85m);  // 2849 * 0.03%
        r.ValorTributos.Should().Be(89.74m);
        r.Opcao.Should().Be(OpcaoTributariaCbsResidencial.TarifaSocial);
    }

    [Fact]
    public void Contrato_com_menos_de_90_dias_usa_reducao_de_40_porcento()
    {
        var inicio = new DateOnly(2026, 1, 1);
        var fim = new DateOnly(2026, 3, 31); // 89 dias
        CbsResidencialCalculo.EhContratoCurtoPrazo(inicio, fim).Should().BeTrue();

        var r = CbsResidencialCalculo.CalcularParaContrato(3500m, inicio, fim);

        r.PercentualReducaoAliquota.Should().Be(40m);
        r.AliquotaCbsEfetivaPercentual.Should().Be(6.24m); // 10.4 * 0.6
        r.AliquotaIbsEfetivaPercentual.Should().Be(0.06m);  // 0.1 * 0.6
        r.BaseCalculo.Should().Be(2849m);
        r.ValorCbs.Should().Be(177.78m); // 2849 * 6.24%
        r.ValorIbs.Should().Be(1.71m);   // 2849 * 0.06%
    }

    [Fact]
    public void Contrato_com_90_dias_ou_mais_mantem_reducao_de_70_porcento()
    {
        var inicio = new DateOnly(2026, 1, 1);
        var fim = new DateOnly(2026, 4, 1); // 90 dias
        CbsResidencialCalculo.EhContratoCurtoPrazo(inicio, fim).Should().BeFalse();

        var r = CbsResidencialCalculo.CalcularParaContrato(3500m, inicio, fim);
        r.PercentualReducaoAliquota.Should().Be(70m);
        r.AliquotaCbsEfetivaPercentual.Should().Be(3.12m);
    }

    [Fact]
    public void Contrato_sem_data_fim_usa_reducao_de_70_porcento()
    {
        var inicio = new DateOnly(2026, 1, 1);
        CbsResidencialCalculo.EhContratoCurtoPrazo(inicio, null).Should().BeFalse();
        var r = CbsResidencialCalculo.CalcularParaContrato(2000m, inicio, null);
        r.PercentualReducaoAliquota.Should().Be(70m);
    }

    [Fact]
    public void Desconto_nao_ultrapassa_aluguel()
    {
        var r = CbsResidencialCalculo.Calcular(400m);
        r.DescontoAplicado.Should().Be(400m);
        r.BaseCalculo.Should().Be(0m);
        r.ValorCbs.Should().Be(0m);
        r.ValorIbs.Should().Be(0m);
    }

    [Fact]
    public void Parametros_customizados_sao_respeitados()
    {
        var p = new CbsResidencialParametros(500m, 10m, 1m, 50m);
        var r = CbsResidencialCalculo.Calcular(2000m, p);

        r.BaseCalculo.Should().Be(1500m);
        r.AliquotaCbsEfetivaPercentual.Should().Be(5m);
        r.AliquotaIbsEfetivaPercentual.Should().Be(0.5m);
        r.ValorCbs.Should().Be(75m);
        r.ValorIbs.Should().Be(7.5m);
    }

    [Theory]
    [InlineData("02/2027", 2908.00)]   // antes de 01/03/2027: só informativos
    [InlineData("S08/2027", 2908.00)]  // semana de 22/02/2027
    [InlineData("03/2027", 2950.49)]   // a partir de 01/03/2027: 2908 + 42.09 + 0.40
    [InlineData("S09/2027", 2950.49)]  // semana iniciada em 01/03/2027
    public void Ibs_e_cbs_so_compoem_o_valor_faturado_a_partir_de_marco_2027(
        string competencia, decimal faturadoEsperado)
    {
        var nfse = new NotaFiscalServico(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), competencia,
            valorServico: 2908m, valorAluguel: 2000m, valorIptu: 113m, valorCondominio: 795m);

        var calc = CbsResidencialCalculo.Calcular(2000m);
        nfse.DefinirCalculoCbsResidencial(calc);

        // base 1349; CBS 3.12% = 42.09; IBS 0.03% = 0.40 — sempre destacados
        nfse.AliquotaCbsPercentual.Should().Be(10.4m);
        nfse.AliquotaIbsPercentual.Should().Be(0.1m);
        nfse.ValorCbs.Should().Be(42.09m);
        nfse.ValorIbs.Should().Be(0.40m);
        nfse.ValorFaturado.Should().Be(faturadoEsperado);
    }

    [Theory]
    [InlineData("12/2026", 2123.65)]
    [InlineData("03/2027", 2191.45)]
    public void Total_faturado_segue_o_xml_com_ibs_e_cbs_conforme_a_competencia(
        string competencia, decimal faturadoEsperado)
    {
        var nfse = new NotaFiscalServico(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), competencia,
            valorServico: 2123.65m, valorAluguel: 2000m, valorIptu: 113.65m, valorCondominio: 0m);

        var calc = CbsResidencialCalculo.Calcular(2000m);
        nfse.DefinirCalculoCbsResidencial(calc);

        nfse.AplicarTotaisDaNfse(2123.65m, 67.20m, 0.60m);

        nfse.ValorCbs.Should().Be(67.20m);
        nfse.ValorIbs.Should().Be(0.60m);
        nfse.ValorFaturado.Should().Be(faturadoEsperado);
    }

    [Fact]
    public void Composicao_comeca_em_1_de_marco_de_2027()
    {
        ComposicaoTotalIbsCbs.CompoeTotal(new DateOnly(2027, 2, 28)).Should().BeFalse();
        ComposicaoTotalIbsCbs.CompoeTotal(new DateOnly(2027, 3, 1)).Should().BeTrue();
        ComposicaoTotalIbsCbs.CompoeTotal("12/2026").Should().BeFalse();
        ComposicaoTotalIbsCbs.CompoeTotal("04/2027").Should().BeTrue();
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
