import { isUuid, isUuidError, requireUuidSegment } from "@/lib/api/ids";
import { proxyToApi } from "@/lib/api/proxy";
import { NextResponse } from "next/server";

export async function POST(request: Request, { params }: { params: Promise<{ id: string }> }) {
  const seg = requireUuidSegment((await params).id);
  if (isUuidError(seg)) return seg;
  const clienteId = new URL(request.url).searchParams.get("clienteId");
  if (clienteId && !isUuid(clienteId)) {
    return NextResponse.json({ erro: "Identificador inválido." }, { status: 400 });
  }
  const body = await request.text();
  const path = `/api/usuarios/${seg}/senha${clienteId ? `?clienteId=${encodeURIComponent(clienteId)}` : ""}`;
  return proxyToApi(path, { method: "POST", body });
}
