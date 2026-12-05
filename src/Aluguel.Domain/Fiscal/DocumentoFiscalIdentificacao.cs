namespace Aluguel.Domain.Fiscal;

/// <summary>
/// Resolve se um documento é CPF ou CNPJ pelos dígitos, para emissão NFS-e.
/// </summary>
public static class DocumentoFiscalIdentificacao
{
    public static string SomenteDigitos(string? documento) =>
        string.IsNullOrWhiteSpace(documento)
            ? ""
            : new string(documento.Where(char.IsDigit).ToArray());

    /// <summary>
    /// Determina se o documento deve ser enviado como CNPJ (PJ) ou CPF (PF).
    /// Prioriza o comprimento (14 = CNPJ, 11 = CPF); valida coerência com o tipo cadastrado.
    /// </summary>
    public static (bool PessoaJuridica, string DocumentoDigitos) Resolver(
        bool cadastradoComoPj,
        string? documento,
        string papel = "tomador")
    {
        var digitos = SomenteDigitos(documento);
        if (digitos.Length == 14)
        {
            if (!cadastradoComoPj)
            {
                throw new InvalidOperationException(
                    $"O {papel} está cadastrado como pessoa física, mas o documento tem 14 dígitos (CNPJ). " +
                    "Corrija o tipo de pessoa ou o documento no cadastro antes de emitir a NFS-e.");
            }

            return (true, digitos);
        }

        if (digitos.Length == 11)
        {
            if (cadastradoComoPj)
            {
                throw new InvalidOperationException(
                    $"O {papel} está cadastrado como pessoa jurídica, mas o documento tem 11 dígitos (CPF). " +
                    "Corrija o tipo de pessoa ou informe um CNPJ válido antes de emitir a NFS-e. " +
                    "A API Nacional rejeita CPF inexistente no cadastro da RFB.");
            }

            return (false, digitos);
        }

        throw new InvalidOperationException(
            cadastradoComoPj
                ? $"Informe um CNPJ válido (14 dígitos) para o {papel} pessoa jurídica."
                : $"Informe um CPF válido (11 dígitos) para o {papel} pessoa física.");
    }
}
