namespace Aluguel.Application.Abstractions;

public sealed record ListagemCobrancaPdfItem(
    string ImovelNome,
    string InquilinoNome,
    string Competencia,
    string Pagamento,
    string ValorTotal);

public sealed record ListagemCobrancasPdf(
    string ResumoFiltros,
    int Total,
    IReadOnlyList<ListagemCobrancaPdfItem> Itens);

public interface IListagemCobrancasPdfGenerator
{
    byte[] Gerar(ListagemCobrancasPdf listagem);
}
