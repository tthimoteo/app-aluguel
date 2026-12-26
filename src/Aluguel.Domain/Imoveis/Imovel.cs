using Aluguel.Domain.Common;
using Aluguel.Domain.Fiscal;
using Aluguel.Domain.ValueObjects;

namespace Aluguel.Domain.Imoveis;

/// <summary>Imóvel do cliente disponível para locação (§7).</summary>
public class Imovel : AggregateRoot, ITenantOwned, IAuditable, ISoftDeletable
{
    public Guid TenantId { get; private set; }
    public Guid ClienteId { get; private set; }
    public string Nome { get; private set; } = default!;
    public TipoImovel Tipo { get; private set; }
    public Endereco Endereco { get; private set; } = Endereco.Vazio();
    public string? NumeroIptu { get; private set; }
    public string? NumeroMatricula { get; private set; }
    public StatusAtivoInativo Status { get; private set; } = StatusAtivoInativo.Ativo;

    /// <summary>Finalidade do imóvel comercial (ex.: Loja, Galpão). Opcional; nula em residencial.</summary>
    public string? Finalidade { get; private set; }
    /// <summary>Área (setor) do imóvel comercial (ex.: Térreo, Galeria). Opcional; nula em residencial.</summary>
    public string? AreaSetor { get; private set; }

    /// <summary>Competência inicial da cobrança no formato MM/AAAA.</summary>
    public string? CompetenciaInicial { get; private set; }
    public PropositoLocacao? PropositoLocacao { get; private set; }
    public int? DiaVencimentoCobranca { get; private set; }
    public decimal? DespesasCondominiais { get; private set; }
    /// <summary>Valor monetário do IPTU (distinto do número/cadastro municipal).</summary>
    public decimal? ValorIptu { get; private set; }

    /// <summary>
    /// Opção de CBS residencial escolhida na 1ª NFS-e; válida enquanto o contrato vinculado estiver vigente.
    /// </summary>
    public OpcaoTributariaCbsResidencial? OpcaoTributariaCbs { get; private set; }

    /// <summary>Contrato que fixou <see cref="OpcaoTributariaCbs"/>.</summary>
    public Guid? ContratoIdOpcaoTributariaCbs { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DeletedAt { get; private set; }

    private Imovel() { }

    public Imovel(Guid tenantId, Guid clienteId, string nome, TipoImovel tipo, Endereco? endereco = null,
        string? numeroIptu = null, string? numeroMatricula = null)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new ArgumentException("Nome é obrigatório.", nameof(nome));

        TenantId = tenantId;
        ClienteId = clienteId;
        Nome = nome;
        Tipo = tipo;
        Endereco = endereco ?? Endereco.Vazio();
        NumeroIptu = numeroIptu;
        NumeroMatricula = numeroMatricula;
    }

    public void Atualizar(string nome, TipoImovel tipo, Endereco? endereco,
        string? numeroIptu, string? numeroMatricula)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new ArgumentException("Nome é obrigatório.", nameof(nome));

