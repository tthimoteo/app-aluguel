using Aluguel.Application.Abstractions;
using Aluguel.Application.Auditoria;
using Aluguel.Application.Clientes;
using Aluguel.Domain.Auditoria;
using Aluguel.Domain.Imoveis;
using MediatR;

namespace Aluguel.Application.Imoveis.CriarImovel;

/// <summary>Cadastra um imóvel para o cliente (UC003). O <c>ClienteId</c> já vem resolvido pelo endpoint.</summary>
public sealed record CriarImovelCommand(
    Guid ClienteId,
    string Nome,
    TipoImovel Tipo,
    string? NumeroIptu,
    string? NumeroMatricula,
    EnderecoInput? Endereco,
    string? Finalidade = null,
    string? AreaSetor = null) : IRequest<ImovelDto>;

public sealed class CriarImovelCommandHandler(
    IImovelRepository repositorio,
    ICurrentTenant tenant,
    IAuditoriaService auditoria,
    CatalogoOpcoesImovel catalogo)
    : IRequestHandler<CriarImovelCommand, ImovelDto>
{
    public async Task<ImovelDto> Handle(CriarImovelCommand request, CancellationToken cancellationToken)
    {
        var tenantId = tenant.TenantId
            ?? throw new InvalidOperationException("Tenant não resolvido no token da requisição.");

        if (!await repositorio.LocadorAtivoAsync(request.ClienteId, cancellationToken))
            throw new InvalidOperationException("O locador está inativo. Reative o locador para incluir imóveis.");

        // Revalidação defensiva do limite do plano (a validação de entrada roda no pipeline do MediatR).
        if (!await repositorio.PodeAdicionarImovelAsync(request.ClienteId, cancellationToken))
            throw new InvalidOperationException("Limite de imóveis do plano atingido.");

        var imovel = new Imovel(
            tenantId,
            request.ClienteId,
            request.Nome.Trim(),
            request.Tipo,
            request.Endereco?.ParaValueObject(),
            string.IsNullOrWhiteSpace(request.NumeroIptu) ? null : request.NumeroIptu.Trim(),
            string.IsNullOrWhiteSpace(request.NumeroMatricula) ? null : request.NumeroMatricula.Trim());

        if (imovel.EhComercial)
        {
            imovel.DefinirClassificacaoComercial(
                await catalogo.ResolverAsync(tenantId, request.ClienteId, TipoOpcaoImovel.Finalidade, request.Finalidade, cancellationToken),
                await catalogo.ResolverAsync(tenantId, request.ClienteId, TipoOpcaoImovel.AreaSetor, request.AreaSetor, cancellationToken));
        }

        repositorio.Adicionar(imovel);
        await repositorio.SalvarAlteracoesAsync(cancellationToken);

        var dto = imovel.ParaDto();
        await auditoria.RegistrarAsync(
            AcaoAuditoria.Cadastro, TabelaAuditoria.Imovel, dto.Id, dto.ClienteId,
            null, AuditoriaSnapshots.DeImovel(dto),
            resumo: $"Imóvel «{dto.Nome}» cadastrado",
            cancellationToken: cancellationToken);

        return dto;
    }
}
