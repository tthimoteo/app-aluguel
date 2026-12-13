using Aluguel.Application.Abstractions;
using Aluguel.Application.Common.Acesso;
using Aluguel.Domain.Cobrancas;
using Aluguel.Domain.Common;
using Aluguel.Domain.Contratos;
using Aluguel.Domain.Inquilinos;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Aluguel.Application.Cobrancas.GerarCobrancasPendentes;

public sealed record FalhaGeracaoCobrancaDto(
    string ImovelNome,
    string InquilinoNome,
    string Competencia,
    string Motivo);

public sealed record GerarCobrancasPendentesResultado(
    int Geradas,
    IReadOnlyList<FalhaGeracaoCobrancaDto> Falhas);

public sealed record GerarCobrancasPendentesCommand : IRequest<GerarCobrancasPendentesResultado>;

public sealed class GerarCobrancasPendentesCommandHandler(
    ICurrentUser currentUser,
    IAuthService auth,
    IClienteRepository clientes,
    IServiceScopeFactory scopes)
    : IRequestHandler<GerarCobrancasPendentesCommand, GerarCobrancasPendentesResultado>
{
    public async Task<GerarCobrancasPendentesResultado> Handle(
        GerarCobrancasPendentesCommand request, CancellationToken cancellationToken)
    {
        var clienteIds = await ClientesAcessiveisAsync(cancellationToken);
        var hoje = CompetenciaCobranca.HojeSaoPaulo();
        var geradas = 0;
        var falhas = new List<FalhaGeracaoCobrancaDto>();

        foreach (var clienteId in clienteIds)
        {
            var skip = 0;
            while (true)
            {
                var imoveis = await clientesScopeList(clienteId, skip, cancellationToken);
                if (imoveis.Count == 0) break;

                foreach (var imovel in imoveis)
                    await GerarImovelAsync(imovel, hoje, falhas, () => geradas++, cancellationToken);

                if (imoveis.Count < 100) break;
                skip += 100;
            }
        }

        return new GerarCobrancasPendentesResultado(geradas, falhas);
    }

    private async Task<IReadOnlyList<Domain.Imoveis.Imovel>> clientesScopeList(
        Guid clienteId, int skip, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var imoveis = scope.ServiceProvider.GetRequiredService<IImovelRepository>();
        return await imoveis.ListarAsync(clienteId, null, null, StatusAtivoInativo.Ativo, skip, 100, ct);
    }

    private async Task GerarImovelAsync(
        Domain.Imoveis.Imovel imovelRef,
        DateOnly hoje,
        List<FalhaGeracaoCobrancaDto> falhas,
        Action contabilizar,
        CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var imoveis = scope.ServiceProvider.GetRequiredService<IImovelRepository>();
        var contratos = scope.ServiceProvider.GetRequiredService<IContratoRepository>();
        var inquilinos = scope.ServiceProvider.GetRequiredService<IInquilinoRepository>();
        var cobrancas = scope.ServiceProvider.GetRequiredService<ICobrancaRepository>();
        var planos = scope.ServiceProvider.GetRequiredService<IPlanoRepository>();
        var clientesRepo = scope.ServiceProvider.GetRequiredService<IClienteRepository>();
        var geracao = scope.ServiceProvider.GetRequiredService<ICobrancaGeracaoService>();

        var imovel = await imoveis.ObterPorIdAsync(imovelRef.Id, ct);
        if (imovel is null) return;

        var contratosAtivos = await contratos.ListarAsync(
            imovel.ClienteId, imovel.Id, null, StatusContrato.Ativo, 0, 1, ct);
        var contrato = contratosAtivos.FirstOrDefault();
        var inquilinoNome = "—";
        if (contrato is not null)
        {
            var inquilino = await inquilinos.ObterPorIdAsync(contrato.InquilinoId, ct);
            if (!string.IsNullOrWhiteSpace(inquilino?.Nome))
                inquilinoNome = inquilino.Nome;
        }

        if (contrato is null)
        {
            falhas.Add(new FalhaGeracaoCobrancaDto(imovel.Nome, inquilinoNome, "—", "Imóvel sem contrato ativo."));
            return;
        }

        if (string.IsNullOrWhiteSpace(imovel.CompetenciaInicial))
        {
            falhas.Add(new FalhaGeracaoCobrancaDto(
                imovel.Nome, inquilinoNome, "—", "Imóvel sem competência inicial de cobrança."));
            return;
        }

        if (!await AcessoCobranca.ClientePermiteAsync(clientesRepo, planos, imovel.ClienteId, ct))
        {
            falhas.Add(new FalhaGeracaoCobrancaDto(
                imovel.Nome, inquilinoNome, "—", "O plano do cliente não permite cobrança."));
            return;
        }

        var competencias = CompetenciaCobranca.CompetenciasAte(
            imovel.CompetenciaInicial, contrato.PeriodicidadeCobranca, hoje);

        foreach (var competencia in competencias)
        {
            if (await cobrancas.ExisteCobrancaNaoCanceladaAsync(imovel.Id, competencia, ct))
                continue;

            try
            {
                var taxa = contrato.TaxaAdministrativa ?? 0m;
                await geracao.GerarAsync(new GerarCobrancaParametros(
                    imovel,
                    contrato,
                    competencia,
                    contrato.ValorAluguel,
                    IncluirCondominio: (imovel.DespesasCondominiais ?? 0m) > 0,
                    ValorCondominio: imovel.DespesasCondominiais,
                    IncluirIptu: (imovel.ValorIptu ?? 0m) > 0,
                    ValorIptu: imovel.ValorIptu,
                    IncluirTaxaAdministrativa: taxa > 0,
                    ValorTaxaAdministrativa: taxa,
                    DiaVencimento: contrato.DiaVencimento,
                    EmitirNfse: contrato.EmiteNfse,
                    UsuarioEmissorId: currentUser.UserId), ct);
                contabilizar();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                falhas.Add(new FalhaGeracaoCobrancaDto(
                    imovel.Nome, inquilinoNome, competencia, ex.Message));
            }
        }
    }

    private async Task<IReadOnlyList<Guid>> ClientesAcessiveisAsync(CancellationToken ct)
    {
        if (currentUser.EhAdministrador)
        {
            var ids = new List<Guid>();
            var skip = 0;
            while (true)
            {
                var pagina = await clientes.ListarAsync(null, null, skip, 100, ct);
                ids.AddRange(pagina.Select(c => c.Id));
                if (pagina.Count < 100) break;
                skip += 100;
            }
            return ids;
        }

        if (currentUser.UserId is not { } uid)
            return [];

        var vinculos = await auth.ListarVinculosAsync(uid, ct);
        return vinculos
            .Where(v => string.Equals(v.Status, "Ativo", StringComparison.OrdinalIgnoreCase))
            .Select(v => v.ClienteId)
            .Distinct()
            .ToList();
    }
}
