"use client";

import { useState } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";

export function ExtrairListagemButton({
  clienteId,
  imovelId,
  pagamento,
  dataInicio,
  dataFim,
}: {
  clienteId?: string;
  imovelId?: string;
  pagamento?: string;
  dataInicio?: string;
  dataFim?: string;
}) {
  const [baixando, setBaixando] = useState(false);

  async function extrair() {
    setBaixando(true);
    try {
      const qs = new URLSearchParams();
      if (clienteId) qs.set("clienteId", clienteId);
      if (imovelId) qs.set("imovelId", imovelId);
      if (pagamento && pagamento !== "todos") qs.set("pagamento", pagamento);
      if (dataInicio) qs.set("dataInicio", dataInicio);
      if (dataFim) qs.set("dataFim", dataFim);
      const query = qs.toString();
      const res = await fetch(`/api/cobrancas/listagem.pdf${query ? `?${query}` : ""}`);
      if (!res.ok) throw new Error("pdf");
      const blob = await res.blob();
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = "listagem-cobrancas.pdf";
      a.click();
      URL.revokeObjectURL(url);
    } catch {
      toast.error("Não foi possível gerar o PDF da listagem.");
    } finally {
      setBaixando(false);
    }
  }

  return (
    <Button type="button" variant="outline" className="h-10 rounded-[4px] px-4" disabled={baixando} onClick={extrair}>
      {baixando ? "Gerando PDF..." : "Extrair listagem"}
    </Button>
  );
}
