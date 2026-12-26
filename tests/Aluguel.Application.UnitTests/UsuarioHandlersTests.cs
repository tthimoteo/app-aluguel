using Aluguel.Application.Abstractions;
using Aluguel.Application.Usuarios;
using Aluguel.Application.Usuarios.AlterarSenhaUsuario;
using Aluguel.Application.Usuarios.AtualizarUsuario;
using Aluguel.Application.Usuarios.CriarUsuario;
using Aluguel.Application.Usuarios.ListarUsuarios;
using Aluguel.Application.Usuarios.ObterUsuarioPorId;
using Aluguel.Application.Usuarios.RemoverUsuario;
using Aluguel.Application.UnitTests.Fakes;
using Aluguel.Domain.Usuarios;
using FluentAssertions;
using FluentValidation.TestHelper;
using Xunit;

namespace Aluguel.Application.UnitTests;

public class UsuarioHandlersTests
{
    private static readonly Guid Tenant = Guid.Parse("2e8c8210-56a6-4078-9cde-f61fd6142ae8");
    private static readonly Guid ClienteA = Guid.Parse("6f9619ff-8b86-d011-b42d-00cf4fc964ff");
    private static readonly Guid ClienteB = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static UsuarioDto Usuario(Guid id, Guid cliente, string status = "Ativo") =>
        new(id, Tenant, cliente, "Nome", "u@demo.local", null, null, "Analista", status, null);

    private static FakeAuthService Auth(params (Guid clienteId, string perfil)[] vinculos)
    {
        var auth = new FakeAuthService();
        foreach (var (clienteId, perfil) in vinculos)
            auth.Vinculos.Add(new VinculoClienteDto(clienteId, "Cliente", perfil, "Ativo"));
        return auth;
    }

    [Fact]
    public async Task Criar_define_tenant_do_contexto_e_normaliza_cpf()
    {
        var service = new FakeUsuarioService();
        var handler = new CriarUsuarioCommandHandler(service, new FakeCurrentTenant(Tenant), new FakeAuditoriaService());

        var cmd = new CriarUsuarioCommand(ClienteA, "  Ana  ", "  ana@demo.local ",
            "390.533.447-05", "11999998888", PerfilUsuario.Analista, "Senha@12345");

        var dto = await handler.Handle(cmd, default);

        dto.TenantId.Should().Be(Tenant);
        service.CriouVezes.Should().Be(1);
        service.UltimoCriado!.Cpf.Should().Be("39053344705");   // máscara removida
        service.UltimoCriado!.Email.Should().Be("ana@demo.local"); // trim
        service.UltimoCriado!.ClienteId.Should().Be(ClienteA);
    }

