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
import { bff, BffError } from "@/lib/api/browser";

type Falha = {
  imovelNome: string;
  inquilinoNome: string;
  competencia: string;
  motivo: string;
};

type Resultado = {
  geradas: number;
  falhas: Falha[];
};

export function GerarPendentesButton() {
  const router = useRouter();
  const [confirmar, setConfirmar] = useState(false);
  const [resultado, setResultado] = useState<Resultado | null>(null);
  const [pending, setPending] = useState(false);

  async function executar() {
    setConfirmar(false);
    setPending(true);
    try {
      const dados = await bff.gerarCobrancasPendentes();
      setResultado(dados);
    } catch (e) {
      toast.error(e instanceof BffError ? e.message : "Não foi possível gerar as cobranças pendentes.");
    } finally {
      setPending(false);
    }
  }

  async function fecharResultado() {
    const falhas = resultado?.falhas ?? [];
    setResultado(null);
    if (falhas.length > 0) {
      try {
        const res = await fetch("/api/cobrancas/falhas.pdf", {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ falhas }),
          cache: "no-store",
        });
        if (!res.ok) throw new Error("pdf");
        const blob = await res.blob();
        const obj = URL.createObjectURL(blob);
        const a = document.createElement("a");
        a.href = obj;
        a.download = "cobrancas-nao-geradas.pdf";
        document.body.appendChild(a);
        a.click();
        a.remove();
        URL.revokeObjectURL(obj);
      } catch {
        toast.error("As cobranças foram processadas, mas o PDF das falhas não pôde ser gerado.");
      }
    }
    router.refresh();
  }

  return (
    <>
      <Button
        type="button"
        variant="outline"
        className="h-9 rounded-[4px] px-4"
        disabled={pending}
        onClick={() => setConfirmar(true)}
      >
        {pending ? "Gerando cobranças…" : "Gerar todas cobranças pendentes"}
      </Button>

      <Dialog open={confirmar} onOpenChange={setConfirmar}>
        <DialogContent showCloseButton={false}>
          <DialogHeader>
            <DialogTitle>Gerar cobranças pendentes</DialogTitle>
            <DialogDescription>
              Todas as cobranças pendentes na data atual serão geradas. O processo pode levar alguns minutos.
              Clique em OK para executar ou voltar para cancelar.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button type="button" variant="outline" className="h-9 rounded-[4px]" onClick={() => setConfirmar(false)}>
              Voltar
            </Button>
            <Button type="button" className="h-9 rounded-[4px]" onClick={() => void executar()}>
              OK
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={resultado !== null} onOpenChange={(open) => { if (!open) void fecharResultado(); }}>
        <DialogContent showCloseButton={false}>
          <DialogHeader>
            <DialogTitle>Geração de cobranças</DialogTitle>
            <DialogDescription>
              {resultado && resultado.falhas.length === 0
                ? `Todas as cobranças foram geradas com sucesso. ${resultado.geradas} cobrança(s) gerada(s).`
                : "Algumas cobranças não foram geradas. Confira o imóvel, o inquilino e o motivo."}
            </DialogDescription>
          </DialogHeader>
          {resultado && resultado.falhas.length > 0 ? (
            <ul className="space-y-3 px-6 py-4 text-sm">
              {resultado.falhas.map((f, i) => (
                <li key={`${f.imovelNome}-${f.competencia}-${i}`} className="rounded-md border border-border p-3">
                  <p className="font-semibold">{f.imovelNome}</p>
                  <p>Inquilino: {f.inquilinoNome || "—"}</p>
                  <p>Competência: {f.competencia}</p>
                  <p className="text-muted-foreground">{f.motivo}</p>
                </li>
              ))}
            </ul>
          ) : null}
          <DialogFooter>
            <Button type="button" className="h-9 rounded-[4px]" onClick={() => void fecharResultado()}>
              OK
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}
