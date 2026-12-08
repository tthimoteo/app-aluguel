namespace Aluguel.Application.Planos;

public sealed record PlanoDto(
    Guid Id,
    string Codigo,
    string Nome,
    int? MaxImoveis,
    int? MaxUsuarios,
    bool PermiteNfse,
    bool PermiteBoleto,
    int TrialDias,
    decimal? ValorMensal,
    /// <summary>Reservado por compatibilidade da API (sempre false).</summary>
    bool SomenteAdministrador);
