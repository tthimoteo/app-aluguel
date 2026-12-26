import { proxyToApi } from "@/lib/api/proxy";

export async function GET(request: Request) {
  const clienteId = new URL(request.url).searchParams.get("clienteId") ?? "";
  return proxyToApi(`/api/imoveis/opcoes?clienteId=${encodeURIComponent(clienteId)}`);
}

export async function POST(request: Request) {
  const body = await request.text();
  return proxyToApi("/api/imoveis/opcoes", { method: "POST", body });
}
