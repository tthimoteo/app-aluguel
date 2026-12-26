using Aluguel.Application.Abstractions;
using Aluguel.Application.Cobrancas.BaixarArquivoCobranca;
using Aluguel.Domain.Fiscal;

namespace Aluguel.Application.Cobrancas;

/// <summary>
/// Copia para a cobrança o líquido, a CBS e o IBS do XML autorizado,
/// para o valor faturado ficar igual ao total da NFS-e (IBS/CBS só somam
/// a partir da competência 03/2027).
/// </summary>
public sealed class SincronizarTotalCobrancaNfse(
    ICobrancaRepository cobrancas,
    IFileStorage storage,
    INfseTotaisAutorizadosReader totais)
{
    public bool Aplicar(NotaFiscalServico nfse, byte[] xml)
    {
        var lidos = totais.Ler(xml);
        var total = nfse.CalcularValorFaturado(lidos.ValorLiquido, lidos.ValorCbs, lidos.ValorIbs);
        if (nfse.ValorFaturado == total && nfse.ValorCbs == lidos.ValorCbs && nfse.ValorIbs == lidos.ValorIbs)
            return false;

        nfse.AplicarTotaisDaNfse(lidos.ValorLiquido, lidos.ValorCbs, lidos.ValorIbs);
        return true;
    }

    public async Task<int> SincronizarEmitidasAsync(CancellationToken ct = default)
    {
        var notas = await cobrancas.ListarEmitidasAsync(ct);
        var alteradas = 0;
        foreach (var nfse in notas)
        {
            var doc = await cobrancas.ObterDocumentoAsync(nfse.Id, TipoDocumentoFiscal.XML, ct);
            if (doc is null) continue;
            try
            {
                await using var stream = await storage.DownloadAsync(
                    BaixarArquivoCobrancaQueryHandler.BucketNfseXml, doc.StoragePath, ct);
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms, ct);
                if (Aplicar(nfse, ms.ToArray()))
                    alteradas++;
            }
            catch (Exception)
            {
                // XML ausente ou ilegível: a cobrança permanece com o valor já gravado.
            }
        }
        if (alteradas > 0)
            await cobrancas.SalvarAlteracoesAsync(ct);
        return alteradas;
    }
}
