"use client";

import { useRouter } from "next/navigation";
import { useState, type FormEvent } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { bff, BffError } from "@/lib/api/browser";
import type { OpcaoImovelItem, OpcoesImovelGestao, TipoOpcaoImovel } from "@/lib/api/types";

const ROTULO: Record<TipoOpcaoImovel, string> = {
  Finalidade: "Finalidade",
  AreaSetor: "Área (setor)",
};

function mensagemErro(e: unknown, padrao: string): string {
  return e instanceof BffError || e instanceof Error ? e.message : padrao;
}

function qtdImoveis(n: number): string {
  return n === 1 ? "1 imóvel" : `${n} imóveis`;
}

export function GestaoOpcoesImovel({
  clienteId,
  opcoes,
}: {
  clienteId: string;
  opcoes: OpcoesImovelGestao;
}) {
  const [remover, setRemover] = useState<OpcaoImovelItem | null>(null);
  const [pending, setPending] = useState(false);
  const router = useRouter();

  async function confirmarRemocao() {
    if (!remover?.id) return;
    setPending(true);
    try {
      const r = await bff.removerOpcaoImovel(remover.id);
      toast.success(
        r.imoveisAfetados > 0
          ? `«${remover.nome}» removido. ${qtdImoveis(r.imoveisAfetados)} ficou(aram) com o campo em branco.`
          : `«${remover.nome}» removido.`,
      );
      setRemover(null);
      router.refresh();
    } catch (e) {
      toast.error(mensagemErro(e, "Não foi possível remover."));
    } finally {
      setPending(false);
    }
  }

  return (
    <>
      <div className="grid gap-4 lg:grid-cols-2">
        <SecaoOpcoes clienteId={clienteId} tipo="Finalidade" itens={opcoes.finalidades} onRemover={setRemover} />
        <SecaoOpcoes clienteId={clienteId} tipo="AreaSetor" itens={opcoes.areasSetor} onRemover={setRemover} />
      </div>

      <Dialog open={remover !== null} onOpenChange={(aberto) => !aberto && !pending && setRemover(null)}>
        {remover ? (
          <DialogContent>
            <DialogHeader>
              <DialogTitle className="pl-4">Remover {ROTULO[remover.tipo].toLowerCase()}</DialogTitle>
              <DialogDescription className="pl-4">
                Deseja remover «{remover.nome}» da lista?
              </DialogDescription>
            </DialogHeader>
            <div
              role="alert"
              className="mx-4 rounded-[4px] border border-[#F39C12]/50 bg-[#F39C12]/10 px-3 py-2 text-sm text-[#8a5a00] dark:text-[#F8C471]"
            >
              Atenção: os imóveis que usam «{remover.nome}» ficarão com o campo {ROTULO[remover.tipo]} em branco
              (sem preenchimento).
              {remover.quantidadeImoveis > 0
                ? ` Hoje, ${qtdImoveis(remover.quantidadeImoveis)} deste locador usa(m) esse valor.`
                : " Nenhum imóvel deste locador usa esse valor hoje."}
            </div>
            <DialogFooter>
              <Button
                type="button"
                variant="secondary"
                disabled={pending}
                className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]"
                onClick={() => setRemover(null)}
              >
                Cancelar
              </Button>
              <Button
                type="button"
                disabled={pending}
                className="h-9 rounded-[4px] bg-[#E74C3C] px-4 text-white hover:bg-[#C0392B]"
                onClick={() => void confirmarRemocao()}
              >
                {pending ? "Removendo…" : "Remover"}
              </Button>
            </DialogFooter>
          </DialogContent>
        ) : null}
      </Dialog>
    </>
  );
}

