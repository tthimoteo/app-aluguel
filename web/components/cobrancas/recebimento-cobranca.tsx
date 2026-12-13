"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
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
import { Label } from "@/components/ui/label";
import { bff, BffError } from "@/lib/api/browser";
import { mascaraMoeda, moedaParaInput, parseMoeda } from "@/lib/format";

function hojeIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
}

async function baixarPdf(url: string, nomeArquivo: string): Promise<boolean> {
  try {
    const res = await fetch(url, { cache: "no-store", credentials: "same-origin" });
    if (!res.ok) return false;
    const blob = await res.blob();
    const obj = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = obj;
    a.download = nomeArquivo;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(obj);
    return true;
  } catch {
    return false;
  }
}

export function RecebimentoCobranca({
  cobrancaId,
  competencia,
  valorFaturado,
}: {
  cobrancaId: string;
  competencia: string;
  valorFaturado: number;
}) {
  const router = useRouter();
  const [aberto, setAberto] = useState(false);
  const [pending, setPending] = useState(false);
  const [dataPagamento, setDataPagamento] = useState(hojeIso());
  const [valorTxt, setValorTxt] = useState(moedaParaInput(valorFaturado));

  async function onConfirmar() {
    const valor = parseMoeda(valorTxt);
    if (!Number.isFinite(valor) || valor <= 0) {
      toast.error("Informe um valor pago válido.");
      return;
    }
    if (!dataPagamento) {
      toast.error("Informe a data do pagamento.");
      return;
    }

    setPending(true);
    try {
      const atualizada = await bff.registrarPagamentoCobranca(cobrancaId, {
        dataPagamento,
        valorPago: valor,
      });
      const sufixo = competencia.replaceAll("/", "-");
      if (atualizada.temRecibo) {
        await baixarPdf(`/api/cobrancas/${cobrancaId}/recibo.pdf`, `recibo-${sufixo}.pdf`);
      }
      if (atualizada.temPdfNfse) {
        await new Promise((r) => setTimeout(r, 350));
        await baixarPdf(`/api/cobrancas/${cobrancaId}/nfse.pdf`, `nfse-${sufixo}.pdf`);
      }
      toast.success("Pagamento registrado.");
      setAberto(false);
      router.refresh();
    } catch (e) {
      toast.error(e instanceof BffError ? e.message : "Não foi possível registrar o pagamento.");
    } finally {
      setPending(false);
    }
  }

  return (
    <>
      <Button type="button" className="h-8 rounded-[4px] px-3" onClick={() => setAberto(true)}>
        Recebimento
      </Button>
      <Dialog open={aberto} onOpenChange={setAberto}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Registrar recebimento</DialogTitle>
            <DialogDescription>
              Competência {competencia}. Confirme a data e o valor recebido.
            </DialogDescription>
          </DialogHeader>
          <div className="grid gap-3 px-6 py-4">
            <div className="flex flex-col gap-1.5">
              <Label htmlFor={`data-recebimento-${cobrancaId}`}>Data do pagamento</Label>
              <Input
                id={`data-recebimento-${cobrancaId}`}
                type="date"
                value={dataPagamento}
                onChange={(e) => setDataPagamento(e.target.value)}
                className="h-10 rounded-[4px]"
              />
            </div>
            <div className="flex flex-col gap-1.5">
              <Label htmlFor={`valor-recebimento-${cobrancaId}`}>Valor pago</Label>
              <Input
                id={`valor-recebimento-${cobrancaId}`}
                value={valorTxt}
                onChange={(e) => setValorTxt(mascaraMoeda(e.target.value))}
                className="h-10 rounded-[4px]"
              />
            </div>
          </div>
          <DialogFooter>
            <Button type="button" variant="outline" className="h-9 rounded-[4px]" onClick={() => setAberto(false)}>
              Voltar
            </Button>
            <Button type="button" className="h-9 rounded-[4px]" disabled={pending} onClick={() => void onConfirmar()}>
              {pending ? "Registrando…" : "Confirmar"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}
