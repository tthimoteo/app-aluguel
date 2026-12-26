using Aluguel.Application.Abstractions;
using Aluguel.Domain.Assinaturas;
using Aluguel.Domain.Clientes;
using Aluguel.Domain.Common;
using Aluguel.Domain.Contratos;
using Aluguel.Domain.Imoveis;
using Aluguel.Domain.Inquilinos;

namespace Aluguel.Application.UnitTests.Fakes;

public sealed class FakeImovelRepository : IImovelRepository
{
    public List<Imovel> Itens { get; } = [];
    public HashSet<Guid> ImoveisComContratoAtivo { get; } = [];
    public bool PodeAdicionar { get; set; } = true;
    public int SalvouVezes { get; private set; }

    public Task<Imovel?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Itens.FirstOrDefault(i => i.Id == id));

    public Task<IReadOnlyList<Imovel>> ListarAsync(Guid? clienteId, string? termo, TipoImovel? tipo,
        StatusAtivoInativo? status, int skip, int take, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Imovel>>(
            Itens.Where(i => (clienteId == null || i.ClienteId == clienteId) && (status == null || i.Status == status))
                .Skip(skip).Take(take).ToList());

    public Task<int> ContarAsync(Guid? clienteId, string? termo, TipoImovel? tipo,
        StatusAtivoInativo? status, CancellationToken ct = default) =>
        Task.FromResult(Itens.Count(i =>
            (clienteId == null || i.ClienteId == clienteId)
            && (status == null || i.Status == status)
            && (tipo == null || i.Tipo == tipo)));

    public Task<bool> PodeAdicionarImovelAsync(Guid clienteId, CancellationToken ct = default) =>
        Task.FromResult(PodeAdicionar);

    public Task<bool> PossuiContratoAtivoAsync(Guid imovelId, CancellationToken ct = default) =>
        Task.FromResult(ImoveisComContratoAtivo.Contains(imovelId));

    public void Adicionar(Imovel imovel) => Itens.Add(imovel);

    public HashSet<Guid> LocadoresInativos { get; } = [];

    public Task<IReadOnlyList<Imovel>> ListarAtivosDoLocadorAsync(Guid clienteId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Imovel>>(
            Itens.Where(i => i.ClienteId == clienteId && i.Status == StatusAtivoInativo.Ativo).ToList());

    public Task<bool> LocadorAtivoAsync(Guid clienteId, CancellationToken ct = default) =>
        Task.FromResult(!LocadoresInativos.Contains(clienteId));

    public Task<int> SalvarAlteracoesAsync(CancellationToken ct = default)
    {
        SalvouVezes++;
        return Task.FromResult(1);
    }
}

public sealed class FakeInquilinoRepository : IInquilinoRepository
{
    public List<Inquilino> Itens { get; } = [];
    public HashSet<Guid> InquilinosComContratoAtivo { get; } = [];
    public int SalvouVezes { get; private set; }

    public Task<Inquilino?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Itens.FirstOrDefault(i => i.Id == id));

    public Task<IReadOnlyList<Inquilino>> ListarAsync(Guid? clienteId, string? termo, TipoPessoa? tipoPessoa,
        StatusAtivoInativo? status, Guid? imovelId, int skip, int take, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Inquilino>>(
            Itens.Where(i => (clienteId == null || i.ClienteId == clienteId)
                && (imovelId == null || i.ImovelId == imovelId))
                .Skip(skip).Take(take).ToList());

    public Task<int> ContarAsync(Guid? clienteId, string? termo, TipoPessoa? tipoPessoa,
        StatusAtivoInativo? status, Guid? imovelId, CancellationToken ct = default) =>
        Task.FromResult(Itens.Count(i => (clienteId == null || i.ClienteId == clienteId)
            && (imovelId == null || i.ImovelId == imovelId)));

    public Task<bool> PossuiContratoAtivoAsync(Guid inquilinoId, CancellationToken ct = default) =>
        Task.FromResult(InquilinosComContratoAtivo.Contains(inquilinoId));

    public Task<bool> ImovelPossuiInquilinoAtivoAsync(Guid imovelId, Guid? ignorarInquilinoId = null, CancellationToken ct = default) =>
        Task.FromResult(Itens.Any(i => i.ImovelId == imovelId
            && i.Status == StatusAtivoInativo.Ativo
            && (ignorarInquilinoId == null || i.Id != ignorarInquilinoId)));

    public void Adicionar(Inquilino inquilino) => Itens.Add(inquilino);

    public Task<int> SalvarAlteracoesAsync(CancellationToken ct = default)
    {
        SalvouVezes++;
        return Task.FromResult(1);
    }
}

public sealed class FakeContratoRepository : IContratoRepository
{
    public List<Contrato> Itens { get; } = [];
    public int SalvouVezes { get; private set; }

    public Task<Contrato?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Itens.FirstOrDefault(c => c.Id == id));

    public Task<IReadOnlyList<Contrato>> ListarAsync(Guid? clienteId, Guid? imovelId, Guid? inquilinoId,
        StatusContrato? status, int skip, int take, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Contrato>>(
            Itens.Where(c => (clienteId == null || c.ClienteId == clienteId)
                    && (imovelId == null || c.ImovelId == imovelId)
                    && (status == null || c.Status == status))
                .Skip(skip).Take(take).ToList());

    public Task<int> ContarAsync(Guid? clienteId, Guid? imovelId, Guid? inquilinoId,
        StatusContrato? status, CancellationToken ct = default) =>
        Task.FromResult(Itens.Count(c => clienteId == null || c.ClienteId == clienteId));

    public Task<bool> ImovelPossuiContratoAtivoAsync(Guid imovelId, Guid? ignorarId, CancellationToken ct = default) =>
        Task.FromResult(Itens.Any(c => c.ImovelId == imovelId && c.Status == StatusContrato.Ativo
            && (ignorarId == null || c.Id != ignorarId)));

    public Task<IReadOnlyList<Contrato>> ListarAtivosComCobrancaAutomaticaAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Contrato>>(
            Itens.Where(c => c.Status == StatusContrato.Ativo && c.CobrancaAutomatica).ToList());

    public void Adicionar(Contrato contrato) => Itens.Add(contrato);

    public Task<int> SalvarAlteracoesAsync(CancellationToken ct = default)
    {
        SalvouVezes++;
        return Task.FromResult(1);
    }
}

public sealed class FakePlanoRepository : IPlanoRepository
{
    public List<Plano> Itens { get; } = [];

    public Task<Plano?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Itens.FirstOrDefault(p => p.Id == id));

    public Task<Plano?> ObterPorCodigoAsync(string codigo, CancellationToken ct = default) =>
        Task.FromResult(Itens.FirstOrDefault(p => p.Codigo == codigo && p.Ativo));

    public Task<IReadOnlyList<Plano>> ListarAtivosAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Plano>>(Itens.Where(p => p.Ativo).ToList());
}

