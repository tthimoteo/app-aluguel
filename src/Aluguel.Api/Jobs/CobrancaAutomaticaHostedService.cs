using Aluguel.Application.Cobrancas.ProcessarCobrancasAutomaticas;
using MediatR;

namespace Aluguel.Api.Jobs;

/// <summary>
/// Dispara diariamente (a cada hora verifica) a geração de cobranças automáticas
/// no fuso America/Sao_Paulo: mensal no 1º dia útil; semanal às segundas.
/// </summary>
public sealed class CobrancaAutomaticaHostedService(
    IServiceScopeFactory scopes,
    ILogger<CobrancaAutomaticaHostedService> logger) : BackgroundService
{
    private DateOnly? _ultimaExecucao;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExecutarSeNecessarioAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Erro no job de cobrança automática.");
            }

            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }

    private async Task ExecutarSeNecessarioAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        // Garante filtro multi-tenant aberto (CurrentTenant nulo) no escopo do job.
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var hoje = Domain.Cobrancas.CompetenciaCobranca.HojeSaoPaulo();
        if (_ultimaExecucao == hoje)
            return;

        var resultado = await sender.Send(new ProcessarCobrancasAutomaticasCommand(hoje), ct);
        _ultimaExecucao = hoje;
        logger.LogInformation(
            "Cobrança automática {Data}: tentativas={Tentativas} geradas={Geradas} ignoradas={Ignoradas} falhas={Falhas}",
            hoje, resultado.Tentativas, resultado.Geradas, resultado.Ignoradas, resultado.Falhas);
    }
}
