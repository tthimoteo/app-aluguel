using Aluguel.Application.Abstractions;
using Aluguel.Application.Cobrancas;
using Aluguel.Domain.Cobrancas;
using Aluguel.Domain.Financeiro;
using Aluguel.Domain.Fiscal;
using Microsoft.EntityFrameworkCore;

namespace Aluguel.Infrastructure.Persistence.Repositories;

public class CobrancaRepository(AppDbContext db) : ICobrancaRepository
{
    public async Task<(IReadOnlyList<CobrancaListItemDto> Itens, int Total)> ListarAsync(
        Guid? clienteId, Guid? imovelId, string? competencia,
        int skip, int take, CancellationToken ct = default,
        bool? pago = null, DateOnly? dataInicio = null, DateOnly? dataFim = null,
        IReadOnlyCollection<Guid>? clientesFiltro = null)
    {
        // Cobrança removida com NFS-e emitida fica como Cancelada (registro fiscal) e não aparece na tela.
        var query = db.NotasFiscais.AsNoTracking().Where(n => n.Status != StatusNfse.Cancelada);

        if (clienteId is { } cid)
            query = query.Where(n => n.ClienteId == cid);
        else if (clientesFiltro is { Count: > 0 })
            query = query.Where(n => clientesFiltro.Contains(n.ClienteId));
        if (imovelId is { } iid)
            query = query.Where(n => n.ImovelId == iid);
        if (!string.IsNullOrWhiteSpace(competencia))
            query = query.Where(n => n.Competencia == competencia.Trim());
        if (pago is { } somentePago)
        {
            query = somentePago
                ? query.Where(n => db.Pagamentos.Any(p => p.NfseId == n.Id))
                : query.Where(n => !db.Pagamentos.Any(p => p.NfseId == n.Id));
        }

        var candidatas = await query
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new
            {
                n.Id,
                n.ClienteId,
                n.ImovelId,
                n.InquilinoId,
                n.Competencia,
                n.ValorFaturado,
                Status = n.Status.ToString(),
                TemXml = n.Documentos.Any(d => d.Tipo == TipoDocumentoFiscal.XML),
                TemPdf = n.Documentos.Any(d => d.Tipo == TipoDocumentoFiscal.PDF),
                TemRecibo = n.Documentos.Any(d => d.Tipo == TipoDocumentoFiscal.ReciboPagamento),
            })
            .ToListAsync(ct);

        if (dataInicio is not null || dataFim is not null)
        {
            candidatas = candidatas.Where(n =>
            {
                if (!CompetenciaCobranca.Valida(n.Competencia)) return false;
                var inicio = CompetenciaCobranca.Inicio(n.Competencia);
                if (dataInicio is { } de && inicio < de) return false;
                if (dataFim is { } ate && inicio > ate) return false;
                return true;
            }).ToList();
        }

        var total = candidatas.Count;
        var pagina = candidatas.Skip(skip).Take(take).ToList();

        var ids = pagina.Select(p => p.Id).ToList();
        var clienteIds = pagina.Select(p => p.ClienteId).Distinct().ToList();
        var imovelIds = pagina.Select(p => p.ImovelId).Distinct().ToList();

        var clientes = await db.Clientes.AsNoTracking()
            .Where(c => clienteIds.Contains(c.Id))
            .Select(c => new { c.Id, Nome = c.Nome ?? c.RazaoSocial ?? "" })
            .ToDictionaryAsync(c => c.Id, c => c.Nome, ct);

        var imoveis = await db.Imoveis.AsNoTracking()
            .Where(i => imovelIds.Contains(i.Id))
            .Select(i => new { i.Id, i.Nome })
            .ToDictionaryAsync(i => i.Id, i => i.Nome, ct);

        var inquilinoIds = pagina.Where(p => p.InquilinoId is not null).Select(p => p.InquilinoId!.Value).Distinct().ToList();
        var inquilinos = await db.Inquilinos.AsNoTracking()
            .Where(i => inquilinoIds.Contains(i.Id))
            .Select(i => new { i.Id, i.Nome })
            .ToDictionaryAsync(i => i.Id, i => i.Nome, ct);

