export type ClienteOpcao = {
  id: string;
  nome: string;
  detalhe?: string;
  perfil?: string;
};

/** Primeiro id da lista que estiver em `preferidos`; senão o primeiro cliente. */
export function clientePreselecionado(
  clientes: readonly { id: string }[],
  ...preferidos: (string | null | undefined)[]
): string {
  for (const id of preferidos) {
    if (id && clientes.some((c) => c.id === id)) return id;
  }
  return clientes[0]?.id ?? "";
}

export function filtrarClientesAcessiveis(
  clientes: ClienteOpcao[],
  termo?: string,
): ClienteOpcao[] {
  const busca = termo?.trim().toLowerCase();
  if (!busca) return clientes;
  return clientes.filter(
    (c) =>
      c.nome.toLowerCase().includes(busca) ||
      (c.detalhe?.toLowerCase().includes(busca) ?? false),
  );
}

/**
 * Cadastros (imóvel, locatário, contrato, finalidades e áreas) exigem perfil Gestor no locador
 * exibido — não basta ser Gestor no locador do login. Espelha a API: o token precisa ter o papel
 * Gestor e o vínculo com o locador alvo também precisa ser de Gestor.
 */
export function podeGerenciarCadastros(
  usuario: { roles: string[]; clienteId: string | null },
  vinculos: readonly { clienteId: string; perfil: string; status: string }[],
  clienteId: string | null | undefined,
): boolean {
  if (usuario.roles.includes("Administrador")) return true;
  if (!usuario.roles.includes("Gestor") || !clienteId) return false;
  if (clienteId === usuario.clienteId) return true;
  return vinculos.some((v) => v.clienteId === clienteId && v.status === "Ativo" && v.perfil === "Gestor");
}
