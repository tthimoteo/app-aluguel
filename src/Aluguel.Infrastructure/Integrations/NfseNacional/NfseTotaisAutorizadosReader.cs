using System.Globalization;
using System.Xml.Linq;
using Aluguel.Application.Abstractions;

namespace Aluguel.Infrastructure.Integrations.NfseNacional;

/// <summary>
/// Lê do XML autorizado o líquido e os tributos IBS/CBS.
/// A soma no total depende da competência (<see cref="Aluguel.Domain.Fiscal.ComposicaoTotalIbsCbs"/>).
/// </summary>
public sealed class NfseTotaisAutorizadosReader : INfseTotaisAutorizadosReader
{
    private static readonly XNamespace Ns = "http://www.sped.fazenda.gov.br/nfse";

    public NfseTotaisAutorizados Ler(byte[] xmlNfseAutorizado)
    {
        using var stream = new MemoryStream(xmlNfseAutorizado);
        var doc = XDocument.Load(stream);
        var inf = doc.Descendants(Ns + "infNFSe").FirstOrDefault()
                  ?? throw new InvalidOperationException("XML da NFS-e sem infNFSe.");

        var vServ = Texto(inf.Element(Ns + "DPS")?.Element(Ns + "infDPS")
            ?.Element(Ns + "valores")?.Element(Ns + "vServPrest"), "vServ");
        var vLiq = Texto(inf.Element(Ns + "valores"), "vLiq") ?? vServ;
        var ibs = inf.Element(Ns + "IBSCBS");
        var vIbs = Texto(ibs?.Element(Ns + "totCIBS")?.Element(Ns + "gIBS"), "vIBSTot");
        var vCbs = Texto(ibs?.Element(Ns + "totCIBS")?.Element(Ns + "gCBS"), "vCBS");

        return new NfseTotaisAutorizados(
            Decimal(vLiq, "valor líquido"),
            Decimal(vCbs, "CBS"),
            Decimal(vIbs, "IBS"));
    }

    private static string? Texto(XElement? pai, string nome) =>
        pai?.Element(Ns + nome)?.Value?.Trim();

    private static decimal Decimal(string? texto, string campo)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return 0m;
        if (!decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out var valor))
            throw new InvalidOperationException($"XML da NFS-e com {campo} inválido.");
        return valor;
    }
}
