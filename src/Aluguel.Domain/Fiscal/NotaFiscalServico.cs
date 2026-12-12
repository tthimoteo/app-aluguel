using Aluguel.Domain.Common;

namespace Aluguel.Domain.Fiscal;

/// <summary>Faturamento / NFS-e de uma competência (§11). 1 não-cancelada por competência (CASO 6/7/8).</summary>
public class NotaFiscalServico : AggregateRoot, ITenantOwned, IAuditable
{
    public Guid TenantId { get; private set; }
    public Guid ClienteId { get; private set; }
    public Guid ImovelId { get; private set; }
    public Guid? ContratoId { get; private set; }
    public Guid? InquilinoId { get; private set; }
    public string Competencia { get; private set; } = default!;   // "MM/AAAA"
    public long? Numero { get; private set; }
    public string? Serie { get; private set; }
    public string? ChaveAcesso { get; private set; }
    public StatusNfse Status { get; private set; } = StatusNfse.Rascunho;
    public decimal ValorServico { get; private set; }
    /// <summary>Parcela de aluguel dentro do valor do serviço (relatórios / DRE).</summary>
    public decimal ValorAluguel { get; private set; }
    /// <summary>IPTU repassado na cobrança (pass-through).</summary>
    public decimal ValorIptu { get; private set; }
    /// <summary>Condomínio repassado na cobrança (pass-through).</summary>
    public decimal ValorCondominio { get; private set; }
    public decimal Desconto { get; private set; }
    public decimal Multa { get; private set; }
    public decimal Juros { get; private set; }
    public decimal ValorFaturado { get; private set; }

    /// <summary>Opção de CBS residencial aplicada nesta emissão (quando houver).</summary>
    public OpcaoTributariaCbsResidencial? OpcaoTributariaCbs { get; private set; }
    /// <summary>Base de cálculo de IBS/CBS (aluguel − desconto social, se aplicável).</summary>
    public decimal? ValorBaseCbs { get; private set; }
    /// <summary>Alíquota CBS percentual aplicada.</summary>
    public decimal? AliquotaCbsPercentual { get; private set; }
    /// <summary>Alíquota IBS percentual aplicada.</summary>
    public decimal? AliquotaIbsPercentual { get; private set; }
    /// <summary>Valor calculado de CBS, discriminado na NFS-e e fora do valor faturado.</summary>
    public decimal? ValorCbs { get; private set; }
    /// <summary>Valor calculado de IBS, discriminado na NFS-e e fora do valor faturado.</summary>
    public decimal? ValorIbs { get; private set; }
    public DateTimeOffset? DataEmissao { get; private set; }
    public Guid? UsuarioEmissorId { get; private set; }
    public DateTimeOffset? SolicitadoEm { get; private set; }
    public string? MotivoRejeicao { get; private set; }
    public string? MotivoCancelamento { get; private set; }
    public string? ProtocoloCancelamento { get; private set; }
    public DateTimeOffset? DataCancelamento { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;

    private readonly List<DocumentoFiscal> _documentos = new();
    public IReadOnlyCollection<DocumentoFiscal> Documentos => _documentos.AsReadOnly();

    private NotaFiscalServico() { }

    public NotaFiscalServico(Guid tenantId, Guid clienteId, Guid imovelId, string competencia,
        decimal valorServico, Guid? contratoId = null, Guid? inquilinoId = null,
        decimal desconto = 0, decimal multa = 0, decimal juros = 0,
        decimal? valorAluguel = null, decimal? valorIptu = null, decimal? valorCondominio = null)
    {
        TenantId = tenantId;
        ClienteId = clienteId;
        ImovelId = imovelId;
        Competencia = competencia;
        ValorServico = valorServico;
        ContratoId = contratoId;
        InquilinoId = inquilinoId;
        Desconto = desconto;
        Multa = multa;
        Juros = juros;
        ValorFaturado = valorServico - desconto + multa + juros;

        var aluguel = valorAluguel ?? valorServico;
        var iptu = valorIptu ?? 0m;
        var condo = valorCondominio ?? 0m;
        if (aluguel < 0 || iptu < 0 || condo < 0)
            throw new ArgumentException("Parcelas da cobrança não podem ser negativas.");
        ValorAluguel = aluguel;
        ValorIptu = iptu;
        ValorCondominio = condo;
    }

    public void MarcarEmitida(long numero, string serie, string chaveAcesso, Guid usuarioEmissorId,
        DateTimeOffset emitidaEm)
    {
        Numero = numero;
        Serie = serie;
        ChaveAcesso = chaveAcesso;
        UsuarioEmissorId = usuarioEmissorId;
        DataEmissao = emitidaEm;
        SolicitadoEm = emitidaEm;
        Status = StatusNfse.Emitida;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Registra IBS/CBS residencial. O valor faturado permanece o total da NFS-e
    /// (serviço − desconto + multa + juros), sem somar CBS e IBS.
    /// </summary>
    public void DefinirCalculoCbsResidencial(CbsResidencialResultado calculo)
    {
        ArgumentNullException.ThrowIfNull(calculo);
        OpcaoTributariaCbs = calculo.Opcao;
        ValorBaseCbs = calculo.BaseCalculo;
        AliquotaCbsPercentual = calculo.AliquotaCbsPercentual;
        AliquotaIbsPercentual = calculo.AliquotaIbsPercentual;
        ValorCbs = calculo.ValorCbs;
        ValorIbs = calculo.ValorIbs;
        ValorFaturado = ValorServico - Desconto + Multa + Juros;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Registra cancelamento fiscal (UC006) — motivo, protocolo e data.</summary>
    public void MarcarCancelada(string motivo, string? protocolo, DateTimeOffset canceladaEm)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            throw new ArgumentException("Motivo do cancelamento é obrigatório.", nameof(motivo));
        if (Status == StatusNfse.Cancelada)
            return;
        if (Status is not (StatusNfse.Emitida or StatusNfse.CancelamentoSolicitado))
            throw new InvalidOperationException(
                $"NFS-e em status {Status} não pode ser cancelada.");

        MotivoCancelamento = motivo.Trim();
        ProtocoloCancelamento = string.IsNullOrWhiteSpace(protocolo) ? null : protocolo.Trim();
        DataCancelamento = canceladaEm;
        Status = StatusNfse.Cancelada;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void AnexarDocumento(DocumentoFiscal documento)
    {
        ArgumentNullException.ThrowIfNull(documento);
        _documentos.Add(documento);
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
