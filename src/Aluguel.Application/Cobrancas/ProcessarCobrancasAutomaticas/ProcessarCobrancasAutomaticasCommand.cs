using Aluguel.Application.Abstractions;
using Aluguel.Domain.Cobrancas;
using MediatR;

namespace Aluguel.Application.Cobrancas.ProcessarCobrancasAutomaticas;

/// <summary>
/// Gera cobranças automáticas do dia: mensal no 1º dia útil; semanal toda segunda-feira (America/Sao_Paulo).
/// </summary>
public sealed record ProcessarCobrancasAutomaticasCommand(DateOnly? Referencia = null)
    : IRequest<ProcessarCobrancasAutomaticasResultado>;

public sealed record ProcessarCobrancasAutomaticasResultado(int Tentativas, int Geradas, int Ignoradas, int Falhas);

public sealed class ProcessarCobrancasAutomaticasCommandHandler(
    IContratoRepository contratos,
    IImovelRepository imoveis,
    ICobrancaGeracaoService geracao)
    : IRequestHandler<ProcessarCobrancasAutomaticasCommand, ProcessarCobrancasAutomaticasResultado>
{
    public async Task<ProcessarCobrancasAutomaticasResultado> Handle(
        ProcessarCobrancasAutomaticasCommand request, CancellationToken cancellationToken)
    {
        var hoje = request.Referencia ?? CompetenciaCobranca.HojeSaoPaulo();
        var lista = await contratos.ListarAtivosComCobrancaAutomaticaAsync(cancellationToken);

        var tentativas = 0;
        var geradas = 0;
        var ignoradas = 0;
        var falhas = 0;

        foreach (var contrato in lista)
        {
            if (!CompetenciaCobranca.DeveGerarAutomaticaHoje(hoje, contrato.PeriodicidadeCobranca))
            {
                ignoradas++;
                continue;
            }

            tentativas++;
            try
            {
                var imovel = await imoveis.ObterPorIdAsync(contrato.ImovelId, cancellationToken);
                if (imovel is null || imovel.Status != Domain.Common.StatusAtivoInativo.Ativo)
                {
                    ignoradas++;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(imovel.CompetenciaInicial))
                {
                    ignoradas++;
                    continue;
                }

                var competencia = CompetenciaCobranca.ParaData(hoje, contrato.PeriodicidadeCobranca);
                var taxa = contrato.TaxaAdministrativa ?? 0m;

                await geracao.GerarAsync(new GerarCobrancaParametros(
                    imovel,
                    contrato,
                    competencia,
                    contrato.ValorAluguel,
                    IncluirCondominio: (imovel.DespesasCondominiais ?? 0m) > 0,
                    ValorCondominio: imovel.DespesasCondominiais,
                    IncluirIptu: (imovel.ValorIptu ?? 0m) > 0,
                    ValorIptu: imovel.ValorIptu,
                    IncluirTaxaAdministrativa: taxa > 0,
                    ValorTaxaAdministrativa: taxa,
                    DiaVencimento: contrato.DiaVencimento,
                    EmitirNfse: contrato.EmiteNfse,
                    UsuarioEmissorId: null), cancellationToken);

                geradas++;
            }
            catch (InvalidOperationException)
            {
                // Ex.: já existe cobrança na competência — conta como ignorada.
                ignoradas++;
            }
            catch (Exception)
            {
                falhas++;
            }
        }

        return new ProcessarCobrancasAutomaticasResultado(tentativas, geradas, ignoradas, falhas);
    }
}
