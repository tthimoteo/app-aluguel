using Aluguel.Application.Abstractions;
using Aluguel.Application.Cobrancas;
using Aluguel.Application.Cobrancas.GerarCobranca;
using Aluguel.Application.Cobrancas.GerarCobrancasPendentes;
using Aluguel.Application.Cobrancas.ProcessarCobrancasAutomaticas;
using Aluguel.Application.UnitTests.Fakes;
using Aluguel.Domain.Assinaturas;
using Aluguel.Domain.Clientes;
using Aluguel.Domain.Contratos;
using Aluguel.Domain.Imoveis;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Aluguel.Application.UnitTests;

/// <summary>Especificação: imóvel inativo não gera cobrança por nenhum caminho (manual, pendentes, automática).</summary>
public class CobrancaImovelInativoTests
{
    private static readonly Guid Tenant = Guid.Parse("2e8c8210-56a6-4078-9cde-f61fd6142ae8");
    private static readonly DateOnly Segunda = new(2026, 12, 21);

    private sealed class Cenario
    {
        public FakeImovelRepository Imoveis { get; } = new();
        public FakeContratoRepository Contratos { get; } = new();
        public FakeClienteRepository Clientes { get; } = new();
        public FakePlanoRepository Planos { get; } = new();
        public FakeCobrancaRepository Cobrancas { get; } = new();
        public FakeGeracao Geracao { get; } = new();
        public Cliente Cliente { get; }
        public Imovel Ativo { get; }
        public Imovel Inativo { get; }

        public Cenario()
        {
            var plano = new Plano(Guid.NewGuid(), PlanoCodigo.Avancado, "Avançado", 10, 5, true, 0, 249.99m, permiteBoleto: true);
            Planos.Itens.Add(plano);
            Cliente = Cliente.CriarPessoaJuridica(Tenant, plano.Id, "Locadora LTDA", "Locadora",
                "15809930000168", "12345", "8219999", null, "gestor@demo.local", null);
            Clientes.Adicionar(Cliente);

            Ativo = NovoImovel("Ativo");
            Inativo = NovoImovel("Inativo");
            Inativo.Inativar();
        }

        private Imovel NovoImovel(string nome)
        {
            var imovel = new Imovel(Tenant, Cliente.Id, nome, TipoImovel.Residencial);
            imovel.DefinirCobranca("01/2026", PropositoLocacao.Residencial, 10, null, null);
            Imoveis.Itens.Add(imovel);
            Contratos.Itens.Add(new Contrato(Tenant, Cliente.Id, imovel.Id, Guid.NewGuid(), $"CT-{nome}",
                new DateOnly(2026, 1, 1), 10, 2000m, periodicidadeCobranca: PeriodicidadeCobranca.Semanal,
                cobrancaAutomatica: true, emiteNfse: false, tipoSemanaCobranca: TipoSemanaCobranca.SemanaUtil));
            return imovel;
        }

        public IServiceScopeFactory Escopos()
        {
            var servicos = new Dictionary<Type, object>
            {
                [typeof(IImovelRepository)] = Imoveis,
                [typeof(IContratoRepository)] = Contratos,
                [typeof(IClienteRepository)] = Clientes,
                [typeof(IPlanoRepository)] = Planos,
                [typeof(ICobrancaRepository)] = Cobrancas,
                [typeof(IInquilinoRepository)] = new FakeInquilinoRepository(),
                [typeof(ICobrancaGeracaoService)] = Geracao,
            };
            return new ScopeFactory(servicos);
        }
    }

    [Fact]
    public async Task Geracao_manual_de_imovel_inativo_e_recusada()
    {
        var c = new Cenario();
        var admin = new FakeCurrentUser(Guid.NewGuid(), clienteId: null, ehAdministrador: true);
        var handler = new GerarCobrancaCommandHandler(c.Imoveis, c.Contratos, c.Clientes, c.Planos, c.Geracao, admin, new FakeAuthService());

        await handler.Invoking(h => h.Handle(new GerarCobrancaCommand(c.Inativo.Id, "S52/2026", 2000m, false, null, false, null, false, null, 10, false), default))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("*Somente imóveis ativos*");

        c.Geracao.Imoveis.Should().BeEmpty();
    }

    [Fact]
    public async Task Gerar_pendentes_ignora_imovel_inativo()
    {
        var c = new Cenario();
        var admin = new FakeCurrentUser(Guid.NewGuid(), clienteId: null, ehAdministrador: true);
        var handler = new GerarCobrancasPendentesCommandHandler(admin, new FakeAuthService(), c.Clientes, c.Escopos());

        var resultado = await handler.Handle(new GerarCobrancasPendentesCommand(), default);

        c.Geracao.Imoveis.Should().Equal(c.Ativo.Id);
        resultado.Geradas.Should().Be(1);
    }

    [Fact]
    public async Task Cobranca_automatica_ignora_imovel_inativo()
    {
        var c = new Cenario();
        var handler = new ProcessarCobrancasAutomaticasCommandHandler(c.Contratos, c.Escopos());

        var resultado = await handler.Handle(new ProcessarCobrancasAutomaticasCommand(Segunda), default);

        c.Geracao.Imoveis.Should().Equal(c.Ativo.Id);
        resultado.Geradas.Should().Be(1);
        resultado.Ignoradas.Should().Be(1);
    }

    private sealed class FakeGeracao : ICobrancaGeracaoService
    {
        public List<Guid> Imoveis { get; } = [];

        public Task<CobrancaDetalheDto> GerarAsync(GerarCobrancaParametros parametros, CancellationToken ct = default)
        {
            Imoveis.Add(parametros.Imovel.Id);
            return Task.FromResult<CobrancaDetalheDto>(null!);
        }
    }

    private sealed class ScopeFactory(Dictionary<Type, object> servicos) : IServiceScopeFactory, IServiceScope, IServiceProvider
    {
        public IServiceScope CreateScope() => this;
        public IServiceProvider ServiceProvider => this;
        public object? GetService(Type serviceType) => servicos.GetValueOrDefault(serviceType);
        public void Dispose() { }
    }
}
