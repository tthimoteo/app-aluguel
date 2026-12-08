namespace Aluguel.Application.Clientes;

public sealed record EnderecoDto(
    string? Logradouro,
    string? Numero,
    string? Complemento,
    string? Bairro,
    string? Cidade,
    string? Uf,
    string? Cep);

/// <summary>Representação de leitura de um cliente (resposta da API).</summary>
public sealed record ClienteDto(
    Guid Id,
    string TipoPessoa,
    Guid TenantId,
    Guid? PlanoId,
    /// <summary>Override do Personalizado: máximo de imóveis.</summary>
    int? PlanoMaxImoveis,
    /// <summary>Override do Personalizado: emissão de NFS-e.</summary>
    bool? PlanoPermiteNfse,
    string Status,
    string NomeExibicao,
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
    EnderecoDto Endereco,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Página de resultados para a listagem.</summary>
public sealed record PaginaDto<T>(IReadOnlyList<T> Itens, int Total, int Skip, int Take);
