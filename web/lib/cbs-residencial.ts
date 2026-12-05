/** Parâmetros padrão de IBS/CBS residencial (espelham Nfse:CbsResidencial no backend). */
export const CBS_RESIDENCIAL_PADRAO = {
  descontoTarifaSocial: 600,
  aliquotaTarifaSocialPercentual: 11.3,
  aliquotaIbsTarifaSocialPercentual: 0.1,
  aliquotaSemTarifaSocialPercentual: 3.65,
  aliquotaIbsSemTarifaSocialPercentual: 0.1,
} as const;

export type OpcaoTributariaCbs = "TarifaSocial" | "SemTarifaSocial";

export type CbsResidencialParametros = {
  descontoTarifaSocial: number;
  aliquotaTarifaSocialPercentual: number;
  aliquotaIbsTarifaSocialPercentual: number;
  aliquotaSemTarifaSocialPercentual: number;
  aliquotaIbsSemTarifaSocialPercentual: number;
};

export type CbsResidencialSimulacao = {
  opcao: OpcaoTributariaCbs;
  valorAluguel: number;
  descontoAplicado: number;
  baseCalculo: number;
  aliquotaCbsPercentual: number;
  aliquotaIbsPercentual: number;
  valorCbs: number;
  valorIbs: number;
  valorTributos: number;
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
    const aliquotaCbsPercentual = parametros.aliquotaTarifaSocialPercentual;
    const aliquotaIbsPercentual = parametros.aliquotaIbsTarifaSocialPercentual;
    const valorCbs = arredondar2((baseCalculo * aliquotaCbsPercentual) / 100);
    const valorIbs = arredondar2((baseCalculo * aliquotaIbsPercentual) / 100);
    return {
      opcao,
      valorAluguel: aluguel,
      descontoAplicado: desconto,
      baseCalculo,
      aliquotaCbsPercentual,
      aliquotaIbsPercentual,
      valorCbs,
      valorIbs,
      valorTributos: arredondar2(valorCbs + valorIbs),
    };
  }
  const baseCalculo = arredondar2(aluguel);
  const aliquotaCbsPercentual = parametros.aliquotaSemTarifaSocialPercentual;
  const aliquotaIbsPercentual = parametros.aliquotaIbsSemTarifaSocialPercentual;
  const valorCbs = arredondar2((baseCalculo * aliquotaCbsPercentual) / 100);
  const valorIbs = arredondar2((baseCalculo * aliquotaIbsPercentual) / 100);
  return {
    opcao,
    valorAluguel: aluguel,
    descontoAplicado: 0,
    baseCalculo,
    aliquotaCbsPercentual,
    aliquotaIbsPercentual,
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
