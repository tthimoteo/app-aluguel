using System.Text;
using Aluguel.Infrastructure.Integrations.NfseNacional;
using FluentAssertions;
using Xunit;

namespace Aluguel.Infrastructure.UnitTests;

public class NfseTotaisAutorizadosReaderTests
{
    [Fact]
    public void Le_liquido_cbs_e_ibs_do_xml_autorizado()
    {
        var xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <NFSe xmlns="http://www.sped.fazenda.gov.br/nfse">
              <infNFSe>
                <valores><vLiq>2123.65</vLiq></valores>
                <IBSCBS>
                  <totCIBS>
                    <vTotNF>2123.65</vTotNF>
                    <gIBS><vIBSTot>0.60</vIBSTot></gIBS>
                    <gCBS><vCBS>67.20</vCBS></gCBS>
                  </totCIBS>
                </IBSCBS>
                <DPS>
                  <infDPS>
                    <valores><vServPrest><vServ>2123.65</vServ></vServPrest></valores>
                  </infDPS>
                </DPS>
              </infNFSe>
            </NFSe>
            """;

        var totais = new NfseTotaisAutorizadosReader().Ler(Encoding.UTF8.GetBytes(xml));

        totais.ValorLiquido.Should().Be(2123.65m);
        totais.ValorCbs.Should().Be(67.20m);
        totais.ValorIbs.Should().Be(0.60m);
        totais.ValorTotal.Should().Be(2191.45m);
    }
}
