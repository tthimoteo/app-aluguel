using Aluguel.Application.Abstractions;
using Aluguel.Application.Auditoria;
using Aluguel.Application.Common.Acesso;
using Aluguel.Domain.Auditoria;
using Aluguel.Domain.Contratos;
using Aluguel.Domain.Fiscal;
using Aluguel.Domain.Imoveis;
using MediatR;

namespace Aluguel.Application.Imoveis.DefinirCobrancaImovel;

/// <summary>Atualiza o cadastro de cobrança do imóvel (entre dados básicos e inquilino).</summary>
public sealed record DefinirCobrancaImovelCommand(
    Guid Id,
    string? CompetenciaInicial,
    PropositoLocacao? PropositoLocacao,
    int? DiaVencimentoCobranca,
    decimal? DespesasCondominiais,
    decimal? ValorIptu,
    OpcaoTributariaCbsResidencial? OpcaoTributariaCbs = null) : IRequest<ImovelDto?>;

public sealed class DefinirCobrancaImovelCommandHandler(
    IImovelRepository repositorio,
    IContratoRepository contratos,
    ICurrentUser currentUser,
    IAuthService auth,
    IAuditoriaService auditoria)
    : IRequestHandler<DefinirCobrancaImovelCommand, ImovelDto?>
{
    public async Task<ImovelDto?> Handle(DefinirCobrancaImovelCommand request, CancellationToken cancellationToken)
    {
        var imovel = await repositorio.ObterPorIdAsync(request.Id, cancellationToken);
        if (imovel is null || !await EscopoVinculo.PodeAcessarAsync(currentUser, imovel.ClienteId, auth, cancellationToken, exigirGestor: true))
            return null;

        var antes = AuditoriaSnapshots.DeCobrancaImovelEntidade(imovel);
        var jaTinhaCobranca = !string.IsNullOrWhiteSpace(imovel.CompetenciaInicial)
                              || imovel.DiaVencimentoCobranca is not null;

        var competencia = string.IsNullOrWhiteSpace(request.CompetenciaInicial)
            ? null
            : request.CompetenciaInicial.Trim();

        imovel.DefinirCobranca(
            competencia,
            request.PropositoLocacao,
            request.DiaVencimentoCobranca,
            request.DespesasCondominiais,
            request.ValorIptu);

        if (ImovelCbsResidencial.EhLocacaoResidencial(imovel))
        {
            // Regra única: não há mais escolha. Grava TarifaSocial quando já houver contrato ativo.
            var ativos = await contratos.ListarAsync(
                imovel.ClienteId, imovel.Id, null, StatusContrato.Ativo, 0, 1, cancellationToken);
            imovel.DefinirOpcaoTributariaCbsCadastro(
                OpcaoTributariaCbsResidencial.TarifaSocial,
                ativos.FirstOrDefault()?.Id);
        }
        else
        {
            imovel.LimparOpcaoTributariaCbs();
        }

        await repositorio.SalvarAlteracoesAsync(cancellationToken);
        var dto = imovel.ParaDto();
        await auditoria.RegistrarAsync(
            jaTinhaCobranca ? AcaoAuditoria.Alteracao : AcaoAuditoria.Cadastro,
            TabelaAuditoria.Cobranca,
            dto.Id,
            dto.ClienteId,
            antes,
            AuditoriaSnapshots.DeCobrancaImovel(dto),
            resumo: $"Dados de cobrança do imóvel «{dto.Nome}»",
            cancellationToken: cancellationToken);
        return dto;
    }
}
