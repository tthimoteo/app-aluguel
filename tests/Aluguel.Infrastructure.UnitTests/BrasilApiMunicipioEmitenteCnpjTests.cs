using System.Net;
using Aluguel.Infrastructure.Integrations.NfseNacional;
using FluentAssertions;
using Xunit;

namespace Aluguel.Infrastructure.UnitTests;

public class BrasilApiMunicipioEmitenteCnpjTests
{
    [Fact]
    public async Task ObterCodigoIbge_usa_municipio_do_cnpj()
    {
        var handler = new RespostaFixa("""{"codigo_municipio_ibge":3550308,"municipio":"SAO PAULO"}""");
        var consulta = new BrasilApiMunicipioEmitenteCnpj(new Fabrica(handler));

        var ibge = await consulta.ObterCodigoIbgeAsync("15.809.930/0001-68");

        ibge.Should().Be("3550308");
        handler.Url.Should().Be("https://brasilapi.com.br/api/cnpj/v1/15809930000168");
    }

    private sealed class Fabrica(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class RespostaFixa(string json) : HttpMessageHandler
    {
        public string? Url { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri?.ToString();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            });
        }
    }
}
