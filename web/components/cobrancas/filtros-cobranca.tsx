"use client";

import { useMemo, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { ExtrairListagemButton } from "@/components/cobrancas/extrair-listagem-button";
import { selectClass } from "@/components/imoveis/campos-endereco";

export type OpcaoFiltro = { id: string; nome: string };

export function FiltrosCobranca({
  imovelId,
  clienteId,
  pagamento,
  dataInicio,
  dataFim,
  imoveis,
  clientes,
  mostrarCliente,
}: {
  imovelId?: string;
  clienteId?: string;
  pagamento?: string;
  dataInicio?: string;
  dataFim?: string;
  imoveis: OpcaoFiltro[];
  clientes?: OpcaoFiltro[];
  mostrarCliente?: boolean;
}) {
  const router = useRouter();
  const inicial = imoveis.find((i) => i.id === imovelId)?.nome ?? "";
  const [imovelTexto, setImovelTexto] = useState(inicial);

  const imovelSelecionado = useMemo(() => {
    const termo = imovelTexto.trim().toLowerCase();
    if (!termo) return "";
    const exato = imoveis.find((i) => i.nome.toLowerCase() === termo);
    if (exato) return exato.id;
    const parciais = imoveis.filter((i) => i.nome.toLowerCase().includes(termo));
    return parciais.length === 1 ? parciais[0]!.id : "";
  }, [imovelTexto, imoveis]);

  function onSubmit(ev: React.FormEvent<HTMLFormElement>) {
    ev.preventDefault();
    const dados = new FormData(ev.currentTarget);
    const qs = new URLSearchParams();
    const cliente = String(dados.get("clienteId") ?? "");
    const situacao = String(dados.get("pagamento") ?? "");
    const de = String(dados.get("dataInicio") ?? "");
    const ate = String(dados.get("dataFim") ?? "");
    if (cliente) qs.set("clienteId", cliente);
    if (situacao && situacao !== "todos") qs.set("pagamento", situacao);
    if (imovelSelecionado) qs.set("imovelId", imovelSelecionado);
    if (de) qs.set("dataInicio", de);
    if (ate) qs.set("dataFim", ate);
    const query = qs.toString();
    router.push(query ? `/cobrancas?${query}` : "/cobrancas");
  }

  return (
    <form
      onSubmit={onSubmit}
      className={`mb-4 grid gap-3 rounded-lg bg-card p-4 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border sm:grid-cols-2 ${mostrarCliente ? "lg:grid-cols-4" : "lg:grid-cols-3"}`}
    >
      {mostrarCliente ? (
        <div className="flex flex-col gap-1.5">
          <Label htmlFor="clienteId">Cliente</Label>
          <select id="clienteId" name="clienteId" defaultValue={clienteId ?? ""} className={selectClass}>
            <option value="">Todos</option>
            {(clientes ?? []).map((c) => (
              <option key={c.id} value={c.id}>
                {c.nome}
              </option>
            ))}
          </select>
        </div>
      ) : null}
      <div className="flex flex-col gap-1.5">
        <Label htmlFor="pagamento">Situação de pagamento</Label>
        <select id="pagamento" name="pagamento" defaultValue={pagamento ?? "todos"} className={selectClass}>
          <option value="todos">Todos</option>
          <option value="pagos">Pagos</option>
          <option value="pendentes">Pendentes</option>
        </select>
      </div>
      <div className="flex flex-col gap-1.5">
        <Label htmlFor="imovelNome">Imóvel</Label>
        <Input
          id="imovelNome"
          list="imoveis-cobranca"
          value={imovelTexto}
          onChange={(e) => setImovelTexto(e.target.value)}
          placeholder="Digite ou escolha o imóvel"
          className="h-10 rounded-[4px]"
          autoComplete="off"
        />
        <datalist id="imoveis-cobranca">
          {imoveis.map((i) => (
            <option key={i.id} value={i.nome} />
          ))}
        </datalist>
      </div>
      <div className="flex flex-col gap-1.5 sm:col-span-2 lg:col-span-1">
        <Label htmlFor="dataInicio">Período de cobrança</Label>
        <div className="flex h-10 items-center gap-1.5 rounded-[4px] border border-input bg-background px-2">
          <span className="shrink-0 text-xs text-muted-foreground">De</span>
          <Input
            id="dataInicio"
            name="dataInicio"
            type="date"
            aria-label="Início do período de cobrança"
            defaultValue={dataInicio ?? ""}
            className="h-8 border-0 bg-transparent px-1 shadow-none focus-visible:ring-0"
          />
          <span className="shrink-0 text-xs text-muted-foreground">Até</span>
          <Input
            id="dataFim"
            name="dataFim"
            type="date"
            aria-label="Fim do período de cobrança"
            defaultValue={dataFim ?? ""}
            className="h-8 border-0 bg-transparent px-1 shadow-none focus-visible:ring-0"
          />
        </div>
      </div>
      <div className={`flex flex-wrap items-end gap-2 sm:col-span-2 ${mostrarCliente ? "lg:col-span-4" : "lg:col-span-3"}`}>
        <Button type="submit" className="h-10 rounded-[4px] px-4">
          Filtrar
        </Button>
        <Link
          href="/cobrancas"
          className="inline-flex h-10 items-center justify-center rounded-[4px] border border-input bg-background px-4 text-sm font-medium hover:bg-accent"
        >
          Limpar
        </Link>
        <ExtrairListagemButton
          clienteId={clienteId}
          imovelId={imovelId}
          pagamento={pagamento}
          dataInicio={dataInicio}
          dataFim={dataFim}
        />
      </div>
    </form>
  );
}
