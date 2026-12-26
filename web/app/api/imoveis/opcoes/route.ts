import { proxyToApi } from "@/lib/api/proxy";

export async function GET(request: Request) {
  const clienteId = new URL(request.url).searchParams.get("clienteId") ?? "";
  return proxyToApi(`/api/imoveis/opcoes?clienteId=${encodeURIComponent(clienteId)}`);
}
