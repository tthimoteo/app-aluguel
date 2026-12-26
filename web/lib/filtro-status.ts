/** Opção do filtro de status das listas: valor enviado na URL (`?status=`) e rótulo exibido. */
export type OpcaoStatus = { valor: string; rotulo: string };

export const TODOS = "todos";
export const STATUS_PADRAO = "Ativo";

export const OPCOES_STATUS_IMOVEL: OpcaoStatus[] = [
  { valor: "Ativo", rotulo: "Ativos" },
  { valor: "Inativo", rotulo: "Inativos" },
  { valor: TODOS, rotulo: "Todos" },
];

export const OPCOES_STATUS_LOCADOR: OpcaoStatus[] = [
  { valor: "Ativo", rotulo: "Ativos" },
  { valor: "Inativo", rotulo: "Inativos" },
  { valor: "Bloqueado", rotulo: "Bloqueados" },
  { valor: TODOS, rotulo: "Todos" },
];

/** Status do vínculo do usuário com o locador. */
export const OPCOES_STATUS_USUARIO: OpcaoStatus[] = OPCOES_STATUS_LOCADOR;

/** Valor do filtro a partir da URL: sem parâmetro (ou inválido) mostra só os ativos. */
export function statusSelecionado(param: string | null | undefined, opcoes: OpcaoStatus[]): string {
  return opcoes.find((o) => o.valor.toLowerCase() === (param ?? "").toLowerCase())?.valor ?? STATUS_PADRAO;
}

/** Status a enviar para a API; `undefined` quando "Todos". */
export function statusParaApi(param: string | null | undefined, opcoes: OpcaoStatus[]): string | undefined {
  const valor = statusSelecionado(param, opcoes);
  return valor === TODOS ? undefined : valor;
}

export function rotuloStatus(param: string | null | undefined, opcoes: OpcaoStatus[]): string {
  const valor = statusSelecionado(param, opcoes);
  return opcoes.find((o) => o.valor === valor)!.rotulo;
}
