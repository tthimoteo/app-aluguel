import { SeletorCliente } from "@/components/clientes/seletor-cliente";
import { PageHeader } from "@/components/data/page-header";
import { FiltroStatus } from "@/components/data/filtro-status";
import { SearchForm } from "@/components/data/search-form";
import { GestaoUsuarios } from "@/components/usuarios/gestao-usuarios";
import { ApiError, api } from "@/lib/api/server";
import { listarClientesAcessiveis } from "@/lib/clientes-acesso.server";
import { requireSession, temPerfil } from "@/lib/auth/session";
import {
  OPCOES_STATUS_LOCADOR,
  OPCOES_STATUS_USUARIO,
  rotuloStatus,
  statusParaApi,
} from "@/lib/filtro-status";
import { redirect } from "next/navigation";

export default async function UsuariosPage({
  searchParams,
}: {
  searchParams: Promise<{ termo?: string; clienteId?: string; status?: string }>;
}) {
  const usuario = await requireSession();
  if (!temPerfil(usuario, "Administrador", "Gestor")) redirect("/inicio");

  const { termo, clienteId, status } = await searchParams;
  const ehAdmin = temPerfil(usuario, "Administrador");
  // Sem locador escolhido, `status` filtra a lista de locadores (Administrador); com locador, os usuários dele.
  const clientes = await listarClientesAcessiveis({
    termo: clienteId ? undefined : termo,
    somenteGestor: !ehAdmin,
    status: ehAdmin && !clienteId ? statusParaApi(status, OPCOES_STATUS_LOCADOR) : undefined,
  });

  if (!clienteId) {
    return (
      <div>
        <PageHeader
          titulo="Usuários"
          descricao="Selecione um locador para gerenciar os usuários cadastrados."
        />
        <div className="flex flex-wrap items-start gap-4">
          <SearchForm placeholder="Buscar locador" defaultValue={termo} hidden={status ? { status } : undefined} />
          {ehAdmin ? <FiltroStatus opcoes={OPCOES_STATUS_LOCADOR} id="filtro-status-locadores" className="h-10" /> : null}
        </div>
        <SeletorCliente
          clientes={clientes}
          hrefBase="/usuarios"
          vazio={
            ehAdmin && statusParaApi(status, OPCOES_STATUS_LOCADOR)
              ? `Nenhum locador no filtro "${rotuloStatus(status, OPCOES_STATUS_LOCADOR)}".`
              : "Nenhum locador disponível."
          }
        />
      </div>
    );
  }

  const daLista = clientes.find((c) => c.id === clienteId);
  const clienteAdmin = !daLista && ehAdmin ? await api.cliente(clienteId).catch(() => null) : null;
  const clienteNome = daLista?.nome ?? clienteAdmin?.nomeExibicao;
  if (!clienteNome) {
    redirect("/usuarios");
  }

  try {
    const pagina = await api.usuarios({
      termo,
      take: 50,
      clienteId,
      status: statusParaApi(status, OPCOES_STATUS_USUARIO),
    });
    return (
      <GestaoUsuarios
        usuarios={pagina.itens}
        total={pagina.total}
        clienteId={clienteId}
        clienteNome={clienteNome}
        termo={termo}
        status={status}
        podeAlterarSenha={ehAdmin}
      />
    );
  } catch (e) {
    if (e instanceof ApiError) {
      return (
        <div>
          <PageHeader titulo="Usuários" descricao={e.message} />
          <SeletorCliente clientes={clientes} hrefBase="/usuarios" />
        </div>
      );
    }
    throw e;
  }
}