        var pagamentos = await db.Pagamentos.AsNoTracking()
            .Where(p => p.NfseId != null && ids.Contains(p.NfseId.Value))
            .Select(p => new { NfseId = p.NfseId!.Value, p.DataPagamento })
            .ToDictionaryAsync(p => p.NfseId, p => (DateOnly?)p.DataPagamento, ct);

        var boletos = await db.Boletos.AsNoTracking()
            .Where(b => b.NfseId != null && ids.Contains(b.NfseId.Value))
            .Select(b => new { NfseId = b.NfseId!.Value, TemPdf = b.StoragePathPdf != null && b.StoragePathPdf != "" })
            .ToDictionaryAsync(b => b.NfseId, b => b.TemPdf, ct);

        var itens = pagina.Select(p =>
        {
            DateOnly? dataPagamento = pagamentos.TryGetValue(p.Id, out var dp) ? dp : null;
            return new CobrancaListItemDto(
                p.Id,
                p.ClienteId,
                clientes.GetValueOrDefault(p.ClienteId, "—"),
                p.ImovelId,
                imoveis.GetValueOrDefault(p.ImovelId, "—"),
                p.InquilinoId is { } inqId ? inquilinos.GetValueOrDefault(inqId) : null,
                p.Competencia,
                p.ValorFaturado,
                p.Status,
                dataPagamento is not null,
                dataPagamento,
                p.TemXml,
                p.TemPdf,
                boletos.GetValueOrDefault(p.Id),
                p.TemRecibo);
        }).ToList();

