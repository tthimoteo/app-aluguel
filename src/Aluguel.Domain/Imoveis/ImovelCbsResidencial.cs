namespace Aluguel.Domain.Imoveis;

/// <summary>Regras de enquadramento residencial para escolha de CBS.</summary>
public static class ImovelCbsResidencial
{
    /// <summary>
    /// Locação residencial: usa <see cref="PropositoLocacao"/> quando informado;
    /// senão, cai no <see cref="TipoImovel.Residencial"/>.
    /// </summary>
    public static bool EhLocacaoResidencial(Imovel imovel)
    {
        ArgumentNullException.ThrowIfNull(imovel);
        return imovel.PropositoLocacao switch
        {
            PropositoLocacao.Residencial => true,
            PropositoLocacao.Comercial => false,
            PropositoLocacao.AdministracaoDeImoveis => false,
            PropositoLocacao.IntermediacaoImobiliaria => false,
            null => imovel.Tipo == TipoImovel.Residencial,
            _ => imovel.Tipo == TipoImovel.Residencial,
        };
    }
}
