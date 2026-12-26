using Aluguel.Application.Abstractions;
using Aluguel.Application.Imoveis.GestaoOpcoesImovel;
using Aluguel.Application.UnitTests.Fakes;
using Aluguel.Domain.Imoveis;
using FluentAssertions;
using FluentValidation.TestHelper;
using Xunit;

namespace Aluguel.Application.UnitTests;

public class GestaoOpcoesImovelTests
{
    private static readonly Guid Tenant = Guid.Parse("2e8c8210-56a6-4078-9cde-f61fd6142ae8");
    private static readonly Guid ClienteA = Guid.Parse("6f9619ff-8b86-d011-b42d-00cf4fc964ff");
    private static readonly Guid ClienteB = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly FakeCurrentUser GestorA = new(Guid.NewGuid(), ClienteA, ehAdministrador: false);

    private static Imovel Comercial(Guid cliente, string? finalidade, string? area)
    {
        var i = new Imovel(Tenant, cliente, "Loja", TipoImovel.Comercial);
        i.DefinirClassificacaoComercial(finalidade, area);
        return i;
    }

    [Fact]
    public async Task Incluir_cria_opcao_do_locador()
    {
        var repo = new FakeOpcaoImovelRepository();
        var handler = new CriarOpcaoImovelCommandHandler(repo, GestorA, new FakeCurrentTenant(Tenant), new FakeAuthService());

        var dto = await handler.Handle(new CriarOpcaoImovelCommand(null, TipoOpcaoImovel.AreaSetor, "  Mezanino "), default);

        dto.Nome.Should().Be("Mezanino");
        repo.Itens.Should().ContainSingle(o => o.ClienteId == ClienteA && o.Tipo == TipoOpcaoImovel.AreaSetor);
        repo.SalvouVezes.Should().Be(1);
    }

