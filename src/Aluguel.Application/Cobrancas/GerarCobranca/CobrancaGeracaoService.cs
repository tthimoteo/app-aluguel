using System.Globalization;
using System.Text;
using Aluguel.Application.Abstractions;
using Aluguel.Application.Cobrancas.BaixarArquivoCobranca;
using Aluguel.Domain.Cobrancas;
using Aluguel.Domain.Financeiro;
using Aluguel.Domain.Fiscal;

namespace Aluguel.Application.Cobrancas.GerarCobranca;

public sealed class CobrancaGeracaoService(
    ICobrancaRepository cobrancas,
    IFileStorage storage) : ICobrancaGeracaoService
{
    public async Task<CobrancaDetalheDto> GerarAsync(GerarCobrancaParametros p, CancellationToken ct = default)
    {
        var competencia = (p.Competencia ?? "").Trim();
        if (!CompetenciaCobranca.Valida(competencia))
            throw new ArgumentException(
                "Competência inválida. Use MM/AAAA (mensal) ou Sww/AAAA (semanal, semana ISO).");

        var semanal = CompetenciaCobranca.EhSemanal(competencia);
        if (!semanal && p.DiaVencimento is < 1 or > 31)
            throw new ArgumentException("Dia de cobrança deve estar entre 1 e 31.");

        if (p.ValorAluguel < 0)
            throw new ArgumentException("Valor do aluguel não pode ser negativo.");

        var condo = p.IncluirCondominio ? (p.ValorCondominio ?? 0m) : 0m;
        var iptu = p.IncluirIptu ? (p.ValorIptu ?? 0m) : 0m;
        var taxa = p.IncluirTaxaAdministrativa ? (p.ValorTaxaAdministrativa ?? 0m) : 0m;
        if (condo < 0)
            throw new ArgumentException("Valor do condomínio não pode ser negativo.");
        if (iptu < 0)
            throw new ArgumentException("Valor do IPTU não pode ser negativo.");
        if (taxa < 0)
            throw new ArgumentException("Taxa administrativa não pode ser negativa.");

        var valorTotal = p.ValorAluguel + condo + iptu + taxa;
        if (valorTotal <= 0)
            throw new InvalidOperationException("O valor total da cobrança deve ser maior que zero.");

        if (await cobrancas.ExisteCobrancaNaoCanceladaAsync(p.Imovel.Id, competencia, ct))
            throw new InvalidOperationException(
                $"Já existe cobrança para o imóvel nesta competência ({competencia}).");

        var vencimento = CompetenciaCobranca.CalcularVencimento(
            competencia, p.DiaVencimento, p.Contrato.TipoSemanaCobranca);
        var agora = DateTimeOffset.UtcNow;
        var emissorId = p.UsuarioEmissorId ?? Guid.Empty;

        var nfse = new NotaFiscalServico(
            p.Imovel.TenantId,
            p.Imovel.ClienteId,
            p.Imovel.Id,
            competencia,
            valorTotal,
            contratoId: p.Contrato.Id,
            inquilinoId: p.Contrato.InquilinoId);

        cobrancas.AdicionarNfse(nfse);

        var numero = Math.Abs(BitConverter.ToInt64(nfse.Id.ToByteArray(), 0) % 900_000) + 100_000;

        if (p.EmitirNfse)
        {
            nfse.MarcarEmitida(numero, "1",
                $"NFe{numero}{competencia.Replace("/", "", StringComparison.Ordinal)}",
                emissorId, agora);

            var xmlBytes = Encoding.UTF8.GetBytes(
                $"""<?xml version="1.0" encoding="UTF-8"?><NFSe><Numero>{numero}</Numero><Competencia>{competencia}</Competencia><Valor>{F(valorTotal)}</Valor><Aluguel>{F(p.ValorAluguel)}</Aluguel><Condominio>{F(condo)}</Condominio><Iptu>{F(iptu)}</Iptu><TaxaAdministrativa>{F(taxa)}</TaxaAdministrativa></NFSe>""");
            var pdfBytes = Encoding.UTF8.GetBytes($"%PDF-1.4\n% NFS-e {numero} competencia {competencia}\n");

            var xmlRel = $"{p.Imovel.TenantId:D}/{nfse.Id:D}.xml";
            var pdfRel = $"{p.Imovel.TenantId:D}/{nfse.Id:D}.pdf";

            string xmlPath, pdfPath;
            await using (var s = new MemoryStream(xmlBytes))
                xmlPath = await storage.UploadAsync(BaixarArquivoCobrancaQueryHandler.BucketNfseXml, xmlRel, s, "application/xml", ct);
            await using (var s = new MemoryStream(pdfBytes))
                pdfPath = await storage.UploadAsync(BaixarArquivoCobrancaQueryHandler.BucketNfsePdf, pdfRel, s, "application/pdf", ct);

            cobrancas.AdicionarDocumento(new DocumentoFiscal(p.Imovel.TenantId, nfse.Id, TipoDocumentoFiscal.XML, xmlPath, tamanhoBytes: xmlBytes.Length));
            cobrancas.AdicionarDocumento(new DocumentoFiscal(p.Imovel.TenantId, nfse.Id, TipoDocumentoFiscal.PDF, pdfPath, tamanhoBytes: pdfBytes.Length));
        }

        var boletoBytes = Encoding.UTF8.GetBytes(
            $"%PDF-1.4\n% Boleto competencia {competencia} valor {F(valorTotal)} venc {vencimento:dd/MM/yyyy}\n");
        var boletoRel = $"{p.Imovel.TenantId:D}/{nfse.Id:D}-boleto.pdf";
        string boletoPath;
        await using (var s = new MemoryStream(boletoBytes))
            boletoPath = await storage.UploadAsync(BaixarArquivoCobrancaQueryHandler.BucketBoletos, boletoRel, s, "application/pdf", ct);

        var boleto = new Boleto(
            p.Imovel.TenantId,
            p.Imovel.ClienteId,
            p.Imovel.Id,
            competencia,
            valorTotal,
            vencimento,
            nfse.Id,
            nossoNumero: $"BOL{numero}",
            linhaDigitavel: $"23790.00000 00000.000000 00000.000000 {numero % 10} {numero}");
        boleto.DefinirPdf(boletoPath);
        cobrancas.AdicionarBoleto(boleto);

        await cobrancas.SalvarAlteracoesAsync(ct);
        return (await cobrancas.ObterDetalheAsync(nfse.Id, ct))!;
    }

    private static string F(decimal v) => v.ToString("F2", CultureInfo.InvariantCulture);
}
