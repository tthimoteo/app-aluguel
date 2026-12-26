import { api } from "@/lib/api/server";
import { filtrarClientesAcessiveis, podeGerenciarCadastros, type ClienteOpcao } from "@/lib/clientes-acesso";
import { requireSession, temPerfil } from "@/lib/auth/session";

export async function listarClientesAcessiveis(opts?: {
  termo?: string;
  somenteGestor?: boolean;
  /** Só para o Administrador (lista de locadores da plataforma); indefinido = todos. */
  status?: string;
}): Promise<ClienteOpcao[]> {
  const usuario = await requireSession();
  if (temPerfil(usuario, "Administrador")) {
    const pagina = await api.clientes({ termo: opts?.termo, take: 50, status: opts?.status });
    return pagina.itens.map((c) => ({
      id: c.id,
      nome: c.nomeExibicao,
      detalhe: c.email ?? c.cpf ?? c.cnpj ?? undefined,
    }));
  }

  const me = await api.me();
  const opcoes = (me.clientes ?? [])
    .filter((c) => c.status === "Ativo")
    .filter((c) => !opts?.somenteGestor || c.perfil === "Gestor")
    .map((c) => ({
      id: c.clienteId,
      nome: c.nome,
      detalhe: c.perfil,
      perfil: c.perfil,
    }));

  return filtrarClientesAcessiveis(opcoes, opts?.termo);
}

/** Usuário da sessão pode incluir/editar cadastros do locador informado (perfil Gestor nele ou Administrador). */
export async function podeGerenciarCadastrosDoLocador(clienteId: string | null | undefined): Promise<boolean> {
  const usuario = await requireSession();
  if (temPerfil(usuario, "Administrador")) return true;
  if (!temPerfil(usuario, "Gestor") || !clienteId) return false;
  if (clienteId === usuario.clienteId) return true;
  const me = await api.me();
  return podeGerenciarCadastros(usuario, me.clientes ?? [], clienteId);
}
