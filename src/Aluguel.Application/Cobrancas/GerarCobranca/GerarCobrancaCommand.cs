using Aluguel.Application.Abstractions;
using Aluguel.Application.Common.Acesso;
using Aluguel.Domain.Contratos;
using Aluguel.Domain.Fiscal;
using MediatR;

namespace Aluguel.Application.Cobrancas.GerarCobranca;

/// <summary>
/// Gera cobrança de uma competência a partir do imóvel/contrato, com valores e flags editáveis na UI.
/// </summary>
public sealed record GerarCobrancaCommand(
    Guid ImovelId,
    string Competencia,
    decimal ValorAluguel,
    bool IncluirCondominio,
    decimal? ValorCondominio,
    bool IncluirIptu,
    decimal? ValorIptu,
    bool IncluirTaxaAdministrativa,
    decimal? ValorTaxaAdministrativa,
    int DiaVencimento,
    bool EmitirNfse,
    OpcaoTributariaCbsResidencial? OpcaoTributariaCbs = null) : IRequest<CobrancaDetalheDto>;

public sealed class GerarCobrancaCommandHandler(
    IImovelRepository imoveis,
    IContratoRepository contratos,
    IClienteRepository clientes,
    IPlanoRepository planos,
    ICobrancaGeracaoService geracao,
    ICurrentUser currentUser,
    IAuthService auth)
    : IRequestHandler<GerarCobrancaCommand, CobrancaDetalheDto>
{
    public async Task<CobrancaDetalheDto> Handle(GerarCobrancaCommand request, CancellationToken cancellationToken)
    {
        var imovel = await imoveis.ObterPorIdAsync(request.ImovelId, cancellationToken)
            ?? throw new InvalidOperationException("Imóvel não encontrado.");

        if (!await EscopoVinculo.PodeAcessarAsync(currentUser, imovel.ClienteId, auth, cancellationToken))
            throw new InvalidOperationException("Sem permissão para gerar cobrança deste imóvel.");

        await AcessoCobranca.GarantirPlanoPermiteAsync(
            currentUser, clientes, planos, imovel.ClienteId, cancellationToken);

        if (imovel.Status != Domain.Common.StatusAtivoInativo.Ativo)
            throw new InvalidOperationException("Somente imóveis ativos podem gerar cobrança.");

        if (string.IsNullOrWhiteSpace(imovel.CompetenciaInicial))
            throw new InvalidOperationException(
                "Cadastre a competência inicial e os dados de cobrança do imóvel antes de gerar.");

        var contratosAtivos = await contratos.ListarAsync(
            imovel.ClienteId, imovel.Id, null, StatusContrato.Ativo, 0, 1, cancellationToken);
        var contrato = contratosAtivos.FirstOrDefault()
            ?? throw new InvalidOperationException(
                "É necessário um contrato ativo no imóvel para gerar a cobrança.");

        return await geracao.GerarAsync(new GerarCobrancaParametros(
            imovel,
            contrato,
            request.Competencia,
            request.ValorAluguel,
            request.IncluirCondominio,
            request.ValorCondominio,
            request.IncluirIptu,
            request.ValorIptu,
            request.IncluirTaxaAdministrativa,
            request.ValorTaxaAdministrativa,
            request.DiaVencimento,
            request.EmitirNfse,
            currentUser.UserId,
            request.OpcaoTributariaCbs), cancellationToken);
    }
}
