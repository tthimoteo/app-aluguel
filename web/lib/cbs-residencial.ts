/** Parâmetros padrão de CBS residencial (espelham Nfse:CbsResidencial no backend). */
export const CBS_RESIDENCIAL_PADRAO = {
  descontoTarifaSocial: 600,
  aliquotaTarifaSocialPercentual: 11.3,
  aliquotaSemTarifaSocialPercentual: 3.65,
} as const;

export type OpcaoTributariaCbs = "TarifaSocial" | "SemTarifaSocial";

export type CbsResidencialParametros = {
  descontoTarifaSocial: number;
  aliquotaTarifaSocialPercentual: number;
  aliquotaSemTarifaSocialPercentual: number;
};

export type CbsResidencialSimulacao = {
  opcao: OpcaoTributariaCbs;
  valorAluguel: number;
  descontoAplicado: number;
  baseCalculo: number;
  aliquotaPercentual: number;
  valorCbs: number;
};

function arredondar2(n: number): number {
  return Math.round((n + Number.EPSILON) * 100) / 100;
}

export function simularCbsResidencial(
  valorAluguel: number,
  opcao: OpcaoTributariaCbs,
  parametros: CbsResidencialParametros = CBS_RESIDENCIAL_PADRAO,
): CbsResidencialSimulacao {
  const aluguel = Number.isFinite(valorAluguel) && valorAluguel > 0 ? valorAluguel : 0;
  if (opcao === "TarifaSocial") {
    const desconto = Math.min(Math.max(0, parametros.descontoTarifaSocial), aluguel);
    const baseCalculo = arredondar2(aluguel - desconto);
    const aliquotaPercentual = parametros.aliquotaTarifaSocialPercentual;
    return {
      opcao,
      valorAluguel: aluguel,
      descontoAplicado: desconto,
      baseCalculo,
      aliquotaPercentual,
      valorCbs: arredondar2((baseCalculo * aliquotaPercentual) / 100),
    };
  }
  const baseCalculo = arredondar2(aluguel);
  const aliquotaPercentual = parametros.aliquotaSemTarifaSocialPercentual;
  return {
    opcao,
    valorAluguel: aluguel,
    descontoAplicado: 0,
    baseCalculo,
    aliquotaPercentual,
    valorCbs: arredondar2((baseCalculo * aliquotaPercentual) / 100),
  };
}

export function ehLocacaoResidencial(tipo: string | null | undefined, proposito: string | null | undefined): boolean {
  if (proposito === "Residencial") return true;
  if (
    proposito === "Comercial" ||
    proposito === "AdministracaoDeImoveis" ||
    proposito === "IntermediacaoImobiliaria"
  ) {
    return false;
  }
  return tipo === "Residencial";
}
