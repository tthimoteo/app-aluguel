using Aluguel.Domain.Fiscal;
using FluentAssertions;
using Xunit;

namespace Aluguel.Domain.UnitTests;

public class DocumentoFiscalIdentificacaoTests
{
    [Fact]
    public void Resolver_pj_com_cnpj_14_digitos()
    {
        var (pj, doc) = DocumentoFiscalIdentificacao.Resolver(true, "15.809.930/0001-68");
        pj.Should().BeTrue();
        doc.Should().Be("15809930000168");
    }

    [Fact]
    public void Resolver_pf_com_cpf_11_digitos()
    {
        var (pj, doc) = DocumentoFiscalIdentificacao.Resolver(false, "289.589.738-70");
        pj.Should().BeFalse();
        doc.Should().Be("28958973870");
    }

    [Fact]
    public void Resolver_pj_com_documento_cpf_lanca_erro_claro()
    {
        var act = () => DocumentoFiscalIdentificacao.Resolver(true, "28958973870", "tomador (inquilino)");
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*pessoa jurídica*11 dígitos*");
    }

    [Fact]
    public void Resolver_pf_com_documento_cnpj_lanca_erro_claro()
    {
        var act = () => DocumentoFiscalIdentificacao.Resolver(false, "15809930000168", "tomador (inquilino)");
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*pessoa física*14 dígitos*");
    }
}
