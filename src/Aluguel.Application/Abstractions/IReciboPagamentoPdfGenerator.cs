namespace Aluguel.Application.Abstractions;

/// <summary>Dados para o PDF do recibo de pagamento do inquilino.</summary>
public sealed record ReciboPagamentoModelo(
    string Competencia,
    decimal ValorPago,
    DateOnly DataPagamento,
    string LocadorNome,
    string ImovelNome,
    string? InquilinoNome,
    long? NumeroNfse,
    bool TemNfseEmitida);

/// <summary>Gera o PDF do recibo ao marcar pagamento da cobrança.</summary>
public interface IReciboPagamentoPdfGenerator
{
    byte[] Gerar(ReciboPagamentoModelo modelo);
}
