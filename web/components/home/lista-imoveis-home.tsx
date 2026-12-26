import { Building2 } from "lucide-react";
import { EmptyState } from "@/components/data/empty-state";
import { StatusBadge } from "@/components/data/status-badge";
import type { Imovel } from "@/lib/api/types";
import { formatarEndereco } from "@/lib/format";
import Link from "next/link";
import type { ReactNode } from "react";

export function ListaImoveisHome({
  imoveis,
  filtro,
  verTodosHref = "/imoveis",
  vazio = "Nenhum imóvel cadastrado. Inclua o primeiro imóvel para começar.",
  nomeLocador,
}: {
  imoveis: { itens: Imovel[]; total: number };
  filtro?: ReactNode;
  verTodosHref?: string;
  vazio?: string;
  /** Informado quando a lista reúne mais de um locador, para identificar cada imóvel. */
  nomeLocador?: Record<string, string>;
}) {
  return (
    <section>
      <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
        <h3 className="text-sm font-semibold">Imóveis</h3>
        <div className="flex items-center gap-4">
          {filtro}
          <Link href={verTodosHref} className="text-sm font-medium text-primary hover:text-primary/80">
            Ver todos
          </Link>
        </div>
      </div>

      {imoveis.itens.length === 0 ? (
        <EmptyState mensagem={vazio} />
      ) : (
        <ul className="grid gap-3">
          {imoveis.itens.map((imovel) => (
            <li key={imovel.id}>
              <Link
                href={`/imoveis/${imovel.id}`}
                className="flex flex-col gap-3 rounded-lg bg-card p-4 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border transition-[transform,box-shadow] duration-200 hover:-translate-y-0.5 hover:shadow-[0_4px_12px_rgba(0,0,0,0.15)] sm:flex-row sm:items-center sm:justify-between"
              >
                <div className="flex items-start gap-3">
                  <div className="flex size-10 items-center justify-center rounded-[4px] bg-primary/10 text-primary">
                    <Building2 className="size-5" />
                  </div>
                  <div>
                    <p className="font-semibold text-primary">{imovel.nome}</p>
                    <p className="text-sm text-muted-foreground">{formatarEndereco(imovel.endereco)}</p>
                    <p className="mt-1 text-xs text-muted-foreground">
                      {imovel.tipo}
                      {nomeLocador?.[imovel.clienteId] ? ` · ${nomeLocador[imovel.clienteId]}` : null}
                    </p>
                  </div>
                </div>
                <div className="flex items-center gap-3">
                  <StatusBadge status={imovel.status} />
                  <span className="hidden text-xs text-muted-foreground sm:inline">
                    Ver cadastro
                  </span>
                </div>
              </Link>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
