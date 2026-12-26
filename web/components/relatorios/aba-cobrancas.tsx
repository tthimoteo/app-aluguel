"use client";

import { useCallback, useEffect, useState } from "react";
import { toast } from "sonner";
import { StatusBadge } from "@/components/data/status-badge";
import { selectClass } from "@/components/imoveis/campos-endereco";
import { moeda } from "@/components/relatorios/indicadores-grid";
import { SecaoRelatorio } from "@/components/relatorios/tabela-simples";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import type { RelatorioCobrancas } from "@/lib/api/relatorios";
import { formatarData } from "@/lib/format";

const TIPOS = [
  { v: "", l: "Todos" },
  { v: "Residencial", l: "Residencial" },
  { v: "Comercial", l: "Comercial" },
  { v: "Galpao", l: "Galpão" },
  { v: "Sala", l: "Sala" },
  { v: "Outro", l: "Outro" },
];

const STATUS = [
  { v: "", l: "Todos" },
  { v: "Pago", l: "Pago" },
  { v: "Pendente", l: "Pendente" },
  { v: "Atrasado", l: "Atrasado" },
];

type Filtros = {
  dataInicio: string;
  dataFim: string;
  clienteId: string;
  tipo: string;
  finalidade: string;
  areaSetor: string;
  status: string;
};

function rotuloTipo(tipo: string): string {
  return TIPOS.find((t) => t.v === tipo)?.l ?? tipo;
}

function query(f: Filtros): string {
  const qs = new URLSearchParams();
  for (const [k, v] of Object.entries(f)) if (v) qs.set(k, v);
  return qs.toString();
}

