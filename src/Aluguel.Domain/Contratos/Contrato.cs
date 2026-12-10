using Aluguel.Domain.Common;
using EnumsTipoSemana = Aluguel.Domain.Contratos.TipoSemanaCobranca;

namespace Aluguel.Domain.Contratos;

/// <summary>Contrato de aluguel entre imóvel e inquilino (§9). Apenas 1 ativo por imóvel (CASO 3).</summary>
public class Contrato : AggregateRoot, ITenantOwned, IAuditable
{
    public Guid TenantId { get; private set; }
    public Guid ClienteId { get; private set; }
    public Guid ImovelId { get; private set; }
    public Guid InquilinoId { get; private set; }
    public string NumeroContrato { get; private set; } = default!;
    public StatusContrato Status { get; private set; } = StatusContrato.Ativo;
    public DateOnly DataInicio { get; private set; }
    public DateOnly? DataFimPrevista { get; private set; }
    public int DiaVencimento { get; private set; }
    public decimal ValorAluguel { get; private set; }
    public decimal? JurosAtrasoPct { get; private set; }
    public decimal? MultaAtrasoPct { get; private set; }
    public string? AnexoPath { get; private set; }   // bucket 'contracts'

    /// <summary>Mensal (competência MM/AAAA) ou Semanal (competência Sww/AAAA).</summary>
    public PeriodicidadeCobranca PeriodicidadeCobranca { get; private set; } = PeriodicidadeCobranca.Mensal;

    /// <summary>
    /// Quando a cobrança é semanal: semana útil (vencimento sexta) ou completa (sábado).
    /// Nulo na cobrança mensal.
    /// </summary>
    public TipoSemanaCobranca? TipoSemanaCobranca { get; private set; }

    /// <summary>
    /// Quando true, o sistema gera a cobrança automaticamente:
    /// mensal no 1º dia útil; semanal toda segunda-feira.
    /// </summary>
    public bool CobrancaAutomatica { get; private set; }

    /// <summary>Taxa administrativa adicional ao aluguel (mesmo tratamento do condomínio).</summary>
    public decimal? TaxaAdministrativa { get; private set; }

    /// <summary>
    /// Se true, a cobrança (manual ou automática) emite NFS-e.
    /// O recibo de pagamento é sempre gerado ao marcar pagamento; com NFS-e emitida, ambos os PDFs ficam disponíveis.
    /// </summary>
    public bool EmiteNfse { get; private set; } = true;

    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;

    private Contrato() { }

    public Contrato(Guid tenantId, Guid clienteId, Guid imovelId, Guid inquilinoId, string numeroContrato,
        DateOnly dataInicio, int diaVencimento, decimal valorAluguel, DateOnly? dataFimPrevista = null,
        decimal? jurosAtrasoPct = null, decimal? multaAtrasoPct = null,
        PeriodicidadeCobranca periodicidadeCobranca = PeriodicidadeCobranca.Mensal,
        bool cobrancaAutomatica = false, decimal? taxaAdministrativa = null, bool emiteNfse = true,
        EnumsTipoSemana? tipoSemanaCobranca = null)
    {
        if (string.IsNullOrWhiteSpace(numeroContrato))
            throw new ArgumentException("Número do contrato é obrigatório.", nameof(numeroContrato));
        ValidarRegras(diaVencimento, valorAluguel, dataInicio, dataFimPrevista, taxaAdministrativa,
            periodicidadeCobranca, tipoSemanaCobranca);

        TenantId = tenantId;
        ClienteId = clienteId;
        ImovelId = imovelId;
        InquilinoId = inquilinoId;
        NumeroContrato = numeroContrato;
        DataInicio = dataInicio;
        DiaVencimento = NormalizarDiaVencimento(diaVencimento, periodicidadeCobranca);
        ValorAluguel = valorAluguel;
        DataFimPrevista = dataFimPrevista;
        JurosAtrasoPct = jurosAtrasoPct;
        MultaAtrasoPct = multaAtrasoPct;
        PeriodicidadeCobranca = periodicidadeCobranca;
        TipoSemanaCobranca = NormalizarTipoSemana(periodicidadeCobranca, tipoSemanaCobranca);
        CobrancaAutomatica = cobrancaAutomatica;
        TaxaAdministrativa = taxaAdministrativa;
        EmiteNfse = emiteNfse;
    }

