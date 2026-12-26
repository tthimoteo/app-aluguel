using Aluguel.Application.Abstractions;
using Aluguel.Application.Imoveis;
using Aluguel.Application.Imoveis.AtualizarImovel;
using Aluguel.Application.Imoveis.CriarImovel;
using Aluguel.Application.Imoveis.DefinirCobrancaImovel;
using Aluguel.Application.Imoveis.ListarImoveis;
using Aluguel.Application.Imoveis.RemoverImovel;
using Aluguel.Application.UnitTests.Fakes;
using Aluguel.Domain.Common;
using Aluguel.Domain.Fiscal;
using Aluguel.Domain.Imoveis;
using FluentAssertions;
using FluentValidation.TestHelper;
using Xunit;

namespace Aluguel.Application.UnitTests;

public class ImovelTests
{
    private static readonly Guid Tenant = Guid.Parse("2e8c8210-56a6-4078-9cde-f61fd6142ae8");
    private static readonly Guid ClienteA = Guid.Parse("6f9619ff-8b86-d011-b42d-00cf4fc964ff");
    private static readonly Guid ClienteB = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static CriarImovelCommand Comando(string nome = "Apto 101", TipoImovel tipo = TipoImovel.Residencial) =>
        new(ClienteA, nome, tipo, null, null, null);

