using System.Globalization;
using Aluguel.Application.Abstractions;
using Aluguel.Application.Cobrancas.ListarCobrancas;
using MediatR;

namespace Aluguel.Application.Cobrancas.GerarListagemCobrancasPdf;

public sealed record GerarListagemCobrancasPdfQuery(
    Guid? ClienteId,
    Guid? ImovelId,
    bool? Pago,
    DateOnly? DataInicio,
    DateOnly? DataFim) : IRequest<byte[]>;

public sealed class GerarListagemCobrancasPdfQueryHandler(
    ISender sender,
    IListagemCobrancasPdfGenerator pdf)
    : IRequestHandler<GerarListagemCobrancasPdfQuery, byte[]>
{
    private const int Pagina = 100;
    private const int Limite = 2000;

    public async Task<byte[]> Handle(GerarListagemCobrancasPdfQuery request, CancellationToken cancellationToken)
    {
        var itens = new List<CobrancaListItemDto>();
        var total = 0;
        var skip = 0;

        while (itens.Count < Limite)
        {
            var pagina = await sender.Send(
                new ListarCobrancasQuery(
                    request.ClienteId,
                    request.ImovelId,
                    null,
                    skip,
                    Pagina,
                    request.Pago,
                    request.DataInicio,
                    request.DataFim),
                cancellationToken);

            total = pagina.Total;
            if (pagina.Itens.Count == 0)
                break;

            itens.AddRange(pagina.Itens.Take(Limite - itens.Count));
            skip += pagina.Itens.Count;
            if (skip >= total)
                break;
        }

        var cultura = CultureInfo.GetCultureInfo("pt-BR");
        var linhas = itens.Select(c => new ListagemCobrancaPdfItem(
            string.IsNullOrWhiteSpace(c.ImovelNome) ? "—" : c.ImovelNome,
            string.IsNullOrWhiteSpace(c.InquilinoNome) ? "—" : c.InquilinoNome,
            string.IsNullOrWhiteSpace(c.Competencia) ? "—" : c.Competencia,
            c.TemPagamento ? "Pago" : "Pendente",
            c.ValorFaturado.ToString("C", cultura))).ToList();

        return pdf.Gerar(new ListagemCobrancasPdf(Resumo(request, itens), total, linhas));
    }

    private static string Resumo(GerarListagemCobrancasPdfQuery request, IReadOnlyList<CobrancaListItemDto> itens)
    {
        var partes = new List<string>();
        if (request.ClienteId is { } clienteId)
        {
            var nome = itens.FirstOrDefault(i => i.ClienteId == clienteId)?.ClienteNome;
            partes.Add(string.IsNullOrWhiteSpace(nome) ? "Cliente filtrado" : $"Cliente: {nome}");
        }
        else
        {
            partes.Add("Cliente: todos");
        }

        partes.Add(request.Pago switch
        {
            true => "Situação: pagos",
            false => "Situação: pendentes",
            _ => "Situação: todos",
        });

        if (request.ImovelId is { } imovelId)
        {
            var nome = itens.FirstOrDefault(i => i.ImovelId == imovelId)?.ImovelNome;
            partes.Add(string.IsNullOrWhiteSpace(nome) ? "Imóvel filtrado" : $"Imóvel: {nome}");
        }
        else
        {
            partes.Add("Imóvel: todos");
        }

        partes.Add(Periodo(request.DataInicio, request.DataFim));
        return string.Join(" · ", partes);
    }

    private static string Periodo(DateOnly? inicio, DateOnly? fim)
    {
        if (inicio is null && fim is null)
            return "Período de cobrança: todos";
        if (inicio is { } de && fim is { } ate)
            return $"Período de cobrança: {de:dd/MM/yyyy} a {ate:dd/MM/yyyy}";
        if (inicio is { } soDe)
            return $"Período de cobrança: a partir de {soDe:dd/MM/yyyy}";
        return $"Período de cobrança: até {fim:dd/MM/yyyy}";
    }
}
