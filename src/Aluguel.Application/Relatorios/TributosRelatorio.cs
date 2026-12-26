using Aluguel.Domain.Fiscal;

namespace Aluguel.Application.Relatorios;

/// <summary>IBS/CBS de uma competência: destacados nas NFS-e emitidas e recebidos nas cobranças pagas.</summary>
public sealed record TributosCompetenciaDto(
    string Competencia,
    string Rotulo,
    decimal BaseCalculo,
    decimal CbsGerado,
    decimal IbsGerado,
    decimal CbsRecebido,
    decimal IbsRecebido);

/// <summary>Segregação de IBS/CBS no período (NFS-e emitidas, não canceladas).</summary>
public sealed record TributosIbsCbsDto(
    decimal BaseCalculo,
    decimal CbsGerado,
    decimal IbsGerado,
    decimal TotalGerado,
    decimal CbsRecebido,
    decimal IbsRecebido,
    decimal TotalRecebido,
    decimal TotalAReceber,
    IReadOnlyList<TributosCompetenciaDto> PorCompetencia);

public static class TributosRelatorio
{
    /// <summary>
    /// Apura IBS/CBS gerados (destacados nas NFS-e emitidas) e recebidos. O tributo da cobrança conta como
    /// recebido na proporção do valor pago sobre o valor faturado (pagamento parcial recebe parte do tributo).
    /// </summary>
    public static TributosIbsCbsDto Apurar(
        IEnumerable<NotaFiscalServico> notas,
        IReadOnlyDictionary<Guid, decimal> valorPagoPorNfse,
        Func<string, string> rotuloCompetencia,
        Func<string, string> ordemCompetencia)
    {
        var emitidas = notas.Where(n => n.Status == StatusNfse.Emitida).ToList();

        decimal Fator(NotaFiscalServico n)
        {
            if (!valorPagoPorNfse.TryGetValue(n.Id, out var pago)) return 0m;
            if (n.ValorFaturado <= 0m) return 1m;
            return Math.Min(1m, pago / n.ValorFaturado);
        }

        decimal Rec(decimal valor, NotaFiscalServico n) =>
            decimal.Round(valor * Fator(n), 2, MidpointRounding.AwayFromZero);

        var porCompetencia = emitidas
            .GroupBy(n => n.Competencia)
            .OrderBy(g => ordemCompetencia(g.Key))
            .Select(g => new TributosCompetenciaDto(
                g.Key,
                rotuloCompetencia(g.Key),
                g.Sum(n => n.ValorBaseCbs ?? 0m),
                g.Sum(n => n.ValorCbs ?? 0m),
                g.Sum(n => n.ValorIbs ?? 0m),
                g.Sum(n => Rec(n.ValorCbs ?? 0m, n)),
                g.Sum(n => Rec(n.ValorIbs ?? 0m, n))))
            .Where(c => c.CbsGerado > 0m || c.IbsGerado > 0m)
            .ToList();

        var cbsGerado = porCompetencia.Sum(c => c.CbsGerado);
        var ibsGerado = porCompetencia.Sum(c => c.IbsGerado);
        var cbsRecebido = porCompetencia.Sum(c => c.CbsRecebido);
        var ibsRecebido = porCompetencia.Sum(c => c.IbsRecebido);
        return new TributosIbsCbsDto(
            porCompetencia.Sum(c => c.BaseCalculo),
            cbsGerado,
            ibsGerado,
            cbsGerado + ibsGerado,
            cbsRecebido,
            ibsRecebido,
            cbsRecebido + ibsRecebido,
            cbsGerado + ibsGerado - cbsRecebido - ibsRecebido,
            porCompetencia);
    }
}