    [Fact]
    public async Task Validator_imovel_valido_passa()
    {
        var result = await new CriarImovelCommandValidator(new FakeImovelRepository()).TestValidateAsync(Comando());
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validator_nome_vazio_falha()
    {
        var result = await new CriarImovelCommandValidator(new FakeImovelRepository()).TestValidateAsync(Comando(nome: " "));
        result.ShouldHaveValidationErrorFor(x => x.Nome);
    }

    [Fact]
    public async Task Validator_limite_do_plano_falha()
    {
        var repo = new FakeImovelRepository { PodeAdicionar = false };
        var result = await new CriarImovelCommandValidator(repo).TestValidateAsync(Comando());
        result.ShouldHaveValidationErrorFor(x => x.ClienteId);
    }

    [Fact]
    public async Task Criar_define_tenant_e_cliente()
    {
        var repo = new FakeImovelRepository();
        var handler = new CriarImovelCommandHandler(repo, new FakeCurrentTenant(Tenant), new FakeAuditoriaService(), new CatalogoOpcoesImovel(new FakeOpcaoImovelRepository()));

        var dto = await handler.Handle(Comando(nome: "  Casa  "), default);

        dto.TenantId.Should().Be(Tenant);
        dto.ClienteId.Should().Be(ClienteA);
        dto.Nome.Should().Be("Casa");
        repo.SalvouVezes.Should().Be(1);
    }

    [Fact]
    public async Task Criar_com_limite_atingido_lanca()
    {
        var repo = new FakeImovelRepository { PodeAdicionar = false };
        var handler = new CriarImovelCommandHandler(repo, new FakeCurrentTenant(Tenant), new FakeAuditoriaService(), new CatalogoOpcoesImovel(new FakeOpcaoImovelRepository()));
        await handler.Invoking(h => h.Handle(Comando(), default))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Remover_com_contrato_ativo_lanca()
    {
        var repo = new FakeImovelRepository();
        var imovel = new Imovel(Tenant, ClienteA, "Apto", TipoImovel.Residencial);
        repo.Itens.Add(imovel);
        repo.ImoveisComContratoAtivo.Add(imovel.Id);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new RemoverImovelCommandHandler(repo, gestor, new FakeAuthService());

        await handler.Invoking(h => h.Handle(new RemoverImovelCommand(imovel.Id), default))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Remover_fora_do_escopo_retorna_false()
    {
        var repo = new FakeImovelRepository();
        var imovel = new Imovel(Tenant, ClienteB, "Apto", TipoImovel.Residencial);
        repo.Itens.Add(imovel);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new RemoverImovelCommandHandler(repo, gestor, new FakeAuthService());

        (await handler.Handle(new RemoverImovelCommand(imovel.Id), default)).Should().BeFalse();
    }

    private static FakeAuthService AuthComVinculo(Guid clienteId, string perfil)
    {
        var auth = new FakeAuthService();
        auth.Vinculos.Add(new VinculoClienteDto(clienteId, "Locador B", perfil, "Ativo"));
        return auth;
    }

    [Fact]
    public async Task Obter_imovel_de_outro_locador_vinculado_funciona_e_sem_vinculo_retorna_null()
    {
        var repo = new FakeImovelRepository();
        var imovel = new Imovel(Tenant, ClienteB, "Apto B", TipoImovel.Residencial);
        repo.Itens.Add(imovel);
        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);

        var comVinculo = await new Aluguel.Application.Imoveis.ObterImovelPorId.ObterImovelPorIdQueryHandler(
                repo, gestor, AuthComVinculo(ClienteB, "Analista"))
            .Handle(new Aluguel.Application.Imoveis.ObterImovelPorId.ObterImovelPorIdQuery(imovel.Id), default);
        var semVinculo = await new Aluguel.Application.Imoveis.ObterImovelPorId.ObterImovelPorIdQueryHandler(
                repo, gestor, new FakeAuthService())
            .Handle(new Aluguel.Application.Imoveis.ObterImovelPorId.ObterImovelPorIdQuery(imovel.Id), default);

        comVinculo!.Nome.Should().Be("Apto B");
        semVinculo.Should().BeNull();
    }

    [Fact]
    public async Task Remover_imovel_de_outro_locador_exige_perfil_gestor_nesse_vinculo()
    {
        var repo = new FakeImovelRepository();
        var imovel = new Imovel(Tenant, ClienteB, "Apto B", TipoImovel.Residencial);
        repo.Itens.Add(imovel);
        var gestorEmA = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);

        (await new RemoverImovelCommandHandler(repo, gestorEmA, AuthComVinculo(ClienteB, "Analista"))
            .Handle(new RemoverImovelCommand(imovel.Id), default)).Should().BeFalse();
        (await new RemoverImovelCommandHandler(repo, gestorEmA, AuthComVinculo(ClienteB, "Gestor"))
            .Handle(new RemoverImovelCommand(imovel.Id), default)).Should().BeTrue();
    }

    [Fact]
    public async Task Remover_no_escopo_sem_dependentes_ok()
    {
        var repo = new FakeImovelRepository();
        var imovel = new Imovel(Tenant, ClienteA, "Apto", TipoImovel.Residencial);
        repo.Itens.Add(imovel);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new RemoverImovelCommandHandler(repo, gestor, new FakeAuthService());

        (await handler.Handle(new RemoverImovelCommand(imovel.Id), default)).Should().BeTrue();
    }

    [Fact]
    public async Task Listar_como_gestor_de_cliente_vinculado_filtra_o_solicitado()
    {
        var repo = new FakeImovelRepository();
        repo.Itens.Add(new Imovel(Tenant, ClienteA, "Apto A", TipoImovel.Residencial));
        repo.Itens.Add(new Imovel(Tenant, ClienteB, "Apto B", TipoImovel.Residencial));

        var auth = new FakeAuthService();
        auth.Vinculos.Add(new VinculoClienteDto(ClienteB, "Cliente B", "Analista", "Ativo"));

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new ListarImoveisQueryHandler(repo, gestor, auth);

        var pagina = await handler.Handle(new ListarImoveisQuery(ClienteId: ClienteB), default);

        pagina.Total.Should().Be(1);
        pagina.Itens.Should().OnlyContain(i => i.ClienteId == ClienteB);
    }

    [Fact]
    public async Task Reativar_com_limite_atingido_lanca()
    {
        var repo = new FakeImovelRepository { PodeAdicionar = false };
        var imovel = new Imovel(Tenant, ClienteA, "Apto", TipoImovel.Residencial);
        imovel.Inativar();
        repo.Itens.Add(imovel);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new AtualizarImovelCommandHandler(repo, gestor, new FakeAuthService(), new FakeAuditoriaService(), new CatalogoOpcoesImovel(new FakeOpcaoImovelRepository()));

        await handler.Invoking(h => h.Handle(
                new AtualizarImovelCommand(imovel.Id, "Apto", TipoImovel.Residencial, null, null, StatusAtivoInativo.Ativo, null), default))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Validator_cobranca_valida_passa()
    {
        var cmd = new DefinirCobrancaImovelCommand(
            Guid.NewGuid(), "09/2026", PropositoLocacao.Residencial, 10, 100m, 50m);
        var result = await new DefinirCobrancaImovelCommandValidator().TestValidateAsync(cmd);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Validator_cobranca_competencia_invalida_falha()
    {
        var cmd = new DefinirCobrancaImovelCommand(
            Guid.NewGuid(), "13/2026", PropositoLocacao.Comercial, 5, null, null);
        var result = await new DefinirCobrancaImovelCommandValidator().TestValidateAsync(cmd);
        result.ShouldHaveValidationErrorFor(x => x.CompetenciaInicial);
    }

    [Fact]
    public async Task Definir_cobranca_no_escopo_persiste()
    {
        var repo = new FakeImovelRepository();
        var imovel = new Imovel(Tenant, ClienteA, "Apto", TipoImovel.Residencial);
        repo.Itens.Add(imovel);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new DefinirCobrancaImovelCommandHandler(
            repo, new FakeContratoRepository(), gestor, new FakeAuthService(), new FakeAuditoriaService());

        var dto = await handler.Handle(
            new DefinirCobrancaImovelCommand(
                imovel.Id, "01/2026", PropositoLocacao.AdministracaoDeImoveis, 15, 200m, 80m),
            default);

        dto.Should().NotBeNull();
        dto!.CompetenciaInicial.Should().Be("01/2026");
        dto.PropositoLocacao.Should().Be(nameof(PropositoLocacao.AdministracaoDeImoveis));
        dto.DiaVencimentoCobranca.Should().Be(15);
        dto.DespesasCondominiais.Should().Be(200m);
        dto.ValorIptu.Should().Be(80m);
        repo.SalvouVezes.Should().Be(1);
    }

    [Fact]
    public async Task Definir_cobranca_fora_do_escopo_retorna_null()
    {
        var repo = new FakeImovelRepository();
        var imovel = new Imovel(Tenant, ClienteB, "Apto", TipoImovel.Residencial);
        repo.Itens.Add(imovel);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new DefinirCobrancaImovelCommandHandler(
            repo, new FakeContratoRepository(), gestor, new FakeAuthService(), new FakeAuditoriaService());

        var dto = await handler.Handle(
            new DefinirCobrancaImovelCommand(imovel.Id, "01/2026", PropositoLocacao.Comercial, 10, null, null),
            default);

        dto.Should().BeNull();
        repo.SalvouVezes.Should().Be(0);
    }

    [Fact]
    public async Task Definir_cobranca_residencial_grava_regra_unica_de_cbs()
    {
        var repo = new FakeImovelRepository();
        var imovel = new Imovel(Tenant, ClienteA, "Apto", TipoImovel.Residencial);
        repo.Itens.Add(imovel);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new DefinirCobrancaImovelCommandHandler(
            repo, new FakeContratoRepository(), gestor, new FakeAuthService(), new FakeAuditoriaService());

        var dto = await handler.Handle(
            new DefinirCobrancaImovelCommand(
                imovel.Id, "01/2026", PropositoLocacao.Residencial, 10, null, null),
            default);

        dto.Should().NotBeNull();
        dto!.OpcaoTributariaCbs.Should().Be(nameof(OpcaoTributariaCbsResidencial.TarifaSocial));
        imovel.OpcaoTributariaCbs.Should().Be(OpcaoTributariaCbsResidencial.TarifaSocial);
    }

    [Fact]
    public async Task Criar_comercial_com_finalidade_e_area_padrao_nao_duplica_catalogo()
    {
        var repo = new FakeImovelRepository();
        var opcoes = new FakeOpcaoImovelRepository();
        opcoes.Itens.AddRange(OpcoesImovelPadrao.CriarPara(Tenant, ClienteA));
        var handler = new CriarImovelCommandHandler(
            repo, new FakeCurrentTenant(Tenant), new FakeAuditoriaService(), new CatalogoOpcoesImovel(opcoes));

        var dto = await handler.Handle(
            new CriarImovelCommand(ClienteA, "Loja 1", TipoImovel.Comercial, null, null, null,
                Finalidade: "  loja  +   estoque ", AreaSetor: "térreo"),
            default);

        dto.Finalidade.Should().Be("Loja + Estoque");
        dto.AreaSetor.Should().Be("Térreo");
        opcoes.Itens.Should().HaveCount(7);
    }

    [Fact]
    public async Task Criar_comercial_com_valores_novos_registra_no_catalogo_do_locador()
    {
        var repo = new FakeImovelRepository();
        var opcoes = new FakeOpcaoImovelRepository();
        opcoes.Itens.AddRange(OpcoesImovelPadrao.CriarPara(Tenant, ClienteA));
        var catalogo = new CatalogoOpcoesImovel(opcoes);
        var handler = new CriarImovelCommandHandler(
            repo, new FakeCurrentTenant(Tenant), new FakeAuditoriaService(), catalogo);

        await handler.Handle(new CriarImovelCommand(ClienteA, "Box 1", TipoImovel.Galpao, null, null, null,
            Finalidade: "Showroom", AreaSetor: "Mezanino"), default);
        var segundo = await handler.Handle(new CriarImovelCommand(ClienteA, "Box 2", TipoImovel.Galpao, null, null, null,
            Finalidade: "SHOWROOM", AreaSetor: null), default);

        segundo.Finalidade.Should().Be("Showroom");
        segundo.AreaSetor.Should().BeNull();
        opcoes.Itens.Should().HaveCount(9);
        opcoes.Itens.Should().OnlyContain(o => o.ClienteId == ClienteA && o.TenantId == Tenant);

        var doLocador = await catalogo.ListarAsync(ClienteA);
        doLocador.Finalidades.Should().Equal("Estoque", "Galpão", "Loja", "Loja + Estoque", "Showroom");
        doLocador.AreasSetor.Should().Equal("1º andar", "Galeria", "Mezanino", "Térreo");

        var outroLocador = await catalogo.ListarAsync(ClienteB);
        outroLocador.Finalidades.Should().NotContain("Showroom");
    }

    [Fact]
    public async Task Residencial_ignora_finalidade_e_area()
    {
        var repo = new FakeImovelRepository();
        var opcoes = new FakeOpcaoImovelRepository();
        var handler = new CriarImovelCommandHandler(
            repo, new FakeCurrentTenant(Tenant), new FakeAuditoriaService(), new CatalogoOpcoesImovel(opcoes));

        var dto = await handler.Handle(new CriarImovelCommand(ClienteA, "Apto", TipoImovel.Residencial, null, null, null,
            Finalidade: "Showroom", AreaSetor: "Mezanino"), default);

        dto.Finalidade.Should().BeNull();
        dto.AreaSetor.Should().BeNull();
        opcoes.Itens.Should().BeEmpty();
    }

    [Fact]
    public async Task Atualizar_para_residencial_limpa_finalidade_e_area()
    {
        var repo = new FakeImovelRepository();
        var imovel = new Imovel(Tenant, ClienteA, "Loja", TipoImovel.Comercial);
        imovel.DefinirClassificacaoComercial("Loja", "Galeria");
        repo.Itens.Add(imovel);
        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new AtualizarImovelCommandHandler(
            repo, gestor, new FakeAuthService(), new FakeAuditoriaService(), new CatalogoOpcoesImovel(new FakeOpcaoImovelRepository()));

        var dto = await handler.Handle(new AtualizarImovelCommand(
            imovel.Id, "Loja", TipoImovel.Residencial, null, null, StatusAtivoInativo.Ativo, null,
            Finalidade: "Loja", AreaSetor: "Galeria"), default);

        dto!.Finalidade.Should().BeNull();
        dto.AreaSetor.Should().BeNull();
    }

    [Fact]
    public async Task Validator_finalidade_acima_do_limite_falha()
    {
        var cmd = Comando(tipo: TipoImovel.Comercial) with { Finalidade = new string('x', 61) };
        var result = await new CriarImovelCommandValidator(new FakeImovelRepository()).TestValidateAsync(cmd);
        result.ShouldHaveValidationErrorFor(x => x.Finalidade);
    }

    [Fact]
    public async Task Incluir_imovel_em_locador_inativo_falha()
    {
        var repo = new FakeImovelRepository();
        repo.LocadoresInativos.Add(ClienteA);
        var handler = new CriarImovelCommandHandler(repo, new FakeCurrentTenant(Tenant), new FakeAuditoriaService(),
            new CatalogoOpcoesImovel(new FakeOpcaoImovelRepository()));

        await handler.Invoking(h => h.Handle(Comando(), default))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("*locador está inativo*");
        repo.Itens.Should().BeEmpty();
    }

    [Fact]
    public async Task Reativar_imovel_de_locador_inativo_falha_mas_editar_inativo_e_permitido()
    {
        var repo = new FakeImovelRepository();
        repo.LocadoresInativos.Add(ClienteA);
        var imovel = new Imovel(Tenant, ClienteA, "Apto", TipoImovel.Residencial);
        imovel.Inativar();
        repo.Itens.Add(imovel);
        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new AtualizarImovelCommandHandler(repo, gestor, new FakeAuthService(), new FakeAuditoriaService(),
            new CatalogoOpcoesImovel(new FakeOpcaoImovelRepository()));

        await handler.Invoking(h => h.Handle(
                new AtualizarImovelCommand(imovel.Id, "Apto", TipoImovel.Residencial, null, null, StatusAtivoInativo.Ativo, null), default))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("*locador está inativo*");
        imovel.Status.Should().Be(StatusAtivoInativo.Inativo);

        var dto = await handler.Handle(
            new AtualizarImovelCommand(imovel.Id, "Apto renomeado", TipoImovel.Residencial, null, null, StatusAtivoInativo.Inativo, null), default);
        dto!.Nome.Should().Be("Apto renomeado");
    }
}