public sealed class FakeOpcaoImovelRepository(List<Imovel>? imoveis = null) : IOpcaoImovelRepository
{
    public List<OpcaoImovel> Itens { get; } = [];
    public List<Imovel> Imoveis { get; } = imoveis ?? [];
    public int SalvouVezes { get; private set; }

    public Task<IReadOnlyList<OpcaoImovel>> ListarAsync(Guid clienteId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<OpcaoImovel>>(Itens.Where(o => o.ClienteId == clienteId).ToList());

    public Task<OpcaoImovel?> ObterPorIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Itens.FirstOrDefault(o => o.Id == id));

    public Task<IReadOnlyDictionary<(TipoOpcaoImovel Tipo, string Nome), int>> ContarUsoAsync(
        Guid clienteId, CancellationToken ct = default)
    {
        var doLocador = Imoveis.Where(i => i.ClienteId == clienteId).ToList();
        var uso = doLocador.Where(i => i.Finalidade != null)
            .GroupBy(i => (TipoOpcaoImovel.Finalidade, i.Finalidade!))
            .Concat(doLocador.Where(i => i.AreaSetor != null).GroupBy(i => (TipoOpcaoImovel.AreaSetor, i.AreaSetor!)))
            .ToDictionary(g => g.Key, g => g.Count());
        return Task.FromResult<IReadOnlyDictionary<(TipoOpcaoImovel Tipo, string Nome), int>>(uso);
    }

    public void Adicionar(OpcaoImovel opcao) => Itens.Add(opcao);

    public Task<int> RenomearAsync(OpcaoImovel opcao, string novoNome, CancellationToken ct = default)
    {
        var antigo = opcao.Nome;
        opcao.Renomear(novoNome);
        return Task.FromResult(Substituir(opcao, antigo, opcao.Nome));
    }

    public Task<int> RemoverAsync(OpcaoImovel opcao, CancellationToken ct = default)
    {
        Itens.Remove(opcao);
        return Task.FromResult(Substituir(opcao, opcao.Nome, null));
    }

    public Task<int> SalvarAlteracoesAsync(CancellationToken ct = default)
    {
        SalvouVezes++;
        return Task.FromResult(1);
    }

    private int Substituir(OpcaoImovel opcao, string de, string? para)
    {
        var afetados = 0;
        foreach (var i in Imoveis.Where(i => i.ClienteId == opcao.ClienteId))
        {
            if (opcao.Tipo == TipoOpcaoImovel.Finalidade && i.Finalidade == de)
            {
                i.DefinirClassificacaoComercial(para, i.AreaSetor);
                afetados++;
            }
            else if (opcao.Tipo == TipoOpcaoImovel.AreaSetor && i.AreaSetor == de)
            {
                i.DefinirClassificacaoComercial(i.Finalidade, para);
                afetados++;
            }
        }
        return afetados;
    }
}
