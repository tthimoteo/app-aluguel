using Aluguel.Application.Abstractions;
using Aluguel.Application.Cobrancas;
using Aluguel.Application.Cobrancas.GerarListagemCobrancasPdf;
using Aluguel.Application.Cobrancas.ListarCobrancas;
using Aluguel.Application.UnitTests.Fakes;
using FluentAssertions;
using MediatR;
using Xunit;

namespace Aluguel.Application.UnitTests;

public class ListagemCobrancasPdfTests
{
    private static readonly Guid ClienteId = Guid.Parse("6f9619ff-8b86-d011-b42d-00cf4fc964ff");
    private static readonly Guid ImovelId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Fact]
    public async Task Pdf_da_listagem_respeita_situacao_e_periodo_filtrados()
    {
        var repo = new FakeCobrancaRepository();
        repo.Listagem.Add(Item("12/2026", pago: false, 2191.45m));
        repo.Listagem.Add(Item("11/2026", pago: true, 1800m));

        var listar = new ListarCobrancasQueryHandler(
            repo,
            new FakeClienteRepository(),
            new FakePlanoRepository(),
            new FakeCurrentUser(Guid.NewGuid(), null, ehAdministrador: true),
            new FakeAuthService());
        var pdf = new FakeListagemPdf();
        var handler = new GerarListagemCobrancasPdfQueryHandler(new SenderDaListagem(listar), pdf);

        var bytes = await handler.Handle(
            new GerarListagemCobrancasPdfQuery(
                null,
                ImovelId,
                false,
                new DateOnly(2026, 12, 1),
                new DateOnly(2026, 12, 31)),
            CancellationToken.None);

        bytes.Should().Equal(1, 2, 3);
        repo.UltimoPago.Should().BeFalse();
        repo.UltimaDataInicio.Should().Be(new DateOnly(2026, 12, 1));
        repo.UltimaDataFim.Should().Be(new DateOnly(2026, 12, 31));
        pdf.Ultima.Should().NotBeNull();
        pdf.Ultima!.Itens.Should().ContainSingle();
        pdf.Ultima.Itens[0].Competencia.Should().Be("12/2026");
        pdf.Ultima.Itens[0].Pagamento.Should().Be("Pendente");
        pdf.Ultima.ResumoFiltros.Should().Contain("pendentes");
        pdf.Ultima.ResumoFiltros.Should().Contain("01/12/2026 a 31/12/2026");
    }

    private static CobrancaListItemDto Item(string competencia, bool pago, decimal valor) =>
        new(
            Guid.NewGuid(),
            ClienteId,
            "Cliente Demo",
            ImovelId,
            "Apto Rio de Janeiro",
            "Inquilino Demo",
            competencia,
            valor,
            "Emitida",
            pago,
            pago ? new DateOnly(2026, 12, 5) : null,
            true,
            true,
            false,
            pago);

    private sealed class FakeListagemPdf : IListagemCobrancasPdfGenerator
    {
        public ListagemCobrancasPdf? Ultima { get; private set; }

        public byte[] Gerar(ListagemCobrancasPdf listagem)
        {
            Ultima = listagem;
            return [1, 2, 3];
        }
    }

    private sealed class SenderDaListagem(ListarCobrancasQueryHandler listar) : ISender
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            if (request is ListarCobrancasQuery query)
                return (Task<TResponse>)(object)listar.Handle(query, cancellationToken);
            throw new NotSupportedException(request.GetType().Name);
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
            where TRequest : IRequest =>
            throw new NotSupportedException();

        public Task<object?> Send(object request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(
            IStreamRequest<TResponse> request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
