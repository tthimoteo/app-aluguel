namespace Aluguel.Application.Abstractions;

/// <summary>Totais do XML autorizado usados para igualar a cobrança à NFS-e.</summary>
public sealed record NfseTotaisAutorizados(
    decimal ValorLiquido,
    decimal ValorCbs,
    decimal ValorIbs);

/// <summary>Lê valor líquido, CBS e IBS do XML autorizado da NFS-e.</summary>
public interface INfseTotaisAutorizadosReader
{
    NfseTotaisAutorizados Ler(byte[] xmlNfseAutorizado);
}
