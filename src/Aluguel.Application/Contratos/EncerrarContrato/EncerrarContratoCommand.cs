using Aluguel.Application.Abstractions;
using Aluguel.Application.Common.Acesso;
using MediatR;

namespace Aluguel.Application.Contratos.EncerrarContrato;

/// <summary>Encerra o contrato (fim natural), liberando o imóvel para novo contrato (CASO 3).</summary>
public sealed record EncerrarContratoCommand(Guid Id) : IRequest<ContratoDto?>;

public sealed class EncerrarContratoCommandHandler(
    IContratoRepository repositorio,
    IImovelRepository imoveis,
    ICurrentUser currentUser,
    IAuthService auth)
    : IRequestHandler<EncerrarContratoCommand, ContratoDto?>
{
    public async Task<ContratoDto?> Handle(EncerrarContratoCommand request, CancellationToken cancellationToken)
    {
        var contrato = await repositorio.ObterPorIdAsync(request.Id, cancellationToken);
        if (contrato is null || !await EscopoVinculo.PodeAcessarAsync(currentUser, contrato.ClienteId, auth, cancellationToken, exigirGestor: true))
            return null;

        contrato.Encerrar();
        await LimparOpcaoCbsDoImovelAsync(contrato.ImovelId, contrato.Id, cancellationToken);
        await repositorio.SalvarAlteracoesAsync(cancellationToken);
        return contrato.ParaDto();
    }

    private async Task LimparOpcaoCbsDoImovelAsync(Guid imovelId, Guid contratoId, CancellationToken ct)
    {
        var imovel = await imoveis.ObterPorIdAsync(imovelId, ct);
        if (imovel is null) return;
        if (imovel.ContratoIdOpcaoTributariaCbs != contratoId) return;
        imovel.LimparOpcaoTributariaCbs();
    }
}