function SecaoOpcoes({
  clienteId,
  tipo,
  itens,
  onRemover,
}: {
  clienteId: string;
  tipo: TipoOpcaoImovel;
  itens: OpcaoImovelItem[];
  onRemover: (item: OpcaoImovelItem) => void;
}) {
  const router = useRouter();
  const [novo, setNovo] = useState("");
  const [editando, setEditando] = useState<string | null>(null);
  const [nomeEdicao, setNomeEdicao] = useState("");
  const [pending, setPending] = useState(false);
  const rotulo = ROTULO[tipo];
  const idBase = tipo === "Finalidade" ? "finalidade" : "area-setor";

  async function incluir(ev: FormEvent<HTMLFormElement>) {
    ev.preventDefault();
    const nome = novo.trim();
    if (!nome) return;
    setPending(true);
    try {
      const criado = await bff.criarOpcaoImovel(clienteId, tipo, nome);
      toast.success(`«${criado.nome}» incluído em ${rotulo}.`);
      setNovo("");
      router.refresh();
    } catch (e) {
      toast.error(mensagemErro(e, "Não foi possível incluir."));
    } finally {
      setPending(false);
    }
  }

  async function salvarEdicao(item: OpcaoImovelItem) {
    const nome = nomeEdicao.trim();
    if (!item.id || !nome) return;
    setPending(true);
    try {
      const atualizado = await bff.atualizarOpcaoImovel(item.id, nome);
      toast.success(
        atualizado.quantidadeImoveis > 0
          ? `Renomeado para «${atualizado.nome}». ${qtdImoveis(atualizado.quantidadeImoveis)} atualizado(s).`
          : `Renomeado para «${atualizado.nome}».`,
      );
      setEditando(null);
      router.refresh();
    } catch (e) {
      toast.error(mensagemErro(e, "Não foi possível salvar."));
    } finally {
      setPending(false);
    }
  }

  return (
    <section className="rounded-lg bg-card p-5 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border">
      <h2 className="text-base font-semibold text-[#2C3E50] dark:text-foreground">{rotulo}</h2>
      <p className="mt-1 text-xs text-muted-foreground">
        Os valores padrão são fixos. Os incluídos aqui ficam disponíveis para todos os imóveis comerciais deste locador.
      </p>

      <form onSubmit={(ev) => void incluir(ev)} className="mt-4 flex gap-2">
        <Input
          id={`${idBase}-incluir`}
          aria-label={`Nova ${rotulo.toLowerCase()}`}
          value={novo}
          maxLength={60}
          onChange={(e) => setNovo(e.target.value)}
          placeholder={tipo === "Finalidade" ? "Ex.: Showroom" : "Ex.: Mezanino"}
          className="h-9 rounded-[4px]"
        />
        <Button type="submit" disabled={pending || !novo.trim()} className="h-9 shrink-0 rounded-[4px] px-4">
          Incluir
        </Button>
      </form>

      <ul className="mt-4 divide-y divide-border rounded-[4px] border border-border">
        {itens.map((item) => (
          <li key={item.id ?? `padrao-${item.nome}`} className="flex flex-wrap items-center gap-2 px-3 py-2 text-sm">
            {item.id !== null && editando === item.id ? (
              <>
                <Input
                  aria-label={`Novo nome para ${item.nome}`}
                  autoFocus
                  value={nomeEdicao}
                  maxLength={60}
                  onChange={(e) => setNomeEdicao(e.target.value)}
                  onKeyDown={(e) => {
                    if (e.key === "Enter") void salvarEdicao(item);
                    if (e.key === "Escape") setEditando(null);
                  }}
                  className="h-8 min-w-0 flex-1 rounded-[4px]"
                />
                <Button
                  type="button"
                  disabled={pending || !nomeEdicao.trim()}
                  className="h-8 rounded-[4px] px-3 text-xs"
                  onClick={() => void salvarEdicao(item)}
                >
                  Salvar
                </Button>
                <Button
                  type="button"
                  variant="secondary"
                  className="h-8 rounded-[4px] bg-[#95A5A6] px-3 text-xs text-white hover:bg-[#7F8C8D]"
                  onClick={() => setEditando(null)}
                >
                  Cancelar
                </Button>
                {item.quantidadeImoveis > 0 ? (
                  <p className="w-full text-xs text-muted-foreground">
                    {qtdImoveis(item.quantidadeImoveis)} com «{item.nome}» passará(ão) a usar o novo nome.
                  </p>
                ) : null}
              </>
            ) : (
              <>
                <span className="flex-1 font-medium">{item.nome}</span>
                <span className="text-xs text-muted-foreground">{qtdImoveis(item.quantidadeImoveis)}</span>
                {item.padrao ? (
                  <span className="rounded-full bg-muted px-2 py-0.5 text-[11px] font-medium text-muted-foreground">
                    Padrão
                  </span>
                ) : (
                  <>
                    <Button
                      type="button"
                      variant="secondary"
                      className="h-7 rounded-[4px] px-2 text-xs"
                      onClick={() => {
                        setEditando(item.id);
                        setNomeEdicao(item.nome);
                      }}
                    >
                      Editar
                    </Button>
                    <Button
                      type="button"
                      className="h-7 rounded-[4px] bg-[#E74C3C] px-2 text-xs text-white hover:bg-[#C0392B]"
                      onClick={() => onRemover(item)}
                    >
                      Remover
                    </Button>
                  </>
                )}
              </>
            )}
          </li>
        ))}
      </ul>
    </section>
  );
}
