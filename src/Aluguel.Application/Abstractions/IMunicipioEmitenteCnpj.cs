namespace Aluguel.Application.Abstractions;

/// <summary>
/// Município do emitente PJ conforme o cadastro do CNPJ.
/// A SEFIN compara <c>cLocEmi</c> com esse município (E0041), não com o município do imóvel.
/// </summary>
public interface IMunicipioEmitenteCnpj
{
    Task<string> ObterCodigoIbgeAsync(string cnpj, CancellationToken ct = default);
}