export function AbaCobrancasRelatorio({
  periodoInicial,
  clienteInicial,
  clientes,
  ehAdmin,
}: {
  periodoInicial: { dataInicio: string | null; dataFim: string | null };
  clienteInicial: string | null;
  clientes: { id: string; nome: string }[];
  ehAdmin: boolean;
}) {
  const [filtros, setFiltros] = useState<Filtros>({
    dataInicio: periodoInicial.dataInicio ?? "",
    dataFim: periodoInicial.dataFim ?? "",
    clienteId: clienteInicial ?? "",
    tipo: "",
    finalidade: "",
    areaSetor: "",
    status: "",
  });
  const [dados, setDados] = useState<RelatorioCobrancas | null>(null);
  const [carregando, setCarregando] = useState(false);
  const [exportando, setExportando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);

  const buscar = useCallback(async (f: Filtros) => {
    setCarregando(true);
    setErro(null);
    try {
      const res = await fetch(`/api/relatorios/cobrancas?${query(f)}`, { headers: { Accept: "application/json" } });
      const corpo = await res.json().catch(() => null);
      if (!res.ok) throw new Error(corpo?.erro ?? corpo?.detail ?? "Não foi possível carregar as cobranças.");
      setDados(corpo as RelatorioCobrancas);
    } catch (e) {
      setErro(e instanceof Error ? e.message : "Não foi possível carregar as cobranças.");
    } finally {
      setCarregando(false);
    }
  }, []);

  useEffect(() => {
    void buscar(filtros);
    // Busca inicial com o período do painel; depois só pelo botão.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  async function exportar() {
    setExportando(true);
    try {
      const res = await fetch(`/api/relatorios/cobrancas.xlsx?${query(filtros)}`);
      if (!res.ok) throw new Error("xlsx");
      const blob = await res.blob();
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = `relatorio-cobrancas-${new Date().toISOString().slice(0, 10)}.xlsx`;
      a.click();
      URL.revokeObjectURL(url);
    } catch {
      toast.error("Não foi possível gerar a planilha.");
    } finally {
      setExportando(false);
    }
  }

  const set = (campo: keyof Filtros) => (valor: string) => setFiltros((f) => ({ ...f, [campo]: valor }));
  const t = dados?.totais;

  return (
    <SecaoRelatorio
      titulo="Cobranças"
      descricao="Lista de cobranças (NFS-e não canceladas) pelo início da competência. Status: pago, pendente (a vencer) ou atrasado (vencido sem pagamento)."
    >
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <Campo rotulo="Data início" htmlFor="cob-dataInicio">
          <Input id="cob-dataInicio" type="date" value={filtros.dataInicio}
            onChange={(e) => set("dataInicio")(e.target.value)} className="h-9 rounded-[4px]" />
        </Campo>
        <Campo rotulo="Data fim" htmlFor="cob-dataFim">
          <Input id="cob-dataFim" type="date" value={filtros.dataFim}
            onChange={(e) => set("dataFim")(e.target.value)} className="h-9 rounded-[4px]" />
        </Campo>
        {ehAdmin || clientes.length > 1 ? (
          <Campo rotulo="Locador" htmlFor="cob-clienteId">
            <select id="cob-clienteId" value={filtros.clienteId}
              onChange={(e) => set("clienteId")(e.target.value)} className={selectClass}>
              {ehAdmin ? <option value="">Todos</option> : null}
              {clientes.map((c) => (
                <option key={c.id} value={c.id}>{c.nome}</option>
              ))}
            </select>
          </Campo>
        ) : null}
        <Campo rotulo="Status" htmlFor="cob-status">
          <select id="cob-status" value={filtros.status} onChange={(e) => set("status")(e.target.value)} className={selectClass}>
            {STATUS.map((s) => (
              <option key={s.v || "todos"} value={s.v}>{s.l}</option>
            ))}
          </select>
        </Campo>
        <Campo rotulo="Tipo do imóvel" htmlFor="cob-tipo">
          <select id="cob-tipo" value={filtros.tipo} onChange={(e) => set("tipo")(e.target.value)} className={selectClass}>
            {TIPOS.map((s) => (
              <option key={s.v || "todos"} value={s.v}>{s.l}</option>
            ))}
          </select>
        </Campo>
        <Campo rotulo="Finalidade" htmlFor="cob-finalidade">
          <select id="cob-finalidade" value={filtros.finalidade}
            onChange={(e) => set("finalidade")(e.target.value)} className={selectClass}>
            <option value="">Todas</option>
            {(dados?.finalidadesDisponiveis ?? []).map((f) => (
              <option key={f} value={f}>{f}</option>
            ))}
          </select>
        </Campo>
        <Campo rotulo="Área (setor)" htmlFor="cob-areaSetor">
          <select id="cob-areaSetor" value={filtros.areaSetor}
            onChange={(e) => set("areaSetor")(e.target.value)} className={selectClass}>
            <option value="">Todas</option>
            {(dados?.areasDisponiveis ?? []).map((a) => (
              <option key={a} value={a}>{a}</option>
            ))}
          </select>
        </Campo>
      </div>

      <div className="mt-3 flex flex-wrap justify-end gap-2">
        <Button type="button" variant="outline" className="h-9 rounded-[4px]"
          disabled={exportando || carregando || !dados} onClick={() => void exportar()}>
          {exportando ? "Gerando planilha…" : "Exportar XLSX"}
        </Button>
        <Button type="button" className="h-9 rounded-[4px]" disabled={carregando} onClick={() => void buscar(filtros)}>
          {carregando ? "Buscando…" : "Buscar"}
        </Button>
      </div>

      {erro ? (
        <p role="alert" className="mt-4 rounded-[4px] bg-[#f8d7da] px-3 py-2 text-sm text-[#721c24]">{erro}</p>
      ) : null}

      {dados && !erro ? (
        dados.itens.length === 0 ? (
          <p className="mt-4 text-sm text-muted-foreground">Nenhuma cobrança no filtro atual.</p>
        ) : (
          <div className="mt-4 overflow-x-auto rounded-[4px] ring-1 ring-border">
            <table className="w-full min-w-[1100px] text-sm">
              <thead className="bg-[#F8F9FA] text-left text-xs uppercase tracking-wide text-muted-foreground dark:bg-muted/40">
                <tr>
                  <th className="px-3 py-2 font-medium">Vencimento</th>
                  <th className="px-3 py-2 font-medium">Competência</th>
                  {ehAdmin ? <th className="px-3 py-2 font-medium">Locador</th> : null}
                  <th className="px-3 py-2 font-medium">Imóvel</th>
                  <th className="px-3 py-2 font-medium">Tipo</th>
                  <th className="px-3 py-2 font-medium">Finalidade</th>
                  <th className="px-3 py-2 font-medium">Área (setor)</th>
                  <th className="px-3 py-2 font-medium">Locatário</th>
                  <th className="px-3 py-2 text-right font-medium">Valor</th>
                  <th className="px-3 py-2 text-right font-medium">CBS</th>
                  <th className="px-3 py-2 text-right font-medium">IBS</th>
                  <th className="px-3 py-2 text-right font-medium">Pago</th>
                  <th className="px-3 py-2 font-medium">Status</th>
                </tr>
              </thead>
              <tbody>
                {dados.itens.map((i) => (
                  <tr key={i.nfseId} className="border-t border-border">
                    <td className="px-3 py-2">{formatarData(i.vencimento)}</td>
                    <td className="px-3 py-2">{i.competencia}</td>
                    {ehAdmin ? <td className="px-3 py-2">{i.locadorNome}</td> : null}
                    <td className="px-3 py-2 font-medium">{i.imovelNome}</td>
                    <td className="px-3 py-2">{rotuloTipo(i.tipoImovel)}</td>
                    <td className="px-3 py-2">{i.finalidade ?? "—"}</td>
                    <td className="px-3 py-2">{i.areaSetor ?? "—"}</td>
                    <td className="px-3 py-2">{i.locatarioNome ?? "—"}</td>
                    <td className="px-3 py-2 text-right">{moeda(i.valorFaturado)}</td>
                    <td className="px-3 py-2 text-right">{moeda(i.cbs)}</td>
                    <td className="px-3 py-2 text-right">{moeda(i.ibs)}</td>
                    <td className="px-3 py-2 text-right">{i.valorPago === null ? "—" : moeda(i.valorPago)}</td>
                    <td className="px-3 py-2"><StatusBadge status={i.status} /></td>
                  </tr>
                ))}
              </tbody>
              {t ? (
                <tfoot>
                  <tr className="border-t-2 border-border bg-[#F8F9FA] font-semibold dark:bg-muted/40">
                    <td className="px-3 py-2" colSpan={ehAdmin ? 8 : 7}>
                      Total ({t.quantidade} {t.quantidade === 1 ? "cobrança" : "cobranças"})
                    </td>
                    <td className="px-3 py-2 text-right">{moeda(t.valorFaturado)}</td>
                    <td className="px-3 py-2 text-right">{moeda(t.cbs)}</td>
                    <td className="px-3 py-2 text-right">{moeda(t.ibs)}</td>
                    <td className="px-3 py-2 text-right">{moeda(t.valorPago)}</td>
                    <td className="px-3 py-2 text-xs font-normal text-muted-foreground">
                      Em aberto: {moeda(t.valorEmAberto)}
                    </td>
                  </tr>
                </tfoot>
              ) : null}
            </table>
          </div>
        )
      ) : null}
    </SecaoRelatorio>
  );
}

function Campo({ rotulo, htmlFor, children }: { rotulo: string; htmlFor: string; children: React.ReactNode }) {
  return (
    <div className="flex flex-col gap-1">
      <Label htmlFor={htmlFor} className="text-xs text-[#333] dark:text-foreground">{rotulo}</Label>
      {children}
    </div>
  );
}
