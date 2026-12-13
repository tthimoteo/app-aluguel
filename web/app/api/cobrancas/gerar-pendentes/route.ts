import { proxyToApi } from "@/lib/api/proxy";

export async function POST() {
  return proxyToApi("/api/cobrancas/gerar-pendentes", { method: "POST" });
}
