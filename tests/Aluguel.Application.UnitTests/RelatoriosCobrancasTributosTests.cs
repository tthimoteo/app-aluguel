using Aluguel.Application.Abstractions;
using Aluguel.Application.Relatorios;
using Aluguel.Application.Relatorios.ListarCobrancasRelatorio;
using Aluguel.Application.UnitTests.Fakes;
using Aluguel.Domain.Fiscal;
using Aluguel.Domain.Imoveis;
using FluentAssertions;
using Xunit;

namespace Aluguel.Application.UnitTests;

public class RelatoriosCobrancasTributosTests
{
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid ClienteA = Guid.NewGuid();

    private static NotaFiscalServico Nota(string competencia, decimal aluguel, bool emitida = true)
    {
        var n = new NotaFiscalServico(Tenant, ClienteA, Guid.NewGuid(), competencia, valorServico: aluguel, valorAluguel: aluguel);
        n.DefinirCalculoCbsResidencial(CbsResidencialCalculo.Calcular(aluguel));
        if (emitida) n.MarcarEmitida(1, "1", "chave", Guid.NewGuid(), DateTimeOffset.UtcNow);
        return n;
    }

    [Fact]
    public void Apura_ibs_cbs_gerados_e_recebidos_por_competencia()
    {
        var paga = Nota("01/2027", 3500m);        // CBS 88.89, IBS 0.85
        var aberta = Nota("01/2027", 3500m);
        var outraComp = Nota("02/2027", 2000m);   // CBS 42.09, IBS 0.40
        var rascunho = Nota("02/2027", 3500m, emitida: false);
        var pagos = new Dictionary<Guid, decimal>
        {
            [paga.Id] = paga.ValorFaturado,
            [outraComp.Id] = outraComp.ValorFaturado / 2, // pagamento parcial
        };

        var t = TributosRelatorio.Apurar([paga, aberta, outraComp, rascunho], pagos, c => c, c => c);

        t.CbsGerado.Should().Be(88.89m * 2 + 42.09m);
        t.IbsGerado.Should().Be(0.85m * 2 + 0.40m);
        t.TotalGerado.Should().Be(t.CbsGerado + t.IbsGerado);
        t.CbsRecebido.Should().Be(88.89m + 21.05m);   // 42.09 × 50% arredondado
        t.IbsRecebido.Should().Be(0.85m + 0.20m);
        t.TotalAReceber.Should().Be(t.TotalGerado - t.TotalRecebido);
        t.BaseCalculo.Should().Be(2849m * 2 + 1349m);
        t.PorCompetencia.Select(c => c.Competencia).Should().Equal("01/2027", "02/2027");
        t.PorCompetencia[0].CbsRecebido.Should().Be(88.89m);
    }

    [Theory]
    [InlineData(true, "2026-12-01", "Pago")]
    [InlineData(false, "2026-12-20", "Atrasado")]
    [InlineData(false, "2026-12-26", "Pendente")]
    [InlineData(false, "2027-01-10", "Pendente")]
    public void Classifica_status_da_cobranca(bool pago, string vencimento, string esperado)
    {
        var hoje = new DateOnly(2026, 12, 26);
        StatusCobrancaRelatorioRegra.Classificar(pago, DateOnly.Parse(vencimento), hoje)
            .ToString().Should().Be(esperado);
    }

    [Fact]
    public void Soma_totais_da_lista()
    {
        LinhaRelatorioCobrancaDto Linha(decimal valor, decimal? pago) => new(
            Guid.NewGuid(), "01/2027", new DateOnly(2027, 1, 10), ClienteA, "L", Guid.NewGuid(), "I", "Comercial",
            null, null, null, valor, 10m, 1m, pago, pago is null ? null : new DateOnly(2027, 1, 9),
            pago is null ? "Pendente" : "Pago");

        var totais = RelatorioCobrancasDto.Somar([Linha(1000m, 1000m), Linha(500m, null), Linha(250m, 200m)]);

        totais.Quantidade.Should().Be(3);
        totais.ValorFaturado.Should().Be(1750m);
        totais.Cbs.Should().Be(30m);
        totais.Ibs.Should().Be(3m);
        totais.ValorPago.Should().Be(1200m);
        totais.ValorEmAberto.Should().Be(500m);
    }

    [Fact]
    public async Task Consulta_de_gestor_fica_no_proprio_locador_e_normaliza_filtros()
    {
        var repo = new FakeRelatorioRepository();
        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var handler = new ListarCobrancasRelatorioQueryHandler(repo, gestor, new FakeAuthService());

        await handler.Handle(new ListarCobrancasRelatorioQuery(
            Tipo: TipoImovel.Comercial, Finalidade: "  loja ", AreaSetor: " ",
            Status: StatusCobrancaRelatorio.Atrasado), default);

        repo.Filtro!.ClienteId.Should().Be(ClienteA);
        repo.Filtro.Finalidade.Should().Be("loja");
        repo.Filtro.AreaSetor.Should().BeNull();
        repo.Filtro.Tipo.Should().Be(TipoImovel.Comercial);
        repo.Filtro.Status.Should().Be(StatusCobrancaRelatorio.Atrasado);
    }

    [Fact]
    public async Task Consulta_de_gestor_em_outro_locador_exige_vinculo()
    {
        var repo = new FakeRelatorioRepository();
        var gestor = new FakeCurrentUser(Guid.NewGuid(), ClienteA, ehAdministrador: false);
        var outro = Guid.NewGuid();
        var auth = new FakeAuthService();
        auth.Vinculos.Add(new VinculoClienteDto(outro, "Outro", "Analista", "Ativo"));

        await new ListarCobrancasRelatorioQueryHandler(repo, gestor, auth)
            .Handle(new ListarCobrancasRelatorioQuery(ClienteId: outro), default);
        repo.Filtro!.ClienteId.Should().Be(outro);

        await new ListarCobrancasRelatorioQueryHandler(repo, gestor, new FakeAuthService())
            .Invoking(h => h.Handle(new ListarCobrancasRelatorioQuery(ClienteId: Guid.NewGuid()), default))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Consulta_com_periodo_invertido_falha()
    {
        var admin = new FakeCurrentUser(Guid.NewGuid(), null, ehAdministrador: true);
        var handler = new ListarCobrancasRelatorioQueryHandler(new FakeRelatorioRepository(), admin, new FakeAuthService());

        await handler.Invoking(h => h.Handle(new ListarCobrancasRelatorioQuery(
                DataInicio: new DateOnly(2027, 2, 1), DataFim: new DateOnly(2027, 1, 1)), default))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    private sealed class FakeRelatorioRepository : IRelatorioRepository
    {
        public RelatorioCobrancasFiltroDto? Filtro { get; private set; }

        public Task<RelatorioPainelDto> ObterPainelAsync(Guid? clienteId, Guid? imovelId, int? ano, int? mes,
            DateOnly? dataInicio, DateOnly? dataFim, int? diasAtrasoMinimos, DateOnly hoje, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<RelatorioCobrancasDto> ListarCobrancasAsync(
            RelatorioCobrancasFiltroDto filtro, DateOnly hoje, CancellationToken ct = default)
        {
            Filtro = filtro;
            return Task.FromResult(new RelatorioCobrancasDto(filtro, [], RelatorioCobrancasDto.Somar([]), [], []));
        }
    }
}
