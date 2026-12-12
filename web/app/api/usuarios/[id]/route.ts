import { isUuid, isUuidError, requireUuidSegment } from "@/lib/api/ids";
import { proxyToApi } from "@/lib/api/proxy";
import { NextResponse } from "next/server";

function comCliente(seg: string, request: Request) {
  const clienteId = new URL(request.url).searchParams.get("clienteId");
  if (clienteId && !isUuid(clienteId)) {
    return null;
  }
  return `/api/usuarios/${seg}${clienteId ? `?clienteId=${encodeURIComponent(clienteId)}` : ""}`;
}

export async function GET(request: Request, { params }: { params: Promise<{ id: string }> }) {
  const seg = requireUuidSegment((await params).id);
  if (isUuidError(seg)) return seg;
  const path = comCliente(seg, request);
  if (!path) {
    return NextResponse.json({ erro: "Identificador inválido." }, { status: 400 });
  }
  return proxyToApi(path);
}

export async function PUT(request: Request, { params }: { params: Promise<{ id: string }> }) {
  const seg = requireUuidSegment((await params).id);
  if (isUuidError(seg)) return seg;
  const path = comCliente(seg, request);
  if (!path) {
    return NextResponse.json({ erro: "Identificador inválido." }, { status: 400 });
  }
  const body = await request.text();
  return proxyToApi(path, { method: "PUT", body });
}

export async function DELETE(request: Request, { params }: { params: Promise<{ id: string }> }) {
  const seg = requireUuidSegment((await params).id);
  if (isUuidError(seg)) return seg;
  const path = comCliente(seg, request);
  if (!path) {
    return NextResponse.json({ erro: "Identificador inválido." }, { status: 400 });
  }
  return proxyToApi(path, { method: "DELETE" });
}
