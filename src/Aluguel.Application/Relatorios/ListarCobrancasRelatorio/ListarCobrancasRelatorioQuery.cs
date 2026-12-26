using Aluguel.Application.Abstractions;
using Aluguel.Application.Common.Acesso;
using Aluguel.Domain.Imoveis;
using MediatR;

namespace Aluguel.Application.Relatorios.ListarCobrancasRelatorio;

/// <summary>Aba Cobranças dos relatórios: lista filtrada com totais.</summary>
public sealed record ListarCobrancasRelatorioQuery(
    DateOnly? DataInicio = null,
    DateOnly? DataFim = null,
    Guid? ClienteId = null,
    TipoImovel? Tipo = null,
    string? Finalidade = null,
    string? AreaSetor = null,
    StatusCobrancaRelatorio? Status = null) : IRequest<RelatorioCobrancasDto>;

/// <summary>Mesma lista em planilha XLSX, com a linha de totais ao final.</summary>
public sealed record ExportarCobrancasRelatorioXlsxQuery(ListarCobrancasRelatorioQuery Filtro) : IRequest<byte[]>;

public sealed class ListarCobrancasRelatorioQueryHandler(
    IRelatorioRepository relatorios,
    ICurrentUser currentUser,
    IAuthService auth)
    : IRequestHandler<ListarCobrancasRelatorioQuery, RelatorioCobrancasDto>
{
    public Task<RelatorioCobrancasDto> Handle(ListarCobrancasRelatorioQuery request, CancellationToken ct) =>
        ConsultaCobrancasRelatorio.ExecutarAsync(relatorios, currentUser, auth, request, ct);
}

public sealed class ExportarCobrancasRelatorioXlsxQueryHandler(
    IRelatorioRepository relatorios,
    ICurrentUser currentUser,
    IAuthService auth,
    IRelatorioCobrancasXlsxGenerator xlsx)
    : IRequestHandler<ExportarCobrancasRelatorioXlsxQuery, byte[]>
{
    public async Task<byte[]> Handle(ExportarCobrancasRelatorioXlsxQuery request, CancellationToken ct)
    {
        var relatorio = await ConsultaCobrancasRelatorio.ExecutarAsync(relatorios, currentUser, auth, request.Filtro, ct);
        return xlsx.Gerar(relatorio, DateTimeOffset.UtcNow);
    }
}

internal static class ConsultaCobrancasRelatorio
{
    public static async Task<RelatorioCobrancasDto> ExecutarAsync(
        IRelatorioRepository relatorios, ICurrentUser currentUser, IAuthService auth,
        ListarCobrancasRelatorioQuery q, CancellationToken ct)
    {
        var clienteId = await EscopoVinculo.ResolverListagemAsync(currentUser, q.ClienteId, auth, ct);
        if (!currentUser.EhAdministrador && clienteId is null)
            throw new InvalidOperationException("Selecione um locador no contexto da sessão.");
        if (q.DataInicio is { } de && q.DataFim is { } ate && de > ate)
            throw new InvalidOperationException("A data inicial deve ser anterior ou igual à data final.");

        var filtro = new RelatorioCobrancasFiltroDto(
            q.DataInicio, q.DataFim, clienteId, q.Tipo,
            OpcoesImovelPadrao.Normalizar(q.Finalidade),
            OpcoesImovelPadrao.Normalizar(q.AreaSetor),
            q.Status);
        return await relatorios.ListarCobrancasAsync(filtro, DateOnly.FromDateTime(DateTime.UtcNow), ct);
    }
}