    [Theory]
    [InlineData("galeria")]   // valor inicial
    [InlineData("MEZANINO")]  // já cadastrado
    public async Task Incluir_nome_repetido_falha(string nome)
    {
        var repo = new FakeOpcaoImovelRepository();
        repo.Itens.AddRange(OpcoesImovelPadrao.CriarPara(Tenant, ClienteA));
        repo.Itens.Add(new OpcaoImovel(Tenant, ClienteA, TipoOpcaoImovel.AreaSetor, "Mezanino"));
        var handler = new CriarOpcaoImovelCommandHandler(repo, GestorA, new FakeCurrentTenant(Tenant), new FakeAuthService());

        await handler.Invoking(h => h.Handle(new CriarOpcaoImovelCommand(null, TipoOpcaoImovel.AreaSetor, nome), default))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Incluir_nome_igual_em_outro_tipo_e_permitido()
    {
        var repo = new FakeOpcaoImovelRepository();
        repo.Itens.Add(new OpcaoImovel(Tenant, ClienteA, TipoOpcaoImovel.AreaSetor, "Anexo"));
        var handler = new CriarOpcaoImovelCommandHandler(repo, GestorA, new FakeCurrentTenant(Tenant), new FakeAuthService());

        var dto = await handler.Handle(new CriarOpcaoImovelCommand(null, TipoOpcaoImovel.Finalidade, "Anexo"), default);
        dto.Tipo.Should().Be(nameof(TipoOpcaoImovel.Finalidade));
    }

    [Fact]
    public async Task Editar_renomeia_e_atualiza_imoveis_do_locador()
    {
        var imoveis = new List<Imovel>
        {
            Comercial(ClienteA, "Showroom", "Galeria"),
            Comercial(ClienteA, "Showroom", null),
            Comercial(ClienteA, "Loja", null),
        };
        var repo = new FakeOpcaoImovelRepository(imoveis);
        var opcao = new OpcaoImovel(Tenant, ClienteA, TipoOpcaoImovel.Finalidade, "Showroom");
        repo.Itens.Add(opcao);
        var handler = new AtualizarOpcaoImovelCommandHandler(repo, GestorA, new FakeAuthService());

        var dto = await handler.Handle(new AtualizarOpcaoImovelCommand(opcao.Id, "Show room"), default);

        dto!.Nome.Should().Be("Show room");
        dto.QuantidadeImoveis.Should().Be(2);
        imoveis.Select(i => i.Finalidade).Should().Equal("Show room", "Show room", "Loja");
        imoveis[0].AreaSetor.Should().Be("Galeria");
    }

    [Fact]
    public async Task Editar_so_mudando_maiusculas_da_propria_opcao_e_permitido()
    {
        var repo = new FakeOpcaoImovelRepository();
        var opcao = new OpcaoImovel(Tenant, ClienteA, TipoOpcaoImovel.Finalidade, "showroom");
        repo.Itens.Add(opcao);
        var handler = new AtualizarOpcaoImovelCommandHandler(repo, GestorA, new FakeAuthService());

        var dto = await handler.Handle(new AtualizarOpcaoImovelCommand(opcao.Id, "Showroom"), default);
        dto!.Nome.Should().Be("Showroom");
    }

    [Fact]
    public async Task Editar_para_nome_ja_existente_falha()
    {
        var repo = new FakeOpcaoImovelRepository();
        repo.Itens.AddRange(OpcoesImovelPadrao.CriarPara(Tenant, ClienteA));
        var opcao = new OpcaoImovel(Tenant, ClienteA, TipoOpcaoImovel.Finalidade, "Showroom");
        repo.Itens.Add(opcao);
        var handler = new AtualizarOpcaoImovelCommandHandler(repo, GestorA, new FakeAuthService());

        await handler.Invoking(h => h.Handle(new AtualizarOpcaoImovelCommand(opcao.Id, "LOJA"), default))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Remover_deixa_campo_em_branco_nos_imoveis_sem_validar_uso()
    {
        var imoveis = new List<Imovel>
        {
            Comercial(ClienteA, "Loja", "Mezanino"),
            Comercial(ClienteA, null, "Mezanino"),
            Comercial(ClienteB, null, "Mezanino"),
        };
        var repo = new FakeOpcaoImovelRepository(imoveis);
        var opcao = new OpcaoImovel(Tenant, ClienteA, TipoOpcaoImovel.AreaSetor, "Mezanino");
        repo.Itens.Add(opcao);
        var handler = new RemoverOpcaoImovelCommandHandler(repo, GestorA, new FakeAuthService());

        var dto = await handler.Handle(new RemoverOpcaoImovelCommand(opcao.Id), default);

        dto!.ImoveisAfetados.Should().Be(2);
        repo.Itens.Should().BeEmpty();
        imoveis[0].AreaSetor.Should().BeNull();
        imoveis[0].Finalidade.Should().Be("Loja");
        imoveis[1].AreaSetor.Should().BeNull();
        imoveis[2].AreaSetor.Should().Be("Mezanino"); // outro locador não é afetado
    }

    [Fact]
    public async Task Remover_opcao_de_locador_sem_vinculo_falha()
    {
        var repo = new FakeOpcaoImovelRepository();
        var opcao = new OpcaoImovel(Tenant, ClienteB, TipoOpcaoImovel.AreaSetor, "Mezanino");
        repo.Itens.Add(opcao);
        var handler = new RemoverOpcaoImovelCommandHandler(repo, GestorA, new FakeAuthService());

        await handler.Invoking(h => h.Handle(new RemoverOpcaoImovelCommand(opcao.Id), default))
            .Should().ThrowAsync<Exception>();
        repo.Itens.Should().ContainSingle();
    }

    [Fact]
    public async Task Gestor_de_um_locador_que_e_Analista_em_outro_nao_gerencia_o_outro()
    {
        var repo = new FakeOpcaoImovelRepository();
        var opcaoDeB = new OpcaoImovel(Tenant, ClienteB, TipoOpcaoImovel.Finalidade, "Showroom");
        repo.Itens.Add(opcaoDeB);
        var auth = new FakeAuthService();
        auth.Vinculos.Add(new VinculoClienteDto(ClienteA, "Cliente A", "Gestor", "Ativo"));
        auth.Vinculos.Add(new VinculoClienteDto(ClienteB, "Cliente B", "Analista", "Ativo"));

        await new ListarGestaoOpcoesImovelQueryHandler(repo, GestorA, auth)
            .Invoking(h => h.Handle(new ListarGestaoOpcoesImovelQuery(ClienteB), default))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("*Gestor*");
        await new CriarOpcaoImovelCommandHandler(repo, GestorA, new FakeCurrentTenant(Tenant), auth)
            .Invoking(h => h.Handle(new CriarOpcaoImovelCommand(ClienteB, TipoOpcaoImovel.Finalidade, "Nova"), default))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("*Gestor*");
        await new AtualizarOpcaoImovelCommandHandler(repo, GestorA, auth)
            .Invoking(h => h.Handle(new AtualizarOpcaoImovelCommand(opcaoDeB.Id, "Outro"), default))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("*Gestor*");
        await new RemoverOpcaoImovelCommandHandler(repo, GestorA, auth)
            .Invoking(h => h.Handle(new RemoverOpcaoImovelCommand(opcaoDeB.Id), default))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("*Gestor*");
        repo.Itens.Should().ContainSingle(o => o.Nome == "Showroom");
    }

    [Fact]
    public async Task Remover_inexistente_retorna_null()
    {
        var handler = new RemoverOpcaoImovelCommandHandler(new FakeOpcaoImovelRepository(), GestorA, new FakeAuthService());
        (await handler.Handle(new RemoverOpcaoImovelCommand(Guid.NewGuid()), default)).Should().BeNull();
    }

    [Fact]
    public async Task Listar_traz_valores_iniciais_e_cadastrados_todos_editaveis_com_uso()
    {
        var imoveis = new List<Imovel> { Comercial(ClienteA, "Loja", "Mezanino"), Comercial(ClienteA, "Loja", null) };
        var repo = new FakeOpcaoImovelRepository(imoveis);
        repo.Itens.AddRange(OpcoesImovelPadrao.CriarPara(Tenant, ClienteA));
        repo.Itens.Add(new OpcaoImovel(Tenant, ClienteA, TipoOpcaoImovel.AreaSetor, "Mezanino"));
        var handler = new ListarGestaoOpcoesImovelQueryHandler(repo, GestorA, new FakeAuthService());

        var dto = await handler.Handle(new ListarGestaoOpcoesImovelQuery(null), default);

        dto.Finalidades.Select(i => i.Nome).Should().Equal("Estoque", "Galpão", "Loja", "Loja + Estoque");
        dto.Finalidades.Should().OnlyContain(i => i.Id != Guid.Empty);
        dto.Finalidades.Single(i => i.Nome == "Loja").QuantidadeImoveis.Should().Be(2);
        dto.AreasSetor.Select(i => i.Nome).Should().Equal("1º andar", "Galeria", "Mezanino", "Térreo");
        dto.AreasSetor.Single(i => i.Nome == "Mezanino").QuantidadeImoveis.Should().Be(1);
    }

    [Fact]
    public async Task Editar_valor_inicial_renomeia_nos_imoveis()
    {
        var imoveis = new List<Imovel> { Comercial(ClienteA, "Loja", "Térreo") };
        var repo = new FakeOpcaoImovelRepository(imoveis);
        repo.Itens.AddRange(OpcoesImovelPadrao.CriarPara(Tenant, ClienteA));
        var loja = repo.Itens.Single(o => o.Nome == "Loja");
        var handler = new AtualizarOpcaoImovelCommandHandler(repo, GestorA, new FakeAuthService());

        var dto = await handler.Handle(new AtualizarOpcaoImovelCommand(loja.Id, "Loja de rua"), default);

        dto!.Nome.Should().Be("Loja de rua");
        imoveis[0].Finalidade.Should().Be("Loja de rua");
    }

    [Fact]
    public async Task Remover_valor_inicial_deixa_campo_em_branco()
    {
        var imoveis = new List<Imovel> { Comercial(ClienteA, "Loja", "Galeria") };
        var repo = new FakeOpcaoImovelRepository(imoveis);
        repo.Itens.AddRange(OpcoesImovelPadrao.CriarPara(Tenant, ClienteA));
        var galeria = repo.Itens.Single(o => o.Nome == "Galeria");
        var handler = new RemoverOpcaoImovelCommandHandler(repo, GestorA, new FakeAuthService());

        var dto = await handler.Handle(new RemoverOpcaoImovelCommand(galeria.Id), default);

        dto!.ImoveisAfetados.Should().Be(1);
        imoveis[0].AreaSetor.Should().BeNull();
        repo.Itens.Should().NotContain(o => o.Nome == "Galeria");
    }

    [Fact]
    public async Task Validator_nome_vazio_ou_longo_falha()
    {
        var v = new CriarOpcaoImovelCommandValidator();
        (await v.TestValidateAsync(new CriarOpcaoImovelCommand(ClienteA, TipoOpcaoImovel.Finalidade, " ")))
            .ShouldHaveValidationErrorFor(x => x.Nome);
        (await v.TestValidateAsync(new CriarOpcaoImovelCommand(ClienteA, TipoOpcaoImovel.Finalidade, new string('x', 61))))
            .ShouldHaveValidationErrorFor(x => x.Nome);
    }
}
