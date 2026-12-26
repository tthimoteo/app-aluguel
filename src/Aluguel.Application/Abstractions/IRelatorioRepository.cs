using Aluguel.Application.Relatorios;

namespace Aluguel.Application.Abstractions;

public interface IRelatorioRepository
{
    Task<RelatorioPainelDto> ObterPainelAsync(
        Guid? clienteId,
        Guid? imovelId,
        int? ano,
        int? mes,
        DateOnly? dataInicio,
        DateOnly? dataFim,
        int? diasAtrasoMinimos,
        DateOnly hoje,
        CancellationToken ct = default);

    /// <summary>Cobranças (NFS-e não canceladas) filtradas para a aba Cobranças dos relatórios.</summary>
    Task<RelatorioCobrancasDto> ListarCobrancasAsync(
        RelatorioCobrancasFiltroDto filtro,
        DateOnly hoje,
        CancellationToken ct = default);
}

/// <summary>Gera a planilha XLSX da aba Cobranças, com a soma dos valores ao final.</summary>
public interface IRelatorioCobrancasXlsxGenerator
{
    byte[] Gerar(RelatorioCobrancasDto relatorio, DateTimeOffset geradoEm);
}