        return (itens, total);
    }

    public async Task<CobrancaResumoDto> ContarResumoVencimentosAsync(
        Guid? clienteId, DateOnly hoje, CancellationToken ct = default)
    {
        var query =
            from n in db.NotasFiscais.AsNoTracking()
            where n.Status != StatusNfse.Cancelada
            join b in db.Boletos.AsNoTracking() on n.Id equals b.NfseId
            where !db.Pagamentos.Any(p => p.NfseId == n.Id)
            select new { n.ClienteId, b.DataVencimento };

        if (clienteId is { } cid)
            query = query.Where(x => x.ClienteId == cid);

        var vencimentos = await query.Select(x => x.DataVencimento).ToListAsync(ct);
        var emAberto = vencimentos.Count;
        var atrasadas = vencimentos.Count(d => d < hoje);
        return new CobrancaResumoDto(emAberto, atrasadas);
    }

    public async Task<CobrancaDetalheDto?> ObterDetalheAsync(Guid id, CancellationToken ct = default)
    {
        var n = await db.NotasFiscais.AsNoTracking()
            .Include(x => x.Documentos)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (n is null) return null;

        var clienteNome = await db.Clientes.AsNoTracking()
            .Where(c => c.Id == n.ClienteId)
            .Select(c => c.Nome ?? c.RazaoSocial ?? "")
            .FirstOrDefaultAsync(ct) ?? "—";

        var imovelNome = await db.Imoveis.AsNoTracking()
            .Where(i => i.Id == n.ImovelId)
            .Select(i => i.Nome)
            .FirstOrDefaultAsync(ct) ?? "—";

        string? inquilinoNome = null;
        if (n.InquilinoId is { } inqId)
        {
            inquilinoNome = await db.Inquilinos.AsNoTracking()
                .Where(i => i.Id == inqId)
                .Select(i => i.Nome)
                .FirstOrDefaultAsync(ct);
        }

        var pagamento = await db.Pagamentos.AsNoTracking()
            .FirstOrDefaultAsync(p => p.NfseId == n.Id, ct);

        var boleto = await db.Boletos.AsNoTracking()
            .FirstOrDefaultAsync(b => b.NfseId == n.Id, ct);

        return new CobrancaDetalheDto(
            n.Id,
            n.ClienteId,
            clienteNome,
            n.ImovelId,
            imovelNome,
            n.InquilinoId,
            inquilinoNome,
            n.Competencia,
            n.Numero,
            n.Serie,
            n.ChaveAcesso,
            n.Status.ToString(),
            n.ValorServico,
            n.Desconto,
            n.Multa,
            n.Juros,
            n.ValorFaturado,
            n.DataEmissao,
            pagamento is not null,
            pagamento?.DataPagamento,
            pagamento?.ValorPago,
            n.Documentos.Any(d => d.Tipo == TipoDocumentoFiscal.XML),
            n.Documentos.Any(d => d.Tipo == TipoDocumentoFiscal.PDF),
            boleto?.PossuiPdf == true,
            n.Documentos.Any(d => d.Tipo == TipoDocumentoFiscal.ReciboPagamento),
            boleto?.Id,
            boleto?.NossoNumero,
            boleto?.LinhaDigitavel,
            boleto?.DataVencimento,
            boleto?.Valor,
            boleto?.Status.ToString());
    }

    public Task<NotaFiscalServico?> ObterNfseAsync(Guid id, CancellationToken ct = default) =>
        db.NotasFiscais.Include(n => n.Documentos).FirstOrDefaultAsync(n => n.Id == id, ct);

    public async Task<IReadOnlyList<NotaFiscalServico>> ListarEmitidasAsync(CancellationToken ct = default) =>
        await db.NotasFiscais
            .Where(n => n.Status == StatusNfse.Emitida)
            .ToListAsync(ct);

    public Task<Boleto?> ObterBoletoPorNfseAsync(Guid nfseId, CancellationToken ct = default) =>
        db.Boletos.FirstOrDefaultAsync(b => b.NfseId == nfseId, ct);

    public Task<DocumentoFiscal?> ObterDocumentoAsync(Guid nfseId, TipoDocumentoFiscal tipo, CancellationToken ct = default) =>
        db.DocumentosFiscais.FirstOrDefaultAsync(d => d.NfseId == nfseId && d.Tipo == tipo, ct);

    public Task<Pagamento?> ObterPagamentoPorNfseAsync(Guid nfseId, CancellationToken ct = default) =>
        db.Pagamentos.FirstOrDefaultAsync(p => p.NfseId == nfseId, ct);

    public Task<bool> ExisteCobrancaNaoCanceladaAsync(Guid imovelId, string competencia, CancellationToken ct = default) =>
        db.NotasFiscais.AnyAsync(
            n => n.ImovelId == imovelId
                 && n.Competencia == competencia
                 && n.Status != StatusNfse.Cancelada,
            ct);

    public Task<bool> ExisteNfseEmitidaDoContratoAsync(Guid imovelId, Guid contratoId, CancellationToken ct = default) =>
        db.NotasFiscais.AnyAsync(
            n => n.ImovelId == imovelId
                 && n.ContratoId == contratoId
                 && n.Status == StatusNfse.Emitida,
            ct);

    public void AdicionarNfse(NotaFiscalServico nfse) => db.NotasFiscais.Add(nfse);
    public void AdicionarDocumento(DocumentoFiscal documento) => db.DocumentosFiscais.Add(documento);
    public void AdicionarBoleto(Boleto boleto) => db.Boletos.Add(boleto);
    public void AdicionarPagamento(Pagamento pagamento) => db.Pagamentos.Add(pagamento);

    public async Task RemoverCobrancaAsync(Guid nfseId, CancellationToken ct = default)
    {
        var docs = await db.DocumentosFiscais.Where(d => d.NfseId == nfseId).ToListAsync(ct);
        db.DocumentosFiscais.RemoveRange(docs);

        var boletos = await db.Boletos.Where(b => b.NfseId == nfseId).ToListAsync(ct);
        db.Boletos.RemoveRange(boletos);

        var nfse = await db.NotasFiscais.FirstOrDefaultAsync(n => n.Id == nfseId, ct);
        if (nfse is not null)
            db.NotasFiscais.Remove(nfse);
    }

    public async Task RemoverBoletosDaNfseAsync(Guid nfseId, CancellationToken ct = default)
    {
        var boletos = await db.Boletos.Where(b => b.NfseId == nfseId).ToListAsync(ct);
        db.Boletos.RemoveRange(boletos);
    }

    public Task<int> SalvarAlteracoesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    public Task<int> ContarNfseAsync(CancellationToken ct = default) => db.NotasFiscais.IgnoreQueryFilters().CountAsync(ct);
}
