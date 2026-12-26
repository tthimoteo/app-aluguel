import Link from "next/link";
import { redirect } from "next/navigation";
import { SeletorCliente } from "@/components/clientes/seletor-cliente";
import { PageHeader } from "@/components/data/page-header";
import { SearchForm } from "@/components/data/search-form";
import { GestaoOpcoesImovel } from "@/components/imoveis/gestao-opcoes-imovel";
import { ApiError, api } from "@/lib/api/server";
import { listarClientesAcessiveis } from "@/lib/clientes-acesso.server";
import { requireSession, temPerfil } from "@/lib/auth/session";

const TITULO = "Finalidades e áreas";

export default async function OpcoesImovelPage({
  searchParams,
}: {
  searchParams: Promise<{ termo?: string; clienteId?: string }>;
}) {
  const usuario = await requireSession();
  if (!temPerfil(usuario, "Administrador", "Gestor")) redirect("/imoveis");

  const { termo, clienteId: solicitado } = await searchParams;
  const ehAdmin = temPerfil(usuario, "Administrador");
  const clientes = await listarClientesAcessiveis({
    termo: solicitado ? undefined : termo,
    somenteGestor: !ehAdmin,
  });
  const clienteId = solicitado ?? (clientes.length === 1 && !termo ? clientes[0]!.id : undefined);

  if (!clienteId) {
    return (
      <div>
        <PageHeader
          titulo={TITULO}
          descricao="Selecione um locador para gerenciar as listas de Finalidade e Área (setor) dos imóveis comerciais."
        />
        <SearchForm placeholder="Buscar locador" defaultValue={termo} />
        <SeletorCliente clientes={clientes} hrefBase="/imoveis/opcoes" vazio="Nenhum locador disponível." />
      </div>
    );
  }

  const daLista = clientes.find((c) => c.id === clienteId);
  const clienteAdmin = !daLista && ehAdmin ? await api.cliente(clienteId).catch(() => null) : null;
  const clienteNome = daLista?.nome ?? clienteAdmin?.nomeExibicao;
  if (!clienteNome) redirect(solicitado ? `/imoveis?clienteId=${encodeURIComponent(solicitado)}` : "/imoveis/opcoes");

  let opcoes;
  try {
    opcoes = await api.gestaoOpcoesImovel(clienteId);
  } catch (e) {
    if (e instanceof ApiError) {
      return <PageHeader titulo={TITULO} descricao={e.message} />;
    }
    throw e;
  }

  return (
    <div>
      <p className="mb-3">
        <Link
          href={`/imoveis?clienteId=${encodeURIComponent(clienteId)}`}
          className="text-sm font-medium text-primary hover:text-primary/80"
        >
          ← Imóveis
        </Link>
      </p>
      <PageHeader
        titulo={TITULO}
        descricao={`Listas de Finalidade e Área (setor) dos imóveis comerciais de ${clienteNome}. Inclua, edite ou remova os tipos cadastrados.`}
      />
      <GestaoOpcoesImovel clienteId={clienteId} opcoes={opcoes} />
    </div>
  );
}
