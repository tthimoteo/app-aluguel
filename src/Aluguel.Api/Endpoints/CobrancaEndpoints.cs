using Aluguel.Application.Autorizacao;
using Aluguel.Application.Cobrancas;
using Aluguel.Application.Cobrancas.BaixarArquivoCobranca;
using Aluguel.Application.Cobrancas.GerarCobranca;
using Aluguel.Application.Cobrancas.GerarCobrancasPendentes;
using Aluguel.Application.Cobrancas.GerarFalhasCobrancaPdf;
using Aluguel.Application.Cobrancas.GerarListagemCobrancasPdf;
using Aluguel.Application.Abstractions;
using Aluguel.Application.Cobrancas.ListarCobrancas;
using Aluguel.Application.Cobrancas.ObterCobranca;
using Aluguel.Application.Cobrancas.ObterResumoCobrancas;
using Aluguel.Application.Cobrancas.ProcessarCobrancasAutomaticas;
using Aluguel.Application.Cobrancas.RegistrarPagamentoCobranca;
using Aluguel.Application.Cobrancas.RemoverCobranca;
using Aluguel.Application.Fiscal;
using Aluguel.Domain.Fiscal;
using MediatR;
using Microsoft.Extensions.Options;

namespace Aluguel.Api.Endpoints;

public static class CobrancaEndpoints
{
    public sealed record GerarCobrancaRequest(
        Guid ImovelId,
        string Competencia,
        decimal ValorAluguel,
        bool IncluirCondominio = true,
        decimal? ValorCondominio = null,
        bool IncluirIptu = true,
        decimal? ValorIptu = null,
        bool IncluirTaxaAdministrativa = true,
        decimal? ValorTaxaAdministrativa = null,
        int DiaVencimento = 10,
        bool EmitirNfse = true,
        OpcaoTributariaCbsResidencial? OpcaoTributariaCbs = null);

    public sealed record FalhasCobrancaPdfRequest(IReadOnlyList<FalhaCobrancaPdfItem>? Falhas);

    public sealed record RegistrarPagamentoRequest(
        DateOnly? DataPagamento = null,
        decimal? ValorPago = null);

    public static IEndpointRouteBuilder MapCobrancaEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/cobrancas")
            .WithTags("Cobranças")
            .RequireAuthorization();

        grupo.MapGet("/", async (Guid? clienteId, Guid? imovelId, string? competencia,
            int? skip, int? take, string? pagamento, DateOnly? dataInicio, DateOnly? dataFim,
            ISender sender, CancellationToken ct) =>
        {
            bool? pago = pagamento?.Trim().ToLowerInvariant() switch
            {
                "pago" or "pagos" => true,
                "pendente" or "pendentes" => false,
                _ => null,
            };
            var pagina = await sender.Send(new ListarCobrancasQuery(
                clienteId, imovelId, competencia, skip ?? 0, take ?? 20, pago, dataInicio, dataFim), ct);
            return Results.Ok(pagina);
        })
        .WithName("ListarCobrancas");

        grupo.MapGet("/listagem.pdf", async (Guid? clienteId, Guid? imovelId, string? pagamento,
            DateOnly? dataInicio, DateOnly? dataFim, ISender sender, CancellationToken ct) =>
        {
            bool? pago = pagamento?.Trim().ToLowerInvariant() switch
            {
                "pago" or "pagos" => true,
                "pendente" or "pendentes" => false,
                _ => null,
            };
            var pdf = await sender.Send(
                new GerarListagemCobrancasPdfQuery(clienteId, imovelId, pago, dataInicio, dataFim), ct);
            return Results.File(pdf, "application/pdf", "listagem-cobrancas.pdf");
        })
        .WithName("BaixarListagemCobrancasPdf");

