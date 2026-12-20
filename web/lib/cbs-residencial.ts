/** Parâmetros padrão da regra única de IBS/CBS residencial. */
export const CBS_RESIDENCIAL_PADRAO = {
  descontoTarifaSocial: 651,
  aliquotaCbsOriginalPercentual: 10.4,
  aliquotaIbsOriginalPercentual: 0.1,
  percentualReducaoAliquota: 70,
  aliquotaCbsEfetivaPercentual: 3.12,
  aliquotaIbsEfetivaPercentual: 0.03,
} as const;

export type CbsResidencialParametros = {
  descontoTarifaSocial: number;
  aliquotaCbsOriginalPercentual: number;
  aliquotaIbsOriginalPercentual: number;
  percentualReducaoAliquota: number;
  aliquotaCbsEfetivaPercentual: number;
  aliquotaIbsEfetivaPercentual: number;
};

export type CbsResidencialSimulacao = {
  valorAluguel: number;
  descontoAplicado: number;
  baseCalculo: number;
  aliquotaCbsOriginalPercentual: number;
  aliquotaIbsOriginalPercentual: number;
  percentualReducaoAliquota: number;
  aliquotaCbsEfetivaPercentual: number;
  aliquotaIbsEfetivaPercentual: number;
  valorCbs: number;
  valorIbs: number;
  valorTributos: number;
};

function arredondar2(n: number): number {
  return Math.round((n + Number.EPSILON) * 100) / 100;
}

function arredondar4(n: number): number {
  return Math.round((n + Number.EPSILON) * 10000) / 10000;
}

export function simularCbsResidencial(
  valorAluguel: number,
  parametros: CbsResidencialParametros = CBS_RESIDENCIAL_PADRAO,
): CbsResidencialSimulacao {
  const aluguel = Number.isFinite(valorAluguel) && valorAluguel > 0 ? valorAluguel : 0;
  const desconto = Math.min(Math.max(0, parametros.descontoTarifaSocial), aluguel);
  const baseCalculo = arredondar2(aluguel - desconto);
  const fator = 1 - Math.min(100, Math.max(0, parametros.percentualReducaoAliquota)) / 100;
  const aliquotaCbsEfetivaPercentual = arredondar4(parametros.aliquotaCbsOriginalPercentual * fator);
  const aliquotaIbsEfetivaPercentual = arredondar4(parametros.aliquotaIbsOriginalPercentual * fator);
  const valorCbs = arredondar2((baseCalculo * aliquotaCbsEfetivaPercentual) / 100);
  const valorIbs = arredondar2((baseCalculo * aliquotaIbsEfetivaPercentual) / 100);
  return {
    valorAluguel: aluguel,
    descontoAplicado: desconto,
    baseCalculo,
    aliquotaCbsOriginalPercentual: parametros.aliquotaCbsOriginalPercentual,
    aliquotaIbsOriginalPercentual: parametros.aliquotaIbsOriginalPercentual,
    percentualReducaoAliquota: parametros.percentualReducaoAliquota,
    aliquotaCbsEfetivaPercentual,
    aliquotaIbsEfetivaPercentual,
    valorCbs,
    valorIbs,
    valorTributos: arredondar2(valorCbs + valorIbs),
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
