/** Data civil em America/Sao_Paulo, para a competência seguir o calendário da cobrança. */
export function dataSaoPaulo(agora: Date = new Date()): { ano: number; mes: number; dia: number } {
  const partes = new Intl.DateTimeFormat("en-CA", {
    timeZone: "America/Sao_Paulo",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).formatToParts(agora);
  const valor = (tipo: Intl.DateTimeFormatPartTypes) =>
    Number(partes.find((p) => p.type === tipo)?.value);
  return { ano: valor("year"), mes: valor("month"), dia: valor("day") };
}

/** Segunda-feira da semana ISO que contém a data informada. Domingo pertence à semana que começou na segunda anterior. */
export function segundaDaSemana(ano: number, mes: number, dia: number): Date {
  const data = new Date(Date.UTC(ano, mes - 1, dia));
  const diaSemana = data.getUTCDay();
  const deslocamento = diaSemana === 0 ? -6 : 1 - diaSemana;
  data.setUTCDate(data.getUTCDate() + deslocamento);
  return data;
}

/** Competência semanal `Sww/AAAA` da semana ISO cuja segunda-feira é a data informada. */
export function competenciaSemanalDaSegunda(segunda: Date): string {
  const quinta = new Date(segunda);
  quinta.setUTCDate(segunda.getUTCDate() + 3);
  const anoIso = quinta.getUTCFullYear();
  const quatroDeJaneiro = new Date(Date.UTC(anoIso, 0, 4));
  const diaQuatro = quatroDeJaneiro.getUTCDay() || 7;
  const segundaSemana1 = new Date(quatroDeJaneiro);
  segundaSemana1.setUTCDate(quatroDeJaneiro.getUTCDate() - (diaQuatro - 1));
  const semana = Math.round((segunda.getTime() - segundaSemana1.getTime()) / 604_800_000) + 1;
  return `S${String(semana).padStart(2, "0")}/${anoIso}`;
}

export function competenciaMensalAtual(agora: Date = new Date()): string {
  const { ano, mes } = dataSaoPaulo(agora);
  return `${String(mes).padStart(2, "0")}/${ano}`;
}

export function competenciaSemanalAtual(agora: Date = new Date()): string {
  const { ano, mes, dia } = dataSaoPaulo(agora);
  return competenciaSemanalDaSegunda(segundaDaSemana(ano, mes, dia));
}

export function rotuloSegundaDaSemana(agora: Date = new Date()): string {
  const { ano, mes, dia } = dataSaoPaulo(agora);
  const segunda = segundaDaSemana(ano, mes, dia);
  const dd = String(segunda.getUTCDate()).padStart(2, "0");
  const mm = String(segunda.getUTCMonth() + 1).padStart(2, "0");
  return `${dd}/${mm}/${segunda.getUTCFullYear()}`;
}

export function competenciaAtualParaPeriodicidade(
  periodicidade: string | null | undefined,
  agora: Date = new Date(),
): string {
  return periodicidade === "Semanal" ? competenciaSemanalAtual(agora) : competenciaMensalAtual(agora);
}
