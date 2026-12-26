using Aluguel.Application.Abstractions;
using Aluguel.Application.Auditoria;
using Aluguel.Application.Common.Acesso;
using Aluguel.Domain.Auditoria;
using Aluguel.Domain.Fiscal;
using MediatR;

namespace Aluguel.Application.Cobrancas.RegistrarPagamentoCobranca;

public sealed record RegistrarPagamentoCobrancaCommand(
    Guid Id,
    DateOnly? DataPagamento = null,
    decimal? ValorPago = null) : IRequest<CobrancaDetalheDto>;

public sealed class RegistrarPagamentoCobrancaCommandHandler(
    ICobrancaRepository cobrancas,
    IClienteRepository clientes,
    IImovelRepository imoveis,
    IInquilinoRepository inquilinos,
    IPlanoRepository planos,
    IFileStorage storage,
    IReciboPagamentoPdfGenerator reciboPdf,
    ICurrentUser currentUser,
    IAuthService auth,
    IAuditoriaService auditoria)
    : IRequestHandler<RegistrarPagamentoCobrancaCommand, CobrancaDetalheDto>
{
    public const string BucketRecibos = "recibos";

    public async Task<CobrancaDetalheDto> Handle(
        RegistrarPagamentoCobrancaCommand request, CancellationToken cancellationToken)
    {
        var nfse = await cobrancas.ObterNfseAsync(request.Id, cancellationToken)
            ?? throw new InvalidOperationException("Cobrança não encontrada.");

        if (nfse.Status == StatusNfse.Cancelada)
            throw new InvalidOperationException("Esta cobrança foi removida e não pode receber pagamento.");

        if (!await EscopoVinculo.PodeAcessarAsync(currentUser, nfse.ClienteId, auth, cancellationToken))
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

        await GerarReciboSeNecessarioAsync(nfse, valor, data, cancellationToken);

        await cobrancas.SalvarAlteracoesAsync(cancellationToken);

        await auditoria.RegistrarAsync(
            AcaoAuditoria.Cadastro, TabelaAuditoria.Pagamento, nfse.Id, nfse.ClienteId,
            null,
            AuditoriaSnapshots.DePagamento(nfse.Id, nfse.ClienteId, nfse.ImovelId, nfse.Competencia, valor, data),
            resumo: $"Pagamento da cobrança {nfse.Competencia}",
            cancellationToken: cancellationToken);

        return (await cobrancas.ObterDetalheAsync(nfse.Id, cancellationToken))!;
    }

    private async Task GerarReciboSeNecessarioAsync(
        NotaFiscalServico nfse, decimal valor, DateOnly data, CancellationToken ct)
    {
        var jaTem = await cobrancas.ObterDocumentoAsync(
            nfse.Id, TipoDocumentoFiscal.ReciboPagamento, ct);
        if (jaTem is not null)
            return;

        var cliente = await clientes.ObterPorIdAsync(nfse.ClienteId, ct);
        var imovel = await imoveis.ObterPorIdAsync(nfse.ImovelId, ct);
        string? inquilinoNome = null;
        if (nfse.InquilinoId is { } inqId)
            inquilinoNome = (await inquilinos.ObterPorIdAsync(inqId, ct))?.Nome;

        var pdfBytes = reciboPdf.Gerar(new ReciboPagamentoModelo(
            Competencia: nfse.Competencia,
            ValorPago: valor,
            DataPagamento: data,
            LocadorNome: cliente?.NomeExibicao ?? "Locador",
            ImovelNome: imovel?.Nome ?? "Imóvel",
            InquilinoNome: inquilinoNome,
            NumeroNfse: nfse.Numero,
            TemNfseEmitida: nfse.Status == StatusNfse.Emitida && nfse.Numero is not null));

        var rel = $"{nfse.TenantId:D}/{nfse.Id:D}-recibo.pdf";
        string path;
        await using (var s = new MemoryStream(pdfBytes))
            path = await storage.UploadAsync(BucketRecibos, rel, s, "application/pdf", ct);

        cobrancas.AdicionarDocumento(new DocumentoFiscal(
            nfse.TenantId, nfse.Id, TipoDocumentoFiscal.ReciboPagamento, path, tamanhoBytes: pdfBytes.Length));
    }
}
