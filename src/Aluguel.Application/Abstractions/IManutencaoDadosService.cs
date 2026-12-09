using Aluguel.Application.Manutencao.LimparDadosOperacionais;

namespace Aluguel.Application.Abstractions;

public interface IManutencaoDadosService
{
    Task<LimparDadosOperacionaisResultado> LimparDadosOperacionaisAsync(CancellationToken ct = default);
}
