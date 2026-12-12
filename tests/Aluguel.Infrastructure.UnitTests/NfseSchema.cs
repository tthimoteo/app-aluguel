using System.Xml;
using System.Xml.Schema;

namespace Aluguel.Infrastructure.UnitTests;

/// <summary>Valida XML contra os XSD oficiais do layout 1.02 (pacote de 08/12/2026).</summary>
internal static class NfseSchema
{
    public static IReadOnlyList<string> Validar(string xml, string schemaFile)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "Fixtures", "xsd-1.02");
        var schemas = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };
        schemas.Add("http://www.sped.fazenda.gov.br/nfse", Path.Combine(dir, schemaFile));

        var erros = new List<string>();
        var settings = new XmlReaderSettings
        {
            ValidationType = ValidationType.Schema,
            Schemas = schemas,
        };
        settings.ValidationEventHandler += (_, e) => erros.Add(e.Message);

        using var reader = XmlReader.Create(new StringReader(xml), settings);
        while (reader.Read())
        {
        }

        return erros;
    }
}
