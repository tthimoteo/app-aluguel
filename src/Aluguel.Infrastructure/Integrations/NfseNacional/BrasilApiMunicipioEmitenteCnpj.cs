using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Aluguel.Application.Abstractions;
using Aluguel.Application.Common.Validacoes;

namespace Aluguel.Infrastructure.Integrations.NfseNacional;

/// <summary>Consulta o município IBGE do CNPJ na BrasilAPI, fonte pública do cadastro da Receita.</summary>
public sealed class BrasilApiMunicipioEmitenteCnpj(IHttpClientFactory httpFactory) : IMunicipioEmitenteCnpj
{
    public async Task<string> ObterCodigoIbgeAsync(string cnpj, CancellationToken ct = default)
    {
        var digitos = Documento.SomenteDigitos(cnpj);
        if (digitos is not { Length: 14 })
            throw new InvalidOperationException("CNPJ do emitente inválido para consultar o município.");

        var http = httpFactory.CreateClient(nameof(BrasilApiMunicipioEmitenteCnpj));
        using var response = await http.GetAsync($"https://brasilapi.com.br/api/cnpj/v1/{digitos}", ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                "Não foi possível consultar o município do CNPJ do emitente. Tente emitir novamente.");

        var dados = await response.Content.ReadFromJsonAsync<CnpjResposta>(ct);
        var ibge = dados?.CodigoMunicipioIbge?.ToString();
        if (ibge is not { Length: 7 } || !ibge.All(char.IsDigit))
            throw new InvalidOperationException(
                "O cadastro do CNPJ do emitente não informou o município IBGE.");

        return ibge;
    }

    private sealed class CnpjResposta
    {
        [JsonPropertyName("codigo_municipio_ibge")]
        public int? CodigoMunicipioIbge { get; set; }
    }
}
