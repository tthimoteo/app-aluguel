using Aluguel.Application.Clientes;
using Aluguel.Application.Clientes.AtualizarCliente;
using Aluguel.Application.Clientes.CriarCliente;
using Aluguel.Application.Clientes.RemoverCliente;
using Aluguel.Application.UnitTests.Fakes;
using Aluguel.Domain.Assinaturas;
using Aluguel.Domain.Clientes;
using Aluguel.Domain.Imoveis;
using FluentAssertions;
using Xunit;

namespace Aluguel.Application.UnitTests;

public class ClienteHandlersTests
{
    private static readonly Guid Tenant = Guid.Parse("2e8c8210-56a6-4078-9cde-f61fd6142ae8");

    private static AtualizarClienteCommandHandler HandlerAtualizar(
        FakeClienteRepository repo,
        FakeCurrentUser user,
        FakePlanoRepository? planos = null,
        FakeImovelRepository? imoveis = null,
        FakeUsuarioService? usuarios = null) =>
        new(repo, planos ?? new FakePlanoRepository(), imoveis ?? new FakeImovelRepository(),
            usuarios ?? new FakeUsuarioService(), user, new FakeAuditoriaService());

    private static CriarClienteCommandHandler HandlerCriar(
        FakeClienteRepository repo,
        FakeCurrentTenant tenant,
        FakeCurrentUser? user = null,
        FakePlanoRepository? planos = null) =>
        new(repo, planos ?? new FakePlanoRepository(), tenant,
            user ?? new FakeCurrentUser(Guid.NewGuid(), null, ehAdministrador: true),
            new FakeAuditoriaService());

    private static AtualizarClienteCommand CmdAtualizar(
        Guid id,
        Guid? planoId = null,
        int? planoMaxImoveis = null,
        bool? planoPermiteNfse = null,
        string? nome = null,
        string? telefone = null,
        string? email = null,
        StatusCliente? status = null) =>
        new(id, planoId, planoMaxImoveis, planoPermiteNfse, nome, null,
            null, null, null, null, null, null, null, null, telefone, email, null, status);

    [Fact]
    public async Task Criar_define_tenant_do_contexto_e_persiste()
    {
        var repo = new FakeClienteRepository();
        var handler = HandlerCriar(repo, new FakeCurrentTenant(Tenant));

        var cmd = new CriarClienteCommand(TipoPessoa.PF, null, null, null, "João", "390.533.447-05", null,
            null, null, null, null, null, null, null, null, null, null, null,
            new EnderecoInput("Rua A", "10", null, "Centro", "SP", "sp", "01001000"));

        var dto = await handler.Handle(cmd, default);

        dto.TenantId.Should().Be(Tenant);
        dto.Cpf.Should().Be("39053344705");
        dto.Endereco.Uf.Should().Be("SP");
        dto.TipoPessoa.Should().Be("PF");
        repo.Itens.Should().ContainSingle();
        repo.SalvouVezes.Should().Be(1);
    }

