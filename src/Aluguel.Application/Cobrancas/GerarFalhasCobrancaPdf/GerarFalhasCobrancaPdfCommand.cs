using Aluguel.Application.Abstractions;
using MediatR;

namespace Aluguel.Application.Cobrancas.GerarFalhasCobrancaPdf;

public sealed record GerarFalhasCobrancaPdfCommand(IReadOnlyList<FalhaCobrancaPdfItem> Falhas)
    : IRequest<byte[]>;

public sealed class GerarFalhasCobrancaPdfCommandHandler(IFalhasCobrancaPdfGenerator pdf)
    : IRequestHandler<GerarFalhasCobrancaPdfCommand, byte[]>
{
    public Task<byte[]> Handle(GerarFalhasCobrancaPdfCommand request, CancellationToken cancellationToken)
    {
        var falhas = request.Falhas
            .Where(f => !string.IsNullOrWhiteSpace(f.Motivo))
            .Take(500)
            .Select(f => new FalhaCobrancaPdfItem(
                string.IsNullOrWhiteSpace(f.ImovelNome) ? "—" : f.ImovelNome.Trim(),
                string.IsNullOrWhiteSpace(f.InquilinoNome) ? "—" : f.InquilinoNome.Trim(),
                string.IsNullOrWhiteSpace(f.Competencia) ? "—" : f.Competencia.Trim(),
                f.Motivo.Trim()))
            .ToList();
        return Task.FromResult(pdf.Gerar(falhas));
    }
}