        Nome = nome;
        Tipo = tipo;
        if (endereco is not null) Endereco = endereco;
        NumeroIptu = numeroIptu;
        NumeroMatricula = numeroMatricula;
        if (!EhComercial)
        {
            Finalidade = null;
            AreaSetor = null;
        }
        Touch();
    }

    /// <summary>Finalidade e Área (setor) só se aplicam a imóveis não residenciais.</summary>
    public bool EhComercial => Tipo != TipoImovel.Residencial;

    /// <summary>
    /// Define Finalidade e Área (setor) do imóvel comercial (ambos opcionais).
    /// Em imóvel residencial os campos são sempre limpos.
    /// </summary>
    public void DefinirClassificacaoComercial(string? finalidade, string? areaSetor)
    {
        Finalidade = EhComercial ? OpcoesImovelPadrao.Normalizar(finalidade) : null;
        AreaSetor = EhComercial ? OpcoesImovelPadrao.Normalizar(areaSetor) : null;
        Touch();
    }

    /// <summary>Define os parâmetros de cobrança do imóvel (competência, propósito, vencimento e encargos).</summary>
    public void DefinirCobranca(
        string? competenciaInicial,
        PropositoLocacao? propositoLocacao,
        int? diaVencimentoCobranca,
        decimal? despesasCondominiais,
        decimal? valorIptu)
    {
        if (competenciaInicial is not null)
        {
            if (!EhCompetenciaValida(competenciaInicial))
                throw new ArgumentException("Competência inicial deve estar no formato MM/AAAA.", nameof(competenciaInicial));
        }

        if (diaVencimentoCobranca is { } dia && dia is < 1 or > 31)
            throw new ArgumentException("Dia de vencimento da cobrança deve estar entre 1 e 31.", nameof(diaVencimentoCobranca));

        if (despesasCondominiais is { } condo && condo < 0)
            throw new ArgumentException("Despesas condominiais não podem ser negativas.", nameof(despesasCondominiais));

        if (valorIptu is { } iptu && iptu < 0)
            throw new ArgumentException("Valor do IPTU não pode ser negativo.", nameof(valorIptu));

        CompetenciaInicial = competenciaInicial;
        PropositoLocacao = propositoLocacao;
        DiaVencimentoCobranca = diaVencimentoCobranca;
        DespesasCondominiais = despesasCondominiais;
        ValorIptu = valorIptu;
        Touch();
    }

    /// <summary>
    /// Fixa a opção de CBS residencial para o contrato informado (1ª emissão / vigência do contrato).
    /// </summary>
    public void DefinirOpcaoTributariaCbs(OpcaoTributariaCbsResidencial opcao, Guid contratoId)
    {
        if (contratoId == Guid.Empty)
            throw new ArgumentException("Contrato inválido.", nameof(contratoId));
        DefinirOpcaoTributariaCbsCadastro(opcao, contratoId);
    }

    /// <summary>
    /// Grava a opção de CBS do cadastro de cobrança. O contrato pode ser informado depois,
    /// quando o contrato ativo for incluído.
    /// </summary>
    public void DefinirOpcaoTributariaCbsCadastro(OpcaoTributariaCbsResidencial opcao, Guid? contratoId)
    {
        if (!Enum.IsDefined(opcao))
            throw new ArgumentOutOfRangeException(nameof(opcao));
        if (contratoId == Guid.Empty)
            throw new ArgumentException("Contrato inválido.", nameof(contratoId));

        OpcaoTributariaCbs = opcao;
        ContratoIdOpcaoTributariaCbs = contratoId;
        Touch();
    }

    /// <summary>Limpa a opção de CBS (ex.: contrato encerrado/cancelado).</summary>
    public void LimparOpcaoTributariaCbs()
    {
        if (OpcaoTributariaCbs is null && ContratoIdOpcaoTributariaCbs is null)
            return;
        OpcaoTributariaCbs = null;
        ContratoIdOpcaoTributariaCbs = null;
        Touch();
    }

    /// <summary>Inativa o imóvel (ex.: enquadramento em downgrade de plano — CASO 2).</summary>
    public void Inativar()
    {
        Status = StatusAtivoInativo.Inativo;
        Touch();
    }

    public void Ativar()
    {
        Status = StatusAtivoInativo.Ativo;
        Touch();
    }

    /// <summary>Exclusão lógica (soft delete). Só deve ocorrer sem dependentes (§4).</summary>
    public void Remover()
    {
        if (DeletedAt is not null) return;
        DeletedAt = DateTimeOffset.UtcNow;
        Status = StatusAtivoInativo.Inativo;
        Touch();
    }

    private static bool EhCompetenciaValida(string competencia)
    {
        if (competencia.Length != 7 || competencia[2] != '/') return false;
        if (!int.TryParse(competencia.AsSpan(0, 2), out var mes) || mes is < 1 or > 12) return false;
        return int.TryParse(competencia.AsSpan(3, 4), out var ano) && ano is >= 2000 and <= 2100;
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
