using Aluguel.Application.Abstractions;
using Aluguel.Application.Common.Acesso;
using MediatR;

namespace Aluguel.Application.Contratos.CancelarContrato;

/// <summary>Cancela o contrato, liberando o imóvel para novo contrato (CASO 3).</summary>
public sealed record CancelarContratoCommand(Guid Id) : IRequest<ContratoDto?>;

public sealed class CancelarContratoCommandHandler(
    IContratoRepository repositorio,
    IImovelRepository imoveis,
    ICurrentUser currentUser,
    IAuthService auth)
    : IRequestHandler<CancelarContratoCommand, ContratoDto?>
{
    public async Task<ContratoDto?> Handle(CancelarContratoCommand request, CancellationToken cancellationToken)
    {
        var contrato = await repositorio.ObterPorIdAsync(request.Id, cancellationToken);
        if (contrato is null || !await EscopoVinculo.PodeAcessarAsync(currentUser, contrato.ClienteId, auth, cancellationToken, exigirGestor: true))
            return null;

        contrato.Cancelar();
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
