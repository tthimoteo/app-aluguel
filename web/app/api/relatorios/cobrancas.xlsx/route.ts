import { proxyArquivoApi } from "@/lib/api/proxy-arquivo";

export async function GET(request: Request) {
  const qs = new URL(request.url).searchParams.toString();
  return proxyArquivoApi(`/api/relatorios/cobrancas.xlsx${qs ? `?${qs}` : ""}`);
}
