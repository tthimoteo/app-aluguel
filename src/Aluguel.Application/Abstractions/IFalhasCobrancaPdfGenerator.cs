namespace Aluguel.Application.Abstractions;

public sealed record FalhaCobrancaPdfItem(
    string ImovelNome,
    string InquilinoNome,
    string Competencia,
    string Motivo);

public interface IFalhasCobrancaPdfGenerator
{
    byte[] Gerar(IReadOnlyList<FalhaCobrancaPdfItem> falhas);
}
