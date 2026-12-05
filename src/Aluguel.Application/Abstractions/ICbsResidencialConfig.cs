using Aluguel.Domain.Fiscal;

namespace Aluguel.Application.Abstractions;

/// <summary>Fornece alíquotas/desconto de CBS residencial (configuráveis).</summary>
public interface ICbsResidencialConfig
{
    CbsResidencialParametros ObterParametros();
}
