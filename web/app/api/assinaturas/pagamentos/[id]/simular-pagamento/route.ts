import { NextResponse } from "next/server";
import { uuidPathSegment } from "@/lib/api/ids";
import { proxyToApi } from "@/lib/api/proxy";

/** Simulação de liquidação PIX — apenas em desenvolvimento local. */
export async function POST(_request: Request, { params }: { params: Promise<{ id: string }> }) {
  if (process.env.NODE_ENV === "production") {
    return NextResponse.json({ erro: "Não disponível." }, { status: 404 });
  }

  const { id } = await params;
  const seg = uuidPathSegment(id);
  if (!seg) {
    return NextResponse.json({ erro: "Identificador inválido." }, { status: 400 });
  }

  return proxyToApi(`/api/assinaturas/pagamentos/${seg}/simular-pagamento`, { method: "POST" });
}
