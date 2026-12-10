using Aluguel.Application.Cobrancas;
using Aluguel.Domain.Contratos;
using Aluguel.Domain.Fiscal;
using Aluguel.Domain.Imoveis;

namespace Aluguel.Application.Abstractions;

public sealed record GerarCobrancaParametros(
    Imovel Imovel,
    Contrato Contrato,
    string Competencia,
    decimal ValorAluguel,
    bool IncluirCondominio,
    decimal? ValorCondominio,
    bool IncluirIptu,
    decimal? ValorIptu,
    bool IncluirTaxaAdministrativa,
    decimal? ValorTaxaAdministrativa,
    int DiaVencimento,
    bool EmitirNfse,
    Guid? UsuarioEmissorId,
    OpcaoTributariaCbsResidencial? OpcaoTributariaCbs = null);

/// <summary>Gera cobrança (NFS-e opcional + boleto) a partir do imóvel/contrato.</summary>
public interface ICobrancaGeracaoService
{
    Task<CobrancaDetalheDto> GerarAsync(GerarCobrancaParametros parametros, CancellationToken ct = default);
}
