import { proxyArquivoApi } from "@/lib/api/proxy-arquivo";

export async function GET(request: Request) {
  const url = new URL(request.url);
  const qs = url.searchParams.toString();
  return proxyArquivoApi(`/api/cobrancas/listagem.pdf${qs ? `?${qs}` : ""}`);
}
