using Aluguel.Domain.Clientes;

namespace Aluguel.Domain.Assinaturas;

/// <summary>Nível de acesso do cliente à aplicação com base no status operacional e na assinatura.</summary>
public enum NivelAcessoAssinatura
{
    /// <summary>Uso normal da aplicação.</summary>
    Pleno = 1,
    /// <summary>Login permitido; apenas Minha Conta / Pagamentos / Auth (CASO 5).</summary>
    RestritoPagamento = 2,
    /// <summary>Login negado (cliente inativo/bloqueado).</summary>
    Negado = 3,
}

/// <summary>
/// Regras de acesso: Trial (7 dias), planos pagos (PIX + tolerância de 7 dias após o vencimento),
/// Pro e demais sob controle operacional do Administrador (Ativo/Inativo/Bloqueado).
/// </summary>
public static class PoliticaAcessoAssinatura
{
    public static readonly TimeSpan ToleranciaInadimplencia = TimeSpan.FromDays(7);

    public static NivelAcessoAssinatura Avaliar(
        StatusCliente statusCliente,
        string? planoCodigo,
        Assinatura? assinatura,
        DateTimeOffset agora)
    {
        if (statusCliente is StatusCliente.Inativo or StatusCliente.Bloqueado)
            return NivelAcessoAssinatura.Negado;

        // Pro: sem ciclo PIX — o Administrador controla via status do cliente.
        if (LimitesEfetivosDoPlano.EhPro(planoCodigo))
            return NivelAcessoAssinatura.Pleno;

        if (assinatura is null)
        {
            // Trial sem assinatura: sem janela de 7 dias — restringe até contratar.
            if (string.Equals(planoCodigo, PlanoCodigo.Trial, StringComparison.OrdinalIgnoreCase))
                return NivelAcessoAssinatura.RestritoPagamento;
            // Plano pago sem ciclo de assinatura: alocação administrativa (Ativo) libera o acesso.
            return NivelAcessoAssinatura.Pleno;
        }

        return assinatura.Status switch
        {
            StatusAssinatura.Ativa => NivelAcessoAssinatura.Pleno,
            StatusAssinatura.Trial => TrialValido(assinatura, agora)
                ? NivelAcessoAssinatura.Pleno
                : NivelAcessoAssinatura.RestritoPagamento,
            StatusAssinatura.PendentePagamento => DentroDaToleranciaAposVencimento(assinatura, agora)
                ? NivelAcessoAssinatura.Pleno
                : NivelAcessoAssinatura.RestritoPagamento,
            StatusAssinatura.Suspensa => NivelAcessoAssinatura.RestritoPagamento,
            StatusAssinatura.Cancelada => NivelAcessoAssinatura.RestritoPagamento,
            _ => NivelAcessoAssinatura.Negado,
        };
    }

    public static bool TrialValido(Assinatura assinatura, DateTimeOffset agora) =>
        assinatura.Status == StatusAssinatura.Trial
        && (assinatura.DataFimTrial is null || agora < assinatura.DataFimTrial);

    /// <summary>
    /// Data a partir da qual corre a tolerância de 7 dias: vencimento do ciclo
    /// (<see cref="Assinatura.ProximaCobranca"/> / <see cref="Assinatura.FimCicloPago"/>),
    /// com fallback para <see cref="Assinatura.InicioTolerancia"/>.
    /// </summary>
    public static DateTimeOffset VencimentoParaTolerancia(Assinatura assinatura) =>
        assinatura.ProximaCobranca
        ?? assinatura.FimCicloPago
        ?? assinatura.InicioTolerancia
        ?? assinatura.UpdatedAt;

    /// <summary>
    /// Planos pagos: acesso pleno até vencimento + 7 dias sem pagamento.
    /// </summary>
    public static bool DentroDaToleranciaAposVencimento(Assinatura assinatura, DateTimeOffset agora)
    {
        if (assinatura.Status != StatusAssinatura.PendentePagamento)
            return false;
        var vencimento = VencimentoParaTolerancia(assinatura);
        return agora <= vencimento.Add(ToleranciaInadimplencia);
    }

    /// <summary>Compat: alias da tolerância pós-vencimento.</summary>
    public static bool DentroDaTolerancia(Assinatura assinatura, DateTimeOffset agora) =>
        DentroDaToleranciaAposVencimento(assinatura, agora);

    public static bool EhPlanoPagoCatalogo(string? codigo) =>
        string.Equals(codigo, PlanoCodigo.Basico, StringComparison.OrdinalIgnoreCase)
        || string.Equals(codigo, PlanoCodigo.Intermediario, StringComparison.OrdinalIgnoreCase)
        || string.Equals(codigo, PlanoCodigo.Avancado, StringComparison.OrdinalIgnoreCase);

    public static string Mensagem(NivelAcessoAssinatura nivel, Assinatura? assinatura) => nivel switch
    {
        NivelAcessoAssinatura.Negado =>
            "Cliente inativo ou bloqueado. Entre em contato com o administrador.",
        NivelAcessoAssinatura.RestritoPagamento when assinatura?.Status == StatusAssinatura.Trial =>
            "Período de testes de 7 dias encerrado. Contrate um plano para continuar.",
        NivelAcessoAssinatura.RestritoPagamento when assinatura?.Status == StatusAssinatura.Suspensa =>
            "Assinatura suspensa — a tolerância de 7 dias após o vencimento encerrou. Regularize o pagamento.",
        NivelAcessoAssinatura.RestritoPagamento when assinatura?.Status == StatusAssinatura.PendentePagamento =>
            "Pagamento do plano pendente. Há até 7 dias após o vencimento para regularizar via PIX.",
        NivelAcessoAssinatura.RestritoPagamento =>
            "Acesso restrito: regularize a assinatura ou o pagamento do plano em Minha Conta.",
        _ => string.Empty,
    };
}