    [Fact]
    public async Task Criar_sem_tenant_lanca()
    {
        var handler = new CriarUsuarioCommandHandler(new FakeUsuarioService(), new FakeCurrentTenant(null), new FakeAuditoriaService());
        var cmd = new CriarUsuarioCommand(ClienteA, "Ana", "ana@demo.local", null, null,
            PerfilUsuario.Analista, "Senha@12345");

        var act = () => handler.Handle(cmd, default);
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Gestor_nao_atualiza_usuario_sem_vinculo()
    {
        var service = new FakeUsuarioService();
        var alvo = Usuario(Guid.NewGuid(), ClienteB);
        service.Itens.Add(alvo);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new AtualizarUsuarioCommandHandler(service, gestor, Auth(), new FakeAuditoriaService());

        var act = () => handler.Handle(new AtualizarUsuarioCommand(alvo.Id, ClienteB, "Novo", alvo.Email, null,
            PerfilUsuario.Analista, StatusUsuario.Ativo), default);

        await act.Should().ThrowAsync<InvalidOperationException>();
        service.UltimaAtualizacao.Should().BeNull();
    }

    [Fact]
    public async Task Gestor_atualiza_usuario_do_proprio_cliente()
    {
        var service = new FakeUsuarioService();
        var alvo = Usuario(Guid.NewGuid(), ClienteA);
        service.Itens.Add(alvo);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new AtualizarUsuarioCommandHandler(service, gestor, Auth(), new FakeAuditoriaService());

        var dto = await handler.Handle(new AtualizarUsuarioCommand(alvo.Id, ClienteA, "Novo Nome", "novo@demo.local",
            "11333334444", PerfilUsuario.Gestor, StatusUsuario.Ativo), default);

        dto!.Nome.Should().Be("Novo Nome");
        dto.Email.Should().Be("novo@demo.local");
        dto.Perfil.Should().Be("Gestor");
    }

    [Fact]
    public async Task Gestor_atualiza_usuario_de_cliente_vinculado()
    {
        var service = new FakeUsuarioService();
        var alvo = Usuario(Guid.NewGuid(), ClienteB);
        service.Itens.Add(alvo);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new AtualizarUsuarioCommandHandler(service, gestor, Auth((ClienteB, "Gestor")), new FakeAuditoriaService());

        var dto = await handler.Handle(new AtualizarUsuarioCommand(alvo.Id, ClienteB, "Outro", alvo.Email, null,
            PerfilUsuario.Analista, StatusUsuario.Ativo), default);

        dto!.Nome.Should().Be("Outro");
        service.UltimoClienteAtualizado.Should().Be(ClienteB);
    }

    [Fact]
    public async Task Administrador_atualiza_qualquer_cliente()
    {
        var service = new FakeUsuarioService();
        var alvo = Usuario(Guid.NewGuid(), ClienteB);
        service.Itens.Add(alvo);

        var admin = new FakeCurrentUser(Guid.NewGuid(), clienteId: null, ehAdministrador: true);
        var handler = new AtualizarUsuarioCommandHandler(service, admin, Auth(), new FakeAuditoriaService());

        var dto = await handler.Handle(new AtualizarUsuarioCommand(alvo.Id, ClienteB, "Editado", alvo.Email, null,
            PerfilUsuario.Analista, StatusUsuario.Inativo), default);

        dto!.Nome.Should().Be("Editado");
        dto.Status.Should().Be("Inativo");
    }

    [Fact]
    public async Task Remover_o_proprio_usuario_lanca()
    {
        var service = new FakeUsuarioService();
        var eu = Usuario(Guid.NewGuid(), ClienteA);
        service.Itens.Add(eu);

        var gestor = new FakeCurrentUser(eu.Id, ClienteA, ehAdministrador: false);
        var handler = new RemoverUsuarioCommandHandler(service, gestor, Auth());

        var act = () => handler.Handle(new RemoverUsuarioCommand(eu.Id), default);
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Remover_usuario_de_outro_cliente_retorna_false()
    {
        var service = new FakeUsuarioService();
        var alvo = Usuario(Guid.NewGuid(), ClienteB);
        service.Itens.Add(alvo);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new RemoverUsuarioCommandHandler(service, gestor, Auth());

        (await handler.Handle(new RemoverUsuarioCommand(alvo.Id), default)).Should().BeFalse();
        service.RemoveuVezes.Should().Be(0);
    }

    [Fact]
    public async Task Remover_usuario_no_escopo_desativa()
    {
        var service = new FakeUsuarioService();
        var alvo = Usuario(Guid.NewGuid(), ClienteA);
        service.Itens.Add(alvo);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new RemoverUsuarioCommandHandler(service, gestor, Auth());

        (await handler.Handle(new RemoverUsuarioCommand(alvo.Id), default)).Should().BeTrue();
        service.RemoveuVezes.Should().Be(1);
    }

    [Fact]
    public async Task Obter_fora_do_escopo_retorna_null()
    {
        var service = new FakeUsuarioService();
        var alvo = Usuario(Guid.NewGuid(), ClienteB);
        service.Itens.Add(alvo);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new ObterUsuarioPorIdQueryHandler(service, gestor, Auth());

        (await handler.Handle(new ObterUsuarioPorIdQuery(alvo.Id), default)).Should().BeNull();
    }

    [Fact]
    public async Task Listar_como_gestor_sem_clienteId_usa_o_proprio_cliente()
    {
        var service = new FakeUsuarioService();
        service.Itens.Add(Usuario(Guid.NewGuid(), ClienteA));
        service.Itens.Add(Usuario(Guid.NewGuid(), ClienteB));

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new ListarUsuariosQueryHandler(service, gestor, Auth());

        var pagina = await handler.Handle(new ListarUsuariosQuery(), default);

        pagina.Total.Should().Be(1);
        pagina.Itens.Should().OnlyContain(u => u.ClienteId == ClienteA);
    }

    [Fact]
    public async Task Listar_como_gestor_de_cliente_vinculado_usa_o_solicitado()
    {
        var service = new FakeUsuarioService();
        service.Itens.Add(Usuario(Guid.NewGuid(), ClienteA));
        service.Itens.Add(Usuario(Guid.NewGuid(), ClienteB));

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new ListarUsuariosQueryHandler(service, gestor, Auth((ClienteB, "Gestor")));

        var pagina = await handler.Handle(new ListarUsuariosQuery(ClienteId: ClienteB), default);

        pagina.Total.Should().Be(1);
        pagina.Itens.Should().OnlyContain(u => u.ClienteId == ClienteB);
    }

    [Fact]
    public async Task Listar_filtra_pelo_status_do_vinculo()
    {
        var service = new FakeUsuarioService();
        service.Itens.Add(Usuario(Guid.NewGuid(), ClienteA));
        service.Itens.Add(Usuario(Guid.NewGuid(), ClienteA, "Inativo"));

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new ListarUsuariosQueryHandler(service, gestor, Auth());

        var ativos = await handler.Handle(new ListarUsuariosQuery(Status: StatusUsuario.Ativo), default);
        var todos = await handler.Handle(new ListarUsuariosQuery(), default);

        ativos.Total.Should().Be(1);
        ativos.Itens.Should().OnlyContain(u => u.Status == "Ativo");
        todos.Total.Should().Be(2);
    }

    [Fact]
    public async Task Listar_como_gestor_sem_vinculo_lanca()
    {
        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new ListarUsuariosQueryHandler(new FakeUsuarioService(), gestor, Auth());

        var act = () => handler.Handle(new ListarUsuariosQuery(ClienteId: ClienteB), default);
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Listar_como_admin_sem_cliente_lanca()
    {
        var admin = new FakeCurrentUser(Guid.NewGuid(), clienteId: null, ehAdministrador: true);
        var handler = new ListarUsuariosQueryHandler(new FakeUsuarioService(), admin, Auth());

        var act = () => handler.Handle(new ListarUsuariosQuery(), default);
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Administrador_redefine_senha_do_usuario()
    {
        var service = new FakeUsuarioService();
        var alvo = Usuario(Guid.NewGuid(), ClienteB);
        service.Itens.Add(alvo);

        var admin = new FakeCurrentUser(Guid.NewGuid(), clienteId: null, ehAdministrador: true);
        var auditoria = new FakeAuditoriaService();
        var handler = new AlterarSenhaUsuarioCommandHandler(service, admin, Auth(), auditoria);

        var ok = await handler.Handle(
            new AlterarSenhaUsuarioCommand(alvo.Id, ClienteB, "NovaSenha@123"), default);

        ok.Should().BeTrue();
        service.RedefiniuSenhaVezes.Should().Be(1);
        service.UltimoIdSenhaRedefinida.Should().Be(alvo.Id);
        service.UltimaSenhaRedefinida.Should().Be("NovaSenha@123");
        auditoria.Registros.Should().ContainSingle(r =>
            r.Resumo != null && r.Resumo.Contains("Senha redefinida", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Gestor_nao_pode_redefinir_senha()
    {
        var service = new FakeUsuarioService();
        var alvo = Usuario(Guid.NewGuid(), ClienteA);
        service.Itens.Add(alvo);

        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new AlterarSenhaUsuarioCommandHandler(service, gestor, Auth(), new FakeAuditoriaService());

        var act = () => handler.Handle(
            new AlterarSenhaUsuarioCommand(alvo.Id, ClienteA, "NovaSenha@123"), default);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Administrador*");
        service.RedefiniuSenhaVezes.Should().Be(0);
    }

    [Fact]
    public async Task Alterar_senha_exige_minimo_10_caracteres()
    {
        var result = await new AlterarSenhaUsuarioCommandValidator()
            .TestValidateAsync(new AlterarSenhaUsuarioCommand(Guid.NewGuid(), ClienteA, "curta"));

        result.ShouldHaveValidationErrorFor(x => x.NovaSenha);
    }
}
