using Aluguel.Domain.Imoveis;

namespace Aluguel.Application.Relatorios;

/// <summary>Situação da cobrança no relatório: paga, pendente (a vencer) ou atrasada (vencida sem pagamento).</summary>
public enum StatusCobrancaRelatorio
{
    Pago = 1,
    Pendente = 2,
    Atrasado = 3,
}

public static class StatusCobrancaRelatorioRegra
{
    public static StatusCobrancaRelatorio Classificar(bool pago, DateOnly vencimento, DateOnly hoje) =>
        pago ? StatusCobrancaRelatorio.Pago
        : vencimento < hoje ? StatusCobrancaRelatorio.Atrasado
        : StatusCobrancaRelatorio.Pendente;
}

/// <summary>Filtros da aba Cobranças dos relatórios. Período pela data de início da competência.</summary>
public sealed record RelatorioCobrancasFiltroDto(
    DateOnly? DataInicio,
    DateOnly? DataFim,
    Guid? ClienteId,
    TipoImovel? Tipo,
    string? Finalidade,
    string? AreaSetor,
    StatusCobrancaRelatorio? Status);

public sealed record LinhaRelatorioCobrancaDto(
    Guid NfseId,
    string Competencia,
    DateOnly Vencimento,
    Guid ClienteId,
    string LocadorNome,
    Guid ImovelId,
    string ImovelNome,
    string TipoImovel,
    string? Finalidade,
    string? AreaSetor,
    string? LocatarioNome,
    decimal ValorFaturado,
    decimal Cbs,
    decimal Ibs,
    decimal? ValorPago,
    DateOnly? DataPagamento,
    string Status);

public sealed record TotaisRelatorioCobrancasDto(
    int Quantidade,
    decimal ValorFaturado,
    decimal Cbs,
    decimal Ibs,
    decimal ValorPago,
    decimal ValorEmAberto);

public sealed record RelatorioCobrancasDto(
    RelatorioCobrancasFiltroDto Filtro,
    IReadOnlyList<LinhaRelatorioCobrancaDto> Itens,
    TotaisRelatorioCobrancasDto Totais,
    IReadOnlyList<string> FinalidadesDisponiveis,
    IReadOnlyList<string> AreasDisponiveis)
{
    public static TotaisRelatorioCobrancasDto Somar(IReadOnlyList<LinhaRelatorioCobrancaDto> itens) => new(
        itens.Count,
        itens.Sum(i => i.ValorFaturado),
        itens.Sum(i => i.Cbs),
        itens.Sum(i => i.Ibs),
        itens.Sum(i => i.ValorPago ?? 0m),
        itens.Where(i => i.ValorPago is null).Sum(i => i.ValorFaturado));
}
