using Aluguel.Application.Abstractions;
using Aluguel.Application.Auditoria;
using Aluguel.Application.Common.Validacoes;
using Aluguel.Domain.Assinaturas;
using Aluguel.Domain.Auditoria;
using Aluguel.Domain.Clientes;
using MediatR;

namespace Aluguel.Application.Clientes.CriarCliente;

public sealed record CriarClienteCommand(
    TipoPessoa TipoPessoa,
    Guid? PlanoId,
    int? PlanoMaxImoveis,
    bool? PlanoPermiteNfse,
    string? Nome,
    string? Cpf,
    DateOnly? DataNascimento,
    string? RazaoSocial,
    string? NomeFantasia,
    string? Cnpj,
    string? InscricaoMunicipal,
    string? CnaePrincipal,
    string? CodigoServico,
    string? CodigoIndicadorOperacao,
    string? ClassificacaoTributaria,
    string? RegimeTributario,
    string? Telefone,
    string? Email,
    EnderecoInput? Endereco) : IRequest<ClienteDto>;

public sealed class CriarClienteCommandHandler(
    IClienteRepository repositorio,
    IPlanoRepository planos,
    ICurrentTenant tenant,
    ICurrentUser currentUser,
    IAuditoriaService auditoria)
    : IRequestHandler<CriarClienteCommand, ClienteDto>
{
    public async Task<ClienteDto> Handle(CriarClienteCommand request, CancellationToken cancellationToken)
    {
        if (!currentUser.EhAdministrador)
            throw new InvalidOperationException("Somente o Administrador pode cadastrar clientes manualmente.");

        var tenantId = tenant.TenantId
            ?? throw new InvalidOperationException("Tenant não resolvido no token da requisição.");

        var endereco = request.Endereco?.ParaValueObject();

        var cliente = request.TipoPessoa == TipoPessoa.PF
            ? Cliente.CriarPessoaFisica(tenantId, planoId: null, request.Nome!,
                Documento.SomenteDigitos(request.Cpf)!, request.DataNascimento,
                request.Telefone, request.Email, endereco)
            : Cliente.CriarPessoaJuridica(tenantId, planoId: null, request.RazaoSocial!, request.NomeFantasia,
                Documento.SomenteDigitos(request.Cnpj)!, request.InscricaoMunicipal, request.CnaePrincipal,
                request.Telefone, request.Email, endereco);

        if (request.PlanoId is { } planoId)
            await AplicarPlanoAsync(cliente, planoId, request.PlanoMaxImoveis, request.PlanoPermiteNfse, cancellationToken);

        RegimeTributario? regime = null;
        if (!string.IsNullOrWhiteSpace(request.RegimeTributario)
            && Enum.TryParse<RegimeTributario>(request.RegimeTributario, ignoreCase: true, out var r))
        {
            regime = r;
        }

        cliente.DefinirDadosFiscaisNfse(
            request.CnaePrincipal,
            request.CodigoServico,
            regime,
            request.CodigoIndicadorOperacao,
            request.ClassificacaoTributaria);

        repositorio.Adicionar(cliente);
        await repositorio.SalvarAlteracoesAsync(cancellationToken);

        var dto = cliente.ParaDto();
        await auditoria.RegistrarAsync(
            AcaoAuditoria.Cadastro, TabelaAuditoria.Cliente, dto.Id, dto.Id,
            null, AuditoriaSnapshots.DeCliente(dto),
            resumo: $"Cliente «{dto.NomeExibicao}» cadastrado",
            cancellationToken: cancellationToken);
        return dto;
    }

    private async Task AplicarPlanoAsync(
        Cliente cliente, Guid planoId, int? maxImoveis, bool? permiteNfse, CancellationToken ct)
    {
        var plano = await planos.ObterPorIdAsync(planoId, ct)
            ?? throw new InvalidOperationException("Plano informado não foi encontrado.");

        if (!plano.Ativo)
            throw new InvalidOperationException("Plano inativo não pode ser alocado.");

        if (LimitesEfetivosDoPlano.EhPersonalizado(plano))
        {
            if (maxImoveis is null)
                throw new InvalidOperationException(
                    "Informe a quantidade máxima de imóveis para o plano Personalizado.");
            cliente.DefinirPlanoPersonalizado(plano.Id, maxImoveis.Value, permiteNfse ?? false);
            return;
        }

        cliente.DefinirPlano(plano.Id);
    }
}
