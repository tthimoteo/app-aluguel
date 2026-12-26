/** Parâmetros padrão da regra de IBS/CBS residencial (longo e curto prazo). */
export const CBS_RESIDENCIAL_PADRAO = {
  descontoTarifaSocial: 651,
  aliquotaCbsOriginalPercentual: 10.4,
  aliquotaIbsOriginalPercentual: 0.1,
  percentualReducaoAliquota: 70,
  percentualReducaoAliquotaCurtoPrazo: 40,
  diasLimiteCurtoPrazo: 90,
  aliquotaCbsEfetivaPercentual: 3.12,
  aliquotaIbsEfetivaPercentual: 0.03,
  aliquotaCbsEfetivaCurtoPrazoPercentual: 6.24,
  aliquotaIbsEfetivaCurtoPrazoPercentual: 0.06,
} as const;

export type CbsResidencialParametros = {
  descontoTarifaSocial: number;
  aliquotaCbsOriginalPercentual: number;
  aliquotaIbsOriginalPercentual: number;
  percentualReducaoAliquota: number;
  percentualReducaoAliquotaCurtoPrazo: number;
  diasLimiteCurtoPrazo: number;
  aliquotaCbsEfetivaPercentual: number;
  aliquotaIbsEfetivaPercentual: number;
  aliquotaCbsEfetivaCurtoPrazoPercentual: number;
  aliquotaIbsEfetivaCurtoPrazoPercentual: number;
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
  contratoCurtoPrazo: boolean;
};

function arredondar2(n: number): number {
  return Math.round((n + Number.EPSILON) * 100) / 100;
}

function arredondar4(n: number): number {
  return Math.round((n + Number.EPSILON) * 10000) / 10000;
}

/** Diferença em dias (fim − início). Sem fim → null (prazo indeterminado). */
export function duracaoContratoEmDias(
  dataInicio: string | null | undefined,
  dataFim: string | null | undefined,
): number | null {
  if (!dataInicio || !dataFim) return null;
  const inicio = Date.parse(`${dataInicio}T00:00:00Z`);
  const fim = Date.parse(`${dataFim}T00:00:00Z`);
  if (!Number.isFinite(inicio) || !Number.isFinite(fim)) return null;
  return Math.round((fim - inicio) / 86_400_000);
}

export function ehContratoCurtoPrazo(
  dataInicio: string | null | undefined,
  dataFim: string | null | undefined,
  diasLimite: number = CBS_RESIDENCIAL_PADRAO.diasLimiteCurtoPrazo,
): boolean {
  const dias = duracaoContratoEmDias(dataInicio, dataFim);
  return dias !== null && dias < diasLimite;
}

export function resolverPercentualReducao(
  dataInicio: string | null | undefined,
  dataFim: string | null | undefined,
  parametros: CbsResidencialParametros = CBS_RESIDENCIAL_PADRAO,
): number {
  return ehContratoCurtoPrazo(dataInicio, dataFim, parametros.diasLimiteCurtoPrazo)
    ? parametros.percentualReducaoAliquotaCurtoPrazo
    : parametros.percentualReducaoAliquota;
}

export function simularCbsResidencial(
  valorAluguel: number,
  parametros: CbsResidencialParametros = CBS_RESIDENCIAL_PADRAO,
  dataInicio?: string | null,
  dataFim?: string | null,
): CbsResidencialSimulacao {
  const aluguel = Number.isFinite(valorAluguel) && valorAluguel > 0 ? valorAluguel : 0;
  const desconto = Math.min(Math.max(0, parametros.descontoTarifaSocial), aluguel);
  const baseCalculo = arredondar2(aluguel - desconto);
  const curto = ehContratoCurtoPrazo(dataInicio, dataFim, parametros.diasLimiteCurtoPrazo);
  const percentualReducaoAliquota = curto
    ? parametros.percentualReducaoAliquotaCurtoPrazo
    : parametros.percentualReducaoAliquota;
  const fator = 1 - Math.min(100, Math.max(0, percentualReducaoAliquota)) / 100;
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
    percentualReducaoAliquota,
    aliquotaCbsEfetivaPercentual,
    aliquotaIbsEfetivaPercentual,
    valorCbs,
    valorIbs,
    valorTributos: arredondar2(valorCbs + valorIbs),
    contratoCurtoPrazo: curto,
  };
}

/** A partir desta data (início da competência) IBS/CBS voltam a compor o total da NFS-e. */
export const INICIO_COMPOSICAO_IBS_CBS = "2027-03-01";

/** Início da competência `MM/AAAA` ou `Sww/AAAA` (segunda-feira da semana ISO), em `AAAA-MM-DD`. */
export function inicioCompetencia(competencia: string | null | undefined): string | null {
  const c = (competencia ?? "").trim();
  const mensal = /^(\d{2})\/(\d{4})$/.exec(c);
  if (mensal) {
    const mes = Number(mensal[1]);
    if (mes < 1 || mes > 12) return null;
    return `${mensal[2]}-${mensal[1]}-01`;
  }
  const semanal = /^S(\d{2})\/(\d{4})$/.exec(c);
  if (semanal) {
    const semana = Number(semanal[1]);
    const ano = Number(semanal[2]);
    if (semana < 1 || semana > 53) return null;
    const jan4 = new Date(Date.UTC(ano, 0, 4));
    const segundaSemana1 = jan4.getTime() - ((jan4.getUTCDay() + 6) % 7) * 86_400_000;
    return new Date(segundaSemana1 + (semana - 1) * 7 * 86_400_000).toISOString().slice(0, 10);
  }
  return null;
}

/**
 * IBS/CBS compõem o total da NFS-e somente a partir da competência 03/2027.
 * Antes disso são apenas informados. Competência inválida segue a regra do backend (compõe).
 */
export function ibsCbsCompoemTotal(competencia: string | null | undefined): boolean {
  const inicio = inicioCompetencia(competencia);
  return inicio === null || inicio >= INICIO_COMPOSICAO_IBS_CBS;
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
