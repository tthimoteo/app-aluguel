using Aluguel.Application.Abstractions;
using Aluguel.Application.Fiscal;
using Aluguel.Domain.Fiscal;
using Microsoft.Extensions.Options;

namespace Aluguel.Infrastructure.Integrations.NfseNacional;

public sealed class CbsResidencialConfig(IOptions<CbsResidencialOptions> options) : ICbsResidencialConfig
{
    public CbsResidencialParametros ObterParametros() => options.Value.ParaParametros();
}
