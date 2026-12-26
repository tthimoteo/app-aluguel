using Aluguel.Domain.Cobrancas;

namespace Aluguel.Domain.Fiscal;

/// <summary>
/// Define se IBS e CBS compõem o valor total da NFS-e (e o valor faturado da cobrança).
/// Antes de 01/03/2027 os tributos são apenas informados (destacados), sem somar ao total.
/// A referência é o início da competência (<c>dCompet</c>), data do fato gerador.
/// </summary>
public static class ComposicaoTotalIbsCbs
{
    public static readonly DateOnly InicioComposicao = new(2027, 3, 1);

    public static bool CompoeTotal(DateOnly dataCompetencia) => dataCompetencia >= InicioComposicao;

    /// <summary>Competência <c>MM/AAAA</c> ou <c>Sww/AAAA</c>. Competência inválida compõe o total.</summary>
    public static bool CompoeTotal(string? competencia) =>
        competencia is null || !CompetenciaCobranca.Valida(competencia)
            || CompoeTotal(CompetenciaCobranca.Inicio(competencia));

    public static decimal TributosNoTotal(bool compoeTotal, decimal valorCbs, decimal valorIbs) =>
        compoeTotal ? valorCbs + valorIbs : 0m;
}