    [Fact]
    public async Task Criar_sem_tenant_lanca()
    {
        var handler = HandlerCriar(new FakeClienteRepository(), new FakeCurrentTenant(null));
        var cmd = new CriarClienteCommand(TipoPessoa.PF, null, null, null, "João", "39053344705", null,
            null, null, null, null, null, null, null, null, null, null, null, null);

        var act = () => handler.Handle(cmd, default);
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Criar_nao_admin_lanca()
    {
        var gestor = new FakeCurrentUser(Guid.NewGuid(), Guid.NewGuid(), ehAdministrador: false);
        var handler = HandlerCriar(new FakeClienteRepository(), new FakeCurrentTenant(Tenant), gestor);
        var cmd = new CriarClienteCommand(TipoPessoa.PF, null, null, null, "João", "39053344705", null,
            null, null, null, null, null, null, null, null, null, null, null, null);

        var act = () => handler.Handle(cmd, default);
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Administrador*");
    }

    [Fact]
    public async Task Criar_com_plano_pro_define_limites()
    {
        var repo = new FakeClienteRepository();
        var pro = new Plano(
            Guid.Parse("11111111-1111-1111-1111-111111111105"),
            PlanoCodigo.Pro, "Pro", null, null, true, 0, null, permiteBoleto: true);
        var planos = new FakePlanoRepository();
        planos.Itens.Add(pro);
        var handler = HandlerCriar(repo, new FakeCurrentTenant(Tenant), planos: planos);

        var dto = await handler.Handle(new CriarClienteCommand(
            TipoPessoa.PF, pro.Id, 7, true, "João", "39053344705", null,
            null, null, null, null, "6821801", "990301", "020201", "200027", "SimplesNacional",
            null, null, null), default);

        dto.PlanoId.Should().Be(pro.Id);
        dto.PlanoMaxImoveis.Should().Be(7);
        dto.PlanoPermiteNfse.Should().BeTrue();
        dto.CnaePrincipal.Should().Be("6821801");
        dto.CodigoServico.Should().Be("990301");
        dto.CodigoIndicadorOperacao.Should().Be("020201");
        dto.ClassificacaoTributaria.Should().Be("200027");
        dto.RegimeTributario.Should().Be("SimplesNacional");
    }

    [Fact]
    public async Task Listar_locadores_filtra_por_status()
    {
        var repo = new FakeClienteRepository();
        var ativo = Cliente.CriarPessoaFisica(Tenant, null, "Ativo", "39053344705", null, null, null, null);
        var inativo = Cliente.CriarPessoaFisica(Tenant, null, "Inativo", "11144477735", null, null, null, null);
        inativo.DefinirStatus(StatusCliente.Inativo);
        repo.Adicionar(ativo);
        repo.Adicionar(inativo);
        var handler = new Aluguel.Application.Clientes.ListarClientes.ListarClientesQueryHandler(repo);

        var soAtivos = await handler.Handle(new Aluguel.Application.Clientes.ListarClientes.ListarClientesQuery(Status: StatusCliente.Ativo), default);
        var todos = await handler.Handle(new Aluguel.Application.Clientes.ListarClientes.ListarClientesQuery(), default);

        soAtivos.Total.Should().Be(1);
        soAtivos.Itens.Should().ContainSingle(c => c.Nome == "Ativo");
        todos.Total.Should().Be(2);
    }

    [Fact]
    public async Task Atualizar_inexistente_retorna_null()
    {
        var admin = new FakeCurrentUser(Guid.NewGuid(), clienteId: null, ehAdministrador: true);
        var handler = HandlerAtualizar(new FakeClienteRepository(), admin);
        (await handler.Handle(CmdAtualizar(Guid.NewGuid(), nome: "Novo"), default)).Should().BeNull();
    }

    [Fact]
    public async Task Atualizar_pf_altera_dados()
    {
        var repo = new FakeClienteRepository();
        var cliente = Cliente.CriarPessoaFisica(Tenant, null, "Antigo", "39053344705", null, null, null, null);
        repo.Adicionar(cliente);
        var admin = new FakeCurrentUser(Guid.NewGuid(), clienteId: null, ehAdministrador: true);
        var handler = HandlerAtualizar(repo, admin);

        var dto = await handler.Handle(
            CmdAtualizar(cliente.Id, nome: "Novo Nome", telefone: "11888887777", email: "novo@x.com"), default);

        dto!.Nome.Should().Be("Novo Nome");
        dto.Telefone.Should().Be("11888887777");
        repo.SalvouVezes.Should().Be(1);
    }

    [Fact]
    public async Task Atualizar_fora_do_escopo_retorna_null()
    {
        var repo = new FakeClienteRepository();
        var cliente = Cliente.CriarPessoaFisica(Tenant, null, "Antigo", "39053344705", null, null, null, null);
        repo.Adicionar(cliente);
        var outroCliente = Guid.NewGuid();
        var gestor = new FakeCurrentUser(Guid.NewGuid(), outroCliente, ehAdministrador: false);
        var handler = HandlerAtualizar(repo, gestor);

        var dto = await handler.Handle(CmdAtualizar(cliente.Id, nome: "Novo Nome"), default);

        dto.Should().BeNull();
        repo.SalvouVezes.Should().Be(0);
    }

    [Fact]
    public async Task Inativar_locador_inativa_os_imoveis_ativos_dele()
    {
        var repo = new FakeClienteRepository();
        var cliente = Cliente.CriarPessoaFisica(Tenant, null, "Locador", "39053344705", null, null, null, null);
        repo.Adicionar(cliente);
        var imoveis = new FakeImovelRepository();
        var ativo1 = new Imovel(Tenant, cliente.Id, "Casa 1", TipoImovel.Residencial);
        var ativo2 = new Imovel(Tenant, cliente.Id, "Loja 2", TipoImovel.Comercial);
        var deOutro = new Imovel(Tenant, Guid.NewGuid(), "Outro", TipoImovel.Residencial);
        imoveis.Itens.AddRange([ativo1, ativo2, deOutro]);
        var auditoria = new FakeAuditoriaService();
        var admin = new FakeCurrentUser(Guid.NewGuid(), clienteId: null, ehAdministrador: true);
        var handler = new AtualizarClienteCommandHandler(
            repo, new FakePlanoRepository(), imoveis, new FakeUsuarioService(), admin, auditoria);

        var dto = await handler.Handle(CmdAtualizar(cliente.Id, nome: "Locador", status: StatusCliente.Inativo), default);

        dto!.Status.Should().Be(nameof(StatusCliente.Inativo));
        ativo1.Status.Should().Be(Aluguel.Domain.Common.StatusAtivoInativo.Inativo);
        ativo2.Status.Should().Be(Aluguel.Domain.Common.StatusAtivoInativo.Inativo);
        deOutro.Status.Should().Be(Aluguel.Domain.Common.StatusAtivoInativo.Ativo);
        auditoria.Registros.Should().Contain(r => r.Resumo != null && r.Resumo.Contains("inativado pela inativação do locador"));
    }

    [Theory]
    [InlineData(StatusCliente.Bloqueado)]
    [InlineData(StatusCliente.Ativo)]
    public async Task Outros_status_do_locador_nao_mexem_nos_imoveis(StatusCliente status)
    {
        var repo = new FakeClienteRepository();
        var cliente = Cliente.CriarPessoaFisica(Tenant, null, "Locador", "39053344705", null, null, null, null);
        repo.Adicionar(cliente);
        var imoveis = new FakeImovelRepository();
        var ativo = new Imovel(Tenant, cliente.Id, "Casa 1", TipoImovel.Residencial);
        imoveis.Itens.Add(ativo);
        var admin = new FakeCurrentUser(Guid.NewGuid(), clienteId: null, ehAdministrador: true);

        await HandlerAtualizar(repo, admin, imoveis: imoveis)
            .Handle(CmdAtualizar(cliente.Id, nome: "Locador", status: status), default);

        ativo.Status.Should().Be(Aluguel.Domain.Common.StatusAtivoInativo.Ativo);
    }

    [Fact]
    public async Task Atualizar_admin_altera_status_operacional()
    {
        var repo = new FakeClienteRepository();
        var cliente = Cliente.CriarPessoaFisica(Tenant, null, "Antigo", "39053344705", null, null, null, null);
        repo.Adicionar(cliente);
        var admin = new FakeCurrentUser(Guid.NewGuid(), clienteId: null, ehAdministrador: true);
        var handler = HandlerAtualizar(repo, admin);

        var dto = await handler.Handle(
            CmdAtualizar(cliente.Id, nome: "Antigo", status: StatusCliente.Bloqueado), default);

        dto!.Status.Should().Be(nameof(StatusCliente.Bloqueado));
        cliente.Status.Should().Be(StatusCliente.Bloqueado);
    }

    [Fact]
    public async Task Atualizar_plano_com_imoveis_excedentes_bloqueia()
    {
        var repo = new FakeClienteRepository();
        var planoAvancado = new Plano(Guid.NewGuid(), PlanoCodigo.Avancado, "Avançado", 10, 5, true, 0, 249.99m, permiteBoleto: true);
        var planoTrial = new Plano(Guid.NewGuid(), PlanoCodigo.Trial, "Trial", 1, 1, false, 7, 0m);
        var cliente = Cliente.CriarPessoaFisica(Tenant, planoAvancado.Id, "Locador", "39053344705", null, null, null, null);
        repo.Adicionar(cliente);

        var planos = new FakePlanoRepository();
        planos.Itens.Add(planoAvancado);
        planos.Itens.Add(planoTrial);

        var imoveis = new FakeImovelRepository();
        imoveis.Itens.Add(new Imovel(Tenant, cliente.Id, "Apto 1", TipoImovel.Residencial));
        imoveis.Itens.Add(new Imovel(Tenant, cliente.Id, "Apto 2", TipoImovel.Residencial));
        imoveis.Itens.Add(new Imovel(Tenant, cliente.Id, "Apto 3", TipoImovel.Residencial));

        var admin = new FakeCurrentUser(Guid.NewGuid(), clienteId: null, ehAdministrador: true);
        var handler = HandlerAtualizar(repo, admin, planos, imoveis);

        var act = () => handler.Handle(CmdAtualizar(cliente.Id, planoTrial.Id, nome: "Locador"), default);

        var ex = await act.Should().ThrowAsync<InvalidOperationException>();
        ex.Which.Message.Should().Contain("Trial");
        ex.Which.Message.Should().Contain("3 imóvel");
        ex.Which.Message.Should().Contain("no máximo 1");
        cliente.PlanoId.Should().Be(planoAvancado.Id);
        repo.SalvouVezes.Should().Be(0);
    }

    [Fact]
    public async Task Atualizar_plano_compativel_aplica()
    {
        var repo = new FakeClienteRepository();
        var planoTrial = new Plano(Guid.NewGuid(), PlanoCodigo.Trial, "Trial", 1, 1, false, 7, 0m);
        var planoBasico = new Plano(Guid.NewGuid(), PlanoCodigo.Basico, "Básico", 3, 1, true, 0, 49.99m);
        var cliente = Cliente.CriarPessoaFisica(Tenant, planoTrial.Id, "Locador", "39053344705", null, null, null, null);
        repo.Adicionar(cliente);

        var planos = new FakePlanoRepository();
        planos.Itens.Add(planoTrial);
        planos.Itens.Add(planoBasico);

        var imoveis = new FakeImovelRepository();
        imoveis.Itens.Add(new Imovel(Tenant, cliente.Id, "Apto 1", TipoImovel.Residencial));

        var admin = new FakeCurrentUser(Guid.NewGuid(), clienteId: null, ehAdministrador: true);
        var handler = HandlerAtualizar(repo, admin, planos, imoveis);

        var dto = await handler.Handle(CmdAtualizar(cliente.Id, planoBasico.Id, nome: "Locador"), default);

        dto!.PlanoId.Should().Be(planoBasico.Id);
        cliente.PlanoId.Should().Be(planoBasico.Id);
    }

    [Fact]
    public async Task Atualizar_plano_pro_define_limites()
    {
        var repo = new FakeClienteRepository();
        var pro = new Plano(Guid.NewGuid(), PlanoCodigo.Pro, "Pro", null, null, true, 0, null, permiteBoleto: true);
        var cliente = Cliente.CriarPessoaFisica(Tenant, null, "Locador", "39053344705", null, null, null, null);
        repo.Adicionar(cliente);
        var planos = new FakePlanoRepository();
        planos.Itens.Add(pro);
        var admin = new FakeCurrentUser(Guid.NewGuid(), null, ehAdministrador: true);
        var handler = HandlerAtualizar(repo, admin, planos);

        var dto = await handler.Handle(
            CmdAtualizar(cliente.Id, pro.Id, planoMaxImoveis: 4, planoPermiteNfse: true, nome: "Locador"),
            default);

        dto!.PlanoId.Should().Be(pro.Id);
        dto.PlanoMaxImoveis.Should().Be(4);
        dto.PlanoPermiteNfse.Should().BeTrue();
    }

    [Fact]
    public async Task Remover_inexistente_retorna_false()
    {
        var handler = new RemoverClienteCommandHandler(new FakeClienteRepository());
        (await handler.Handle(new RemoverClienteCommand(Guid.NewGuid()), default)).Should().BeFalse();
    }
}
