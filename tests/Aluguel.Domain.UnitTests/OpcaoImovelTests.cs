using Aluguel.Domain.Imoveis;
using FluentAssertions;
using Xunit;

namespace Aluguel.Domain.UnitTests;

public class OpcaoImovelTests
{
    [Fact]
    public void Valores_iniciais_sao_copiados_para_o_locador()
    {
        var tenant = Guid.NewGuid();
        var cliente = Guid.NewGuid();

        var opcoes = OpcoesImovelPadrao.CriarPara(tenant, cliente).ToList();

        opcoes.Should().OnlyContain(o => o.TenantId == tenant && o.ClienteId == cliente);
        opcoes.Where(o => o.Tipo == TipoOpcaoImovel.Finalidade).Select(o => o.Nome)
            .Should().Equal("Loja", "Galpão", "Estoque", "Loja + Estoque");
        opcoes.Where(o => o.Tipo == TipoOpcaoImovel.AreaSetor).Select(o => o.Nome)
            .Should().Equal("Térreo", "Galeria", "1º andar");
    }

    [Fact]
    public void Renomear_normaliza_e_atualiza_a_chave()
    {
        var opcao = new OpcaoImovel(Guid.NewGuid(), Guid.NewGuid(), TipoOpcaoImovel.Finalidade, "Loja");
        opcao.Renomear("  loja   de rua ");
        opcao.Nome.Should().Be("loja de rua");
        opcao.NomeChave.Should().Be("LOJA DE RUA");
    }
}
