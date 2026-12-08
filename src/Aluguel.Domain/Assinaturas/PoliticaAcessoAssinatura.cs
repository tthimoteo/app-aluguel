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
/// Regras de acesso: Trial (7 dias), planos pagos (PIX/identificação de pagamento),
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
            // Quando existir assinatura, o status/PIX passa a mandar.
            return NivelAcessoAssinatura.Pleno;
        }

        return assinatura.Status switch
        {
            StatusAssinatura.Ativa => NivelAcessoAssinatura.Pleno,
            StatusAssinatura.Trial => TrialValido(assinatura, agora)
                ? NivelAcessoAssinatura.Pleno
                : NivelAcessoAssinatura.RestritoPagamento,
            StatusAssinatura.PendentePagamento => DentroDaTolerancia(assinatura, agora)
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

    public static bool DentroDaTolerancia(Assinatura assinatura, DateTimeOffset agora)
    {
        if (assinatura.Status != StatusAssinatura.PendentePagamento)
            return false;
        var inicio = assinatura.InicioTolerancia ?? assinatura.UpdatedAt;
        return agora - inicio <= ToleranciaInadimplencia;
    }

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
            "Assinatura suspensa — regularize o pagamento para recuperar o acesso.",
        NivelAcessoAssinatura.RestritoPagamento when assinatura?.Status == StatusAssinatura.PendentePagamento =>
            "Pagamento do plano pendente. Regularize via PIX em Minha Conta.",
        NivelAcessoAssinatura.RestritoPagamento =>
            "Acesso restrito: regularize a assinatura ou o pagamento do plano em Minha Conta.",
        _ => string.Empty,
    };
}
