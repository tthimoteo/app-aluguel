using Aluguel.Application.Abstractions;
using Aluguel.Application.Auditoria;
using Aluguel.Application.Clientes;
using Aluguel.Application.Common.Acesso;
using Aluguel.Domain.Auditoria;
using Aluguel.Domain.Common;
using Aluguel.Domain.Imoveis;
using MediatR;

namespace Aluguel.Application.Imoveis.AtualizarImovel;

public sealed record AtualizarImovelCommand(
    Guid Id,
    string Nome,
    TipoImovel Tipo,
    string? NumeroIptu,
    string? NumeroMatricula,
    StatusAtivoInativo Status,
    EnderecoInput? Endereco,
    string? Finalidade = null,
    string? AreaSetor = null) : IRequest<ImovelDto?>;

public sealed class AtualizarImovelCommandHandler(
    IImovelRepository repositorio,
    ICurrentUser currentUser,
    IAuthService auth,
    IAuditoriaService auditoria,
    CatalogoOpcoesImovel catalogo)
    : IRequestHandler<AtualizarImovelCommand, ImovelDto?>
{
    public async Task<ImovelDto?> Handle(AtualizarImovelCommand request, CancellationToken cancellationToken)
    {
        var imovel = await repositorio.ObterPorIdAsync(request.Id, cancellationToken);
        if (imovel is null || !await EscopoVinculo.PodeAcessarAsync(currentUser, imovel.ClienteId, auth, cancellationToken, exigirGestor: true))
            return null;

        if (request.Status == StatusAtivoInativo.Ativo
            && !await repositorio.LocadorAtivoAsync(imovel.ClienteId, cancellationToken))
            throw new InvalidOperationException("O locador está inativo. Reative o locador para ativar o imóvel.");

        var antes = AuditoriaSnapshots.DeImovel(imovel.ParaDto());

        imovel.Atualizar(
            request.Nome.Trim(),
            request.Tipo,
            request.Endereco?.ParaValueObject(),
            string.IsNullOrWhiteSpace(request.NumeroIptu) ? null : request.NumeroIptu.Trim(),
            string.IsNullOrWhiteSpace(request.NumeroMatricula) ? null : request.NumeroMatricula.Trim());

        if (imovel.EhComercial)
        {
            imovel.DefinirClassificacaoComercial(
                await catalogo.ResolverAsync(imovel.TenantId, imovel.ClienteId, TipoOpcaoImovel.Finalidade, request.Finalidade, cancellationToken),
                await catalogo.ResolverAsync(imovel.TenantId, imovel.ClienteId, TipoOpcaoImovel.AreaSetor, request.AreaSetor, cancellationToken));
        }

        if (request.Status == StatusAtivoInativo.Ativo && imovel.Status != StatusAtivoInativo.Ativo)
        {
            // Reativar consome uma vaga do plano (imóveis inativos não contam no limite).
            if (!await repositorio.PodeAdicionarImovelAsync(imovel.ClienteId, cancellationToken))
                throw new InvalidOperationException("Limite de imóveis do plano atingido.");
            imovel.Ativar();
        }
        else if (request.Status == StatusAtivoInativo.Inativo)
        {
            imovel.Inativar();
        }

        await repositorio.SalvarAlteracoesAsync(cancellationToken);
        var dto = imovel.ParaDto();
        await auditoria.RegistrarAsync(
            AcaoAuditoria.Alteracao, TabelaAuditoria.Imovel, dto.Id, dto.ClienteId,
            antes, AuditoriaSnapshots.DeImovel(dto),
            resumo: $"Imóvel «{dto.Nome}» alterado",
            cancellationToken: cancellationToken);
        return dto;
    }
}
