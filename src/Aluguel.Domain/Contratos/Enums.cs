namespace Aluguel.Domain.Contratos;

public enum StatusContrato
{
    Ativo = 1,
    Encerrado = 2,
    Cancelado = 3,
}

/// <summary>Periodicidade da cobrança de aluguel no contrato.</summary>
public enum PeriodicidadeCobranca
{
    Mensal = 1,
    Semanal = 2,
}
