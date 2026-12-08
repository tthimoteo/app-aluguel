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
    /// <summary>True para o plano Personalizado — só o Administrador aloca.</summary>
    bool SomenteAdministrador);
