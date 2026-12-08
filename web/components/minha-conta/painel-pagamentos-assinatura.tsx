"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { toast } from "sonner";
import { StatusBadge } from "@/components/data/status-badge";
import { Button, buttonVariants } from "@/components/ui/button";
import { bff, BffError } from "@/lib/api/browser";
import type { AssinaturaAtual, PagamentoPlanoPix } from "@/lib/api/types";
import { formatarData, formatarMoeda } from "@/lib/format";
import { cn } from "@/lib/utils";

export function PainelPagamentosAssinatura({
  assinaturaInicial,
  pagamentosInicial,
}: {
  assinaturaInicial: AssinaturaAtual;
  pagamentosInicial: PagamentoPlanoPix[];
}) {
  const router = useRouter();
  const [assinatura, setAssinatura] = useState(assinaturaInicial);
  const [pagamentos, setPagamentos] = useState(pagamentosInicial);
  const [gerando, setGerando] = useState(false);

  const planoPago =
    assinatura.planoCodigo !== "TRIAL" &&
    assinatura.planoCodigo !== "PRO" &&
    Number(assinatura.valorMensal) > 0;

  async function atualizarLista() {
    const r = await bff.listarPagamentosAssinatura();
    setAssinatura(r.assinatura);
    setPagamentos(r.pagamentos);
  }

  async function gerarQrProximoVencimento() {
    setGerando(true);
    try {
      const r = await bff.gerarCobrancaProximoVencimento();
      toast.success(r.mensagem);
      router.push(`/minha-conta/pagamento-pix/${r.pagamentoId}`);
      router.refresh();
    } catch (e) {
      toast.error(e instanceof BffError ? e.message : "Não foi possível gerar o QR Code.");
      try {
        await atualizarLista();
      } catch {
        /* ignore */
      }
    } finally {
      setGerando(false);
    }
  }

  return (
    <div className="space-y-5">
      <section className="rounded-lg bg-card p-5 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h2 className="text-sm font-semibold">Assinatura vigente</h2>
            <p className="mt-1 text-sm text-muted-foreground">
              Plano <span className="font-medium text-foreground">{assinatura.planoNome}</span>
              {assinatura.valorMensal > 0
                ? ` · ${formatarMoeda(assinatura.valorMensal)} / ciclo de 30 dias`
                : null}
            </p>
            <dl className="mt-3 grid gap-2 text-sm sm:grid-cols-2">
              <div>
                <dt className="text-xs text-muted-foreground">Status</dt>
                <dd className="mt-0.5">
                  <StatusBadge status={assinatura.status} />
                </dd>
              </div>
              <div>
                <dt className="text-xs text-muted-foreground">Acesso até (ciclo pago)</dt>
                <dd className="mt-0.5 font-medium">
                  {assinatura.fimCicloPago ? formatarData(assinatura.fimCicloPago) : "—"}
                </dd>
              </div>
              <div>
                <dt className="text-xs text-muted-foreground">Próximo vencimento</dt>
                <dd className="mt-0.5 font-medium">
                  {assinatura.proximaCobranca ? formatarData(assinatura.proximaCobranca) : "—"}
                </dd>
              </div>
            </dl>
          </div>
          <div className="flex flex-wrap gap-2">
            {planoPago ? (
              <Button
                type="button"
                className="h-9 rounded-[4px]"
                disabled={gerando || assinatura.cancelamentoPendente}
                onClick={() => void gerarQrProximoVencimento()}
              >
                {gerando ? "Gerando…" : "Gerar QR Code do próximo vencimento"}
              </Button>
            ) : null}
            <Link
              href="/minha-conta"
              className={cn(buttonVariants({ variant: "secondary" }), "h-9 rounded-[4px]")}
            >
              Voltar à Minha Conta
            </Link>
          </div>
        </div>
        {!planoPago ? (
          <p className="mt-4 text-xs text-muted-foreground">
            Cobrança PIX de renovação aplica-se aos planos Básico, Intermediário e Avançado. No Trial,
            contrate um plano em Minha Conta; o Pro é sob consulta com a Lucrare.
          </p>
        ) : (
          <p className="mt-4 text-xs text-muted-foreground">
            Após o PIX, o próximo vencimento é contado a partir da data de vencimento do ciclo (30 dias),
            mesmo se o pagamento for feito depois. Há 7 dias de tolerância após o vencimento sem pagamento;
            depois disso o acesso fica restrito até a regularização.
          </p>
        )}
      </section>

      <section className="rounded-lg bg-card p-5 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border">
        <h2 className="mb-1 text-sm font-semibold">Histórico de pagamentos</h2>
        <p className="mb-4 text-xs text-muted-foreground">
          Pagamentos do plano SaaS (PIX). Clique em um pendente para ver o QR Code.
        </p>

        {pagamentos.length === 0 ? (
          <p className="text-sm text-muted-foreground">Nenhum pagamento registrado ainda.</p>
        ) : (
          <>
            <div className="hidden overflow-x-auto md:block">
              <table className="w-full min-w-[640px] text-left text-sm">
                <thead>
                  <tr className="border-b border-border text-xs text-muted-foreground">
                    <th className="px-2 py-2 font-medium">Data</th>
                    <th className="px-2 py-2 font-medium">Plano</th>
                    <th className="px-2 py-2 font-medium">Valor</th>
                    <th className="px-2 py-2 font-medium">Status</th>
                    <th className="px-2 py-2 font-medium">Vencimento</th>
                    <th className="px-2 py-2 font-medium">Pago em</th>
                    <th className="px-2 py-2 font-medium" />
                  </tr>
                </thead>
                <tbody>
                  {pagamentos.map((p) => (
                    <tr key={p.id} className="border-b border-border/70">
                      <td className="px-2 py-2.5">
                        {formatarData(p.dataPagamento ?? p.dataVencimento)}
                      </td>
                      <td className="px-2 py-2.5">{p.planoNome}</td>
                      <td className="px-2 py-2.5">{formatarMoeda(p.valor)}</td>
                      <td className="px-2 py-2.5">
                        <StatusBadge status={p.status} />
                      </td>
                      <td className="px-2 py-2.5">{formatarData(p.dataVencimento)}</td>
                      <td className="px-2 py-2.5">
                        {p.dataPagamento ? formatarData(p.dataPagamento) : "—"}
                      </td>
                      <td className="px-2 py-2.5 text-right">
                        {p.status.toLowerCase() === "pendente" ? (
                          <Link
                            href={`/minha-conta/pagamento-pix/${p.id}`}
                            className="font-medium text-primary hover:underline"
                          >
                            Ver QR Code
                          </Link>
                        ) : null}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <ul className="space-y-3 md:hidden">
              {pagamentos.map((p) => (
                <li
                  key={p.id}
                  className="rounded-[4px] border border-border bg-[#F8F9FA] p-3 dark:bg-muted/40"
                >
                  <div className="flex items-start justify-between gap-2">
                    <div>
                      <p className="font-medium">{p.planoNome}</p>
                      <p className="text-sm text-muted-foreground">{formatarMoeda(p.valor)}</p>
                    </div>
                    <StatusBadge status={p.status} />
                  </div>
                  <p className="mt-2 text-xs text-muted-foreground">
                    Vencimento {formatarData(p.dataVencimento)}
                    {p.dataPagamento ? ` · Pago em ${formatarData(p.dataPagamento)}` : null}
                  </p>
                  {p.status.toLowerCase() === "pendente" ? (
                    <Link
                      href={`/minha-conta/pagamento-pix/${p.id}`}
                      className="mt-2 inline-block text-sm font-medium text-primary hover:underline"
                    >
                      Ver QR Code
                    </Link>
                  ) : null}
                </li>
              ))}
            </ul>
          </>
        )}
      </section>
    </div>
  );
}
