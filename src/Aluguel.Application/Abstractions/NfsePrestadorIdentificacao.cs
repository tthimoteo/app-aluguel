namespace Aluguel.Application.Abstractions;

/// <summary>
/// Identificação do prestador no payload lógico da emissão NFS-e.
/// PF: <c>{ "cpf": "...", "inscricaoMunicipal": null }</c>.
/// PJ: <c>{ "cnpj": "...", "inscricaoMunicipal": "..." }</c>.
/// </summary>
public sealed record NfsePrestadorIdentificacao(
    string? Cpf,
    string? Cnpj,
    string? InscricaoMunicipal)
{
    public static NfsePrestadorIdentificacao DeParte(NfsePartePrestador prestador)
    {
        ArgumentNullException.ThrowIfNull(prestador);
        var doc = new string((prestador.Documento ?? "").Where(char.IsDigit).ToArray());
        if (prestador.PessoaJuridica)
        {
            return new NfsePrestadorIdentificacao(
                Cpf: null,
                Cnpj: doc,
                InscricaoMunicipal: string.IsNullOrWhiteSpace(prestador.InscricaoMunicipal)
                    ? null
                    : prestador.InscricaoMunicipal.Trim());
        }

        return new NfsePrestadorIdentificacao(
            Cpf: doc,
            Cnpj: null,
            InscricaoMunicipal: null);
    }
}