        grupo.MapGet("/resumo", async (Guid? clienteId, ISender sender, CancellationToken ct) =>
        {
            try
            {
                var dto = await sender.Send(new ObterResumoCobrancasQuery(clienteId), ct);
                return Results.Ok(dto);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { erro = ex.Message });
            }
        })
        .WithName("ObterResumoCobrancas");

        grupo.MapGet("/parametros-cbs-residencial", (IOptions<CbsResidencialOptions> opts) =>
        {
            var p = opts.Value.ParaParametros();
            var calcLongo = CbsResidencialCalculo.Calcular(0m, p);
            var calcCurto = CbsResidencialCalculo.Calcular(
                0m, p with { PercentualReducaoAliquota = p.PercentualReducaoAliquotaCurtoPrazo });
            return Results.Ok(new CbsResidencialParametrosDto(
                p.DescontoBaseCalculo,
                p.AliquotaCbsOriginalPercentual,
                p.AliquotaIbsOriginalPercentual,
                p.PercentualReducaoAliquota,
                p.PercentualReducaoAliquotaCurtoPrazo,
                p.DiasLimiteCurtoPrazo,
                calcLongo.AliquotaCbsEfetivaPercentual,
                calcLongo.AliquotaIbsEfetivaPercentual,
                calcCurto.AliquotaCbsEfetivaPercentual,
                calcCurto.AliquotaIbsEfetivaPercentual));
        })
        .WithName("ObterParametrosCbsResidencial");

        grupo.MapPost("/", async (GerarCobrancaRequest req, ISender sender, CancellationToken ct) =>
        {
            try
            {
                var dto = await sender.Send(new GerarCobrancaCommand(
                    req.ImovelId,
                    req.Competencia,
                    req.ValorAluguel,
                    req.IncluirCondominio,
                    req.ValorCondominio,
                    req.IncluirIptu,
                    req.ValorIptu,
                    req.IncluirTaxaAdministrativa,
                    req.ValorTaxaAdministrativa,
                    req.DiaVencimento,
                    req.EmitirNfse,
                    req.OpcaoTributariaCbs), ct);
                return Results.Created($"/api/cobrancas/{dto.Id}", dto);
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { erro = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { erro = ex.Message });
            }
        })
        .WithName("GerarCobranca")
        .RequireAuthorization(Politicas.OperaCobranca);

        grupo.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var dto = await sender.Send(new ObterCobrancaQuery(id), ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        })
        .WithName("ObterCobranca");

        grupo.MapPost("/{id:guid}/pagamento", async (
            Guid id, RegistrarPagamentoRequest? req, ISender sender, CancellationToken ct) =>
        {
            try
            {
                var dto = await sender.Send(new RegistrarPagamentoCobrancaCommand(
                    id, req?.DataPagamento, req?.ValorPago), ct);
                return Results.Ok(dto);
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { erro = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { erro = ex.Message });
            }
        })
        .WithName("RegistrarPagamentoCobranca")
        .RequireAuthorization(Politicas.OperaCobranca);

        grupo.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            try
            {
                var resultado = await sender.Send(new RemoverCobrancaCommand(id), ct);
                return resultado is null ? Results.NotFound() : Results.Ok(resultado);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { erro = ex.Message });
            }
        })
        .WithName("RemoverCobranca")
        .RequireAuthorization(Politicas.OperaCobranca);

        grupo.MapGet("/{id:guid}/nfse.xml", async (Guid id, ISender sender, CancellationToken ct) =>
            await Baixar(id, TipoDownloadCobranca.NfseXml, sender, ct))
        .WithName("BaixarNfseXml");

        grupo.MapGet("/{id:guid}/nfse.pdf", async (Guid id, ISender sender, CancellationToken ct) =>
            await Baixar(id, TipoDownloadCobranca.NfsePdf, sender, ct))
        .WithName("BaixarNfsePdf");

        grupo.MapGet("/{id:guid}/recibo.pdf", async (Guid id, ISender sender, CancellationToken ct) =>
            await Baixar(id, TipoDownloadCobranca.ReciboPdf, sender, ct))
        .WithName("BaixarReciboPdf");

        grupo.MapPost("/gerar-pendentes", async (ISender sender, CancellationToken ct) =>
        {
            var resultado = await sender.Send(new GerarCobrancasPendentesCommand(), ct);
            return Results.Ok(resultado);
        })
        .WithName("GerarCobrancasPendentes")
        .RequireAuthorization(Politicas.OperaCobranca);

        grupo.MapPost("/falhas.pdf", async (FalhasCobrancaPdfRequest req, ISender sender, CancellationToken ct) =>
        {
            var pdf = await sender.Send(new GerarFalhasCobrancaPdfCommand(req.Falhas ?? []), ct);
            return Results.File(pdf, "application/pdf", "cobrancas-nao-geradas.pdf");
        })
        .WithName("BaixarFalhasCobrancaPdf")
        .RequireAuthorization(Politicas.OperaCobranca);

        grupo.MapPost("/processar-automaticas", async (DateOnly? referencia, ISender sender, CancellationToken ct) =>
        {
            var resultado = await sender.Send(new ProcessarCobrancasAutomaticasCommand(referencia), ct);
            return Results.Ok(resultado);
        })
        .WithName("ProcessarCobrancasAutomaticas")
        .RequireAuthorization(p => p.RequireRole("Administrador"));

        return app;
    }

    private static async Task<IResult> Baixar(Guid id, TipoDownloadCobranca tipo, ISender sender, CancellationToken ct)
    {
        try
        {
            var arquivo = await sender.Send(new BaixarArquivoCobrancaQuery(id, tipo), ct);
            if (arquivo is null)
                return Results.NotFound(new { erro = "Arquivo não disponível para esta cobrança." });

            return Results.File(arquivo.Conteudo, arquivo.ContentType, fileDownloadName: arquivo.NomeArquivo);
        }
        catch (FileNotFoundException)
        {
            return Results.NotFound(new { erro = "Arquivo não está disponível no storage." });
        }
    }
}