    /// <summary>Atualiza cláusulas do contrato. Permitido apenas enquanto Ativo.</summary>
    public void Atualizar(DateOnly? dataFimPrevista, int diaVencimento, decimal valorAluguel,
        decimal? jurosAtrasoPct, decimal? multaAtrasoPct, string? anexoPath,
        PeriodicidadeCobranca periodicidadeCobranca, bool cobrancaAutomatica,
        decimal? taxaAdministrativa, bool emiteNfse, EnumsTipoSemana? tipoSemanaCobranca = null)
    {
        if (Status != StatusContrato.Ativo)
            throw new InvalidOperationException("Somente contratos ativos podem ser alterados.");
        ValidarRegras(diaVencimento, valorAluguel, DataInicio, dataFimPrevista, taxaAdministrativa,
            periodicidadeCobranca, tipoSemanaCobranca);

        DataFimPrevista = dataFimPrevista;
        DiaVencimento = NormalizarDiaVencimento(diaVencimento, periodicidadeCobranca);
        ValorAluguel = valorAluguel;
        JurosAtrasoPct = jurosAtrasoPct;
        MultaAtrasoPct = multaAtrasoPct;
        PeriodicidadeCobranca = periodicidadeCobranca;
        TipoSemanaCobranca = NormalizarTipoSemana(periodicidadeCobranca, tipoSemanaCobranca);
        CobrancaAutomatica = cobrancaAutomatica;
        TaxaAdministrativa = taxaAdministrativa;
        EmiteNfse = emiteNfse;
        if (anexoPath is not null)
            AnexoPath = string.IsNullOrWhiteSpace(anexoPath) ? null : anexoPath.Trim();
        Touch();
    }

    /// <summary>Define o caminho do PDF do contrato no storage (bucket <c>contracts</c>). Somente Ativo.</summary>
    public void DefinirAnexo(string anexoPath)
    {
        if (Status != StatusContrato.Ativo)
            throw new InvalidOperationException("Somente contratos ativos podem receber anexo.");
        if (string.IsNullOrWhiteSpace(anexoPath))
            throw new ArgumentException("Caminho do anexo é obrigatório.", nameof(anexoPath));
        AnexoPath = anexoPath.Trim();
        Touch();
    }

    /// <summary>Encerra o contrato (fim natural). Libera o imóvel (CASO 3).</summary>
    public void Encerrar()
    {
        if (Status != StatusContrato.Ativo)
            throw new InvalidOperationException("Somente contratos ativos podem ser encerrados.");
        Status = StatusContrato.Encerrado;
        Touch();
    }

    /// <summary>Cancela o contrato. Libera o imóvel (CASO 3).</summary>
    public void Cancelar()
    {
        if (Status != StatusContrato.Ativo)
            throw new InvalidOperationException("Somente contratos ativos podem ser cancelados.");
        Status = StatusContrato.Cancelado;
        Touch();
    }

    private static void ValidarRegras(int diaVencimento, decimal valorAluguel, DateOnly dataInicio,
        DateOnly? dataFimPrevista, decimal? taxaAdministrativa, PeriodicidadeCobranca periodicidade,
        EnumsTipoSemana? tipoSemana)
    {
        if (periodicidade is not (PeriodicidadeCobranca.Mensal or PeriodicidadeCobranca.Semanal))
            throw new ArgumentException("Periodicidade de cobrança inválida.", nameof(periodicidade));
        if (periodicidade == PeriodicidadeCobranca.Mensal && diaVencimento is < 1 or > 31)
            throw new ArgumentException("Dia de vencimento deve estar entre 1 e 31.", nameof(diaVencimento));
        if (periodicidade == PeriodicidadeCobranca.Semanal)
        {
            var tipo = tipoSemana ?? EnumsTipoSemana.SemanaUtil;
            if (tipo is not (EnumsTipoSemana.SemanaUtil or EnumsTipoSemana.SemanaCompleta))
                throw new ArgumentException("Tipo de semana inválido.", nameof(tipoSemana));
        }
        if (valorAluguel <= 0)
            throw new ArgumentException("Valor do aluguel deve ser positivo.", nameof(valorAluguel));
        if (taxaAdministrativa is < 0)
            throw new ArgumentException("Taxa administrativa não pode ser negativa.", nameof(taxaAdministrativa));
        if (dataFimPrevista is { } fim && fim < dataInicio)
            throw new ArgumentException("Data fim prevista não pode ser anterior à data de início.", nameof(dataFimPrevista));
    }

    private static int NormalizarDiaVencimento(int diaVencimento, PeriodicidadeCobranca periodicidade) =>
        periodicidade == PeriodicidadeCobranca.Semanal
            ? (diaVencimento is >= 1 and <= 31 ? diaVencimento : 1)
            : diaVencimento;

    private static EnumsTipoSemana? NormalizarTipoSemana(
        PeriodicidadeCobranca periodicidade, EnumsTipoSemana? tipoSemana) =>
        periodicidade == PeriodicidadeCobranca.Semanal
            ? tipoSemana ?? EnumsTipoSemana.SemanaUtil
            : null;

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
