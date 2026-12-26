import { IndicadorCard } from "@/components/data/data-list";
import { FiltroStatus } from "@/components/data/filtro-status";
import { PageHeader } from "@/components/data/page-header";
import { ListaClientesHome } from "@/components/home/lista-clientes-home";
import { ListaImoveisHome } from "@/components/home/lista-imoveis-home";
import { api } from "@/lib/api/server";
import type { Cliente, CobrancaResumo, Imovel, Pagina } from "@/lib/api/types";
import { requireSession, temPerfil } from "@/lib/auth/session";
import Link from "next/link";
import { buttonVariants } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import {
  OPCOES_STATUS_IMOVEL,
  OPCOES_STATUS_LOCADOR,
  rotuloStatus,
  statusParaApi,
} from "@/lib/filtro-status";

export default async function HomePage({
  searchParams,
}: {
  searchParams: Promise<{ status?: string }>;
}) {
  const usuario = await requireSession();
  const { status } = await searchParams;
  const ehAdmin = temPerfil(usuario, "Administrador");
  const podeIncluirImovel = temPerfil(usuario, "Gestor");
  const me = await api.me();

  // Gestor/Analista com mais de um locador: os indicadores somam todos os vínculos ativos, não só o da sessão.
  const vinculos = ehAdmin ? [] : (me.clientes ?? []).filter((v) => v.status === "Ativo" && !v.acessoRestrito);
  const locadores = vinculos.length > 0 ? vinculos.map((v) => v.clienteId) : [me.clienteId ?? undefined];
  const locadoresComCobranca =
    vinculos.length > 0
      ? vinculos.filter((v) => v.permiteCobranca).map((v) => v.clienteId)
      : me.clientes?.[0]?.permiteCobranca
        ? [me.clienteId ?? undefined]
        : [];
  const permiteCobranca = ehAdmin || locadoresComCobranca.length > 0;

  // Admin: o filtro vale para a lista de locadores; demais perfis: para a lista de imóveis.
  const opcoesStatus = ehAdmin ? OPCOES_STATUS_LOCADOR : OPCOES_STATUS_IMOVEL;
  const statusApi = statusParaApi(status, opcoesStatus);
  const rotulo = rotuloStatus(status, opcoesStatus);
  const rotuloContador = statusApi ? rotulo : "Total";

  const [imoveis, contratos, planos, clientes, resumoCobranca] = await Promise.all([
    ehAdmin
      ? api.imoveis({ take: 1, status: "Ativo" })
      : Promise.all(
          locadores.map((clienteId) =>
            api.imoveis({ take: 8, clienteId, status: statusApi }).catch(() => PAGINA_VAZIA),
          ),
        ).then(juntarImoveis),
    ehAdmin
      ? Promise.resolve(null)
      : Promise.all(
          locadores.map((clienteId) =>
            api.contratos({ take: 1, status: "Ativo", clienteId }).then((p) => p.total).catch(() => 0),
          ),
        ).then((totais) => ({ total: totais.reduce((a, b) => a + b, 0) })),
    ehAdmin ? api.planos() : Promise.resolve([]),
    ehAdmin ? api.clientes({ take: 20, status: statusApi }) : Promise.resolve<Pagina<Cliente> | null>(null),
    !permiteCobranca
      ? Promise.resolve<CobrancaResumo | null>(null)
      : Promise.all(
          (ehAdmin ? [undefined] : locadoresComCobranca).map((clienteId) =>
            api.cobrancaResumo({ clienteId }).catch((): CobrancaResumo => ({ emAberto: 0, atrasadas: 0 })),
          ),
        ).then((resumos) => ({
          emAberto: resumos.reduce((a, r) => a + r.emAberto, 0),
          atrasadas: resumos.reduce((a, r) => a + r.atrasadas, 0),
        })),
  ]);
  const nomeLocador =
    vinculos.length > 1 ? Object.fromEntries(vinculos.map((v) => [v.clienteId, v.nome])) : undefined;

  return (
    <div>
      <PageHeader
        titulo="Painel"
        descricao={
          ehAdmin
            ? "Visão administrativa dos locadores da plataforma."
            : vinculos.length > 1
              ? `Indicadores operacionais dos seus ${vinculos.length} locadores.`
              : "Indicadores operacionais do cadastro atual."
        }
        acao={
          ehAdmin ? (
            <Link href="/clientes" className={cn(buttonVariants(), "h-9 rounded-[4px] px-4")}>
              Incluir locador
            </Link>
          ) : podeIncluirImovel ? (
            <Link href="/imoveis/novo" className={cn(buttonVariants(), "h-9 rounded-[4px] px-4")}>
              Incluir imóvel
            </Link>
          ) : null
        }
      />

      <div className="mb-6 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
        {ehAdmin ? (
          <IndicadorCard
            titulo="Locadores"
            valor={clientes?.total ?? 0}
            detalhe={`${rotuloContador} na plataforma`}
          />
        ) : null}
        <IndicadorCard
          titulo="Imóveis"
          valor={imoveis.total}
          detalhe={ehAdmin ? "Ativos na plataforma" : `${rotuloContador} no cadastro`}
        />
        {ehAdmin ? null : (
          <IndicadorCard
            titulo="Contratos ativos"
            valor={contratos?.total ?? 0}
            detalhe="Contratos vigentes no cadastro"
          />
        )}
        {resumoCobranca ? (
          <Link
            href="/cobrancas"
            className="rounded-lg bg-card p-4 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border transition hover:-translate-y-0.5 hover:shadow-[0_4px_12px_rgba(0,0,0,0.15)]"
          >
            <p className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
              Cobranças emitidas
            </p>
            <div className="mt-2 flex items-end gap-6">
              <div>
                <p className="text-2xl font-bold text-foreground">{resumoCobranca.emAberto}</p>
                <p className="text-xs text-muted-foreground">Vencimento em aberto</p>
              </div>
              <div>
                <p
                  className={cn(
                    "text-2xl font-bold",
                    resumoCobranca.atrasadas > 0 ? "text-[#E74C3C]" : "text-foreground",
                  )}
                >
                  {resumoCobranca.atrasadas}
                </p>
                <p className="text-xs text-muted-foreground">Atrasadas de pagamento</p>
              </div>
            </div>
          </Link>
        ) : null}
      </div>

      {ehAdmin && clientes ? (
        <ListaClientesHome
          clientes={clientes}
          planos={planos}
          filtro={<FiltroStatus opcoes={opcoesStatus} id="filtro-status-locadores" />}
          vazio={statusApi ? `Nenhum locador no filtro "${rotulo}".` : undefined}
        />
      ) : (
        <ListaImoveisHome
          imoveis={imoveis}
          filtro={<FiltroStatus opcoes={opcoesStatus} id="filtro-status-imoveis" />}
          verTodosHref={statusApi === "Ativo" ? "/imoveis" : `/imoveis?status=${status}`}
          vazio={statusApi ? `Nenhum imóvel no filtro "${rotulo}".` : undefined}
          nomeLocador={nomeLocador}
        />
      )}
    </div>
  );
}

const PAGINA_VAZIA: Pagina<Imovel> = { itens: [], total: 0, skip: 0, take: 0 };

function juntarImoveis(paginas: Pagina<Imovel>[]): Pagina<Imovel> {
  const itens = paginas
    .flatMap((p) => p.itens)
    .sort((a, b) => a.nome.localeCompare(b.nome, "pt-BR"))
    .slice(0, 8);
  return { itens, total: paginas.reduce((a, p) => a + p.total, 0), skip: 0, take: itens.length };
}
