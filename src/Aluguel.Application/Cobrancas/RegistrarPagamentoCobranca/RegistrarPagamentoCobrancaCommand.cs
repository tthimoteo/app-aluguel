using System.Globalization;
using System.Text;
using Aluguel.Application.Abstractions;
using Aluguel.Application.Cobrancas.BaixarArquivoCobranca;
using Aluguel.Application.Common.Acesso;
using Aluguel.Domain.Fiscal;
using MediatR;

namespace Aluguel.Application.Cobrancas.RegistrarPagamentoCobranca;

public sealed record RegistrarPagamentoCobrancaCommand(
    Guid Id,
    DateOnly? DataPagamento = null,
    decimal? ValorPago = null) : IRequest<CobrancaDetalheDto>;

public sealed class RegistrarPagamentoCobrancaCommandHandler(
    ICobrancaRepository cobrancas,
    IContratoRepository contratos,
    IClienteRepository clientes,
    IPlanoRepository planos,
    IFileStorage storage,
    ICurrentUser currentUser)
    : IRequestHandler<RegistrarPagamentoCobrancaCommand, CobrancaDetalheDto>
{
    public const string BucketRecibos = "recibos";

    public async Task<CobrancaDetalheDto> Handle(
        RegistrarPagamentoCobrancaCommand request, CancellationToken cancellationToken)
    {
        var nfse = await cobrancas.ObterNfseAsync(request.Id, cancellationToken)
            ?? throw new InvalidOperationException("Cobrança não encontrada.");

        if (!EscopoCliente.PodeAcessar(currentUser, nfse.ClienteId))
            throw new InvalidOperationException("Sem permissão para marcar pagamento desta cobrança.");

        await AcessoCobranca.GarantirPlanoPermiteAsync(
            currentUser, clientes, planos, nfse.ClienteId, cancellationToken);

        if (await cobrancas.ObterPagamentoPorNfseAsync(nfse.Id, cancellationToken) is not null)
            throw new InvalidOperationException("Esta cobrança já está marcada como paga.");

        var valor = request.ValorPago ?? nfse.ValorFaturado;
        if (valor <= 0)
            throw new ArgumentException("Valor pago deve ser maior que zero.");

        var data = request.DataPagamento ?? DateOnly.FromDateTime(DateTime.UtcNow);

        cobrancas.AdicionarPagamento(new Domain.Financeiro.Pagamento(
            nfse.TenantId,
            nfse.ClienteId,
            nfse.ImovelId,
            nfse.Competencia,
            valor,
            data,
            contratoId: nfse.ContratoId,
            nfseId: nfse.Id));

        var boleto = await cobrancas.ObterBoletoPorNfseAsync(nfse.Id, cancellationToken);
        boleto?.MarcarPago();

        // Sem NFS-e emitida: gera recibo de pagamento para o inquilino.
        var precisaRecibo = nfse.Status != StatusNfse.Emitida;
        if (!precisaRecibo && nfse.ContratoId is { } contratoId)
        {
            var contrato = await contratos.ObterPorIdAsync(contratoId, cancellationToken);
            if (contrato is { EmiteNfse: false })
                precisaRecibo = true;
        }

        if (precisaRecibo)
        {
            var jaTem = await cobrancas.ObterDocumentoAsync(
                nfse.Id, TipoDocumentoFiscal.ReciboPagamento, cancellationToken);
            if (jaTem is null)
            {
                var inquilinoNome = nfse.InquilinoId?.ToString("D") ?? "inquilino";
                var texto =
                    $"""
                    RECIBO DE PAGAMENTO
                    Competência: {nfse.Competencia}
                    Valor pago: {valor.ToString("F2", CultureInfo.GetCultureInfo("pt-BR"))}
                    Data: {data:dd/MM/yyyy}
                    Locatário: {inquilinoNome}
                    """;
                var pdfBytes = Encoding.UTF8.GetBytes($"%PDF-1.4\n% {texto.Replace('\n', ' ')}\n");
                var rel = $"{nfse.TenantId:D}/{nfse.Id:D}-recibo.pdf";
                string path;
                await using (var s = new MemoryStream(pdfBytes))
                    path = await storage.UploadAsync(BucketRecibos, rel, s, "application/pdf", cancellationToken);

                cobrancas.AdicionarDocumento(new DocumentoFiscal(
                    nfse.TenantId, nfse.Id, TipoDocumentoFiscal.ReciboPagamento, path, tamanhoBytes: pdfBytes.Length));
            }
        }

        await cobrancas.SalvarAlteracoesAsync(cancellationToken);
        return (await cobrancas.ObterDetalheAsync(nfse.Id, cancellationToken))!;
    }
}
