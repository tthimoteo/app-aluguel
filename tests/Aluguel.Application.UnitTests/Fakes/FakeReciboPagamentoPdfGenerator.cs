using System.Text;
using Aluguel.Application.Abstractions;

namespace Aluguel.Application.UnitTests.Fakes;

public sealed class FakeReciboPagamentoPdfGenerator : IReciboPagamentoPdfGenerator
{
    public List<ReciboPagamentoModelo> Gerados { get; } = [];

    public byte[] Gerar(ReciboPagamentoModelo modelo)
    {
        Gerados.Add(modelo);
        return Encoding.UTF8.GetBytes("%PDF-1.4\n% recibo-teste\n");
    }
}
