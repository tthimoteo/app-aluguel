import { proxyToApi } from "@/lib/api/proxy";

export async function POST(request: Request, { params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  const clienteId = new URL(request.url).searchParams.get("clienteId");
  const body = await request.text();
  const path = `/api/usuarios/${id}/senha${clienteId ? `?clienteId=${encodeURIComponent(clienteId)}` : ""}`;
  return proxyToApi(path, { method: "POST", body });
}
