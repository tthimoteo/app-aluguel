import { NextResponse } from "next/server";
import { getApiUrl } from "@/lib/api/config";
import { getAccessTokenFromJar } from "@/lib/auth/cookies";

export async function POST(request: Request) {
  const token = await getAccessTokenFromJar();
  if (!token) {
    return NextResponse.json({ erro: "Não autenticado." }, { status: 401 });
  }

  const body = await request.text();
  const res = await fetch(`${getApiUrl()}/api/cobrancas/falhas.pdf`, {
    method: "POST",
    headers: {
      Authorization: `Bearer ${token}`,
      "Content-Type": "application/json",
    },
    body,
    cache: "no-store",
  });

  if (!res.ok) {
    const texto = await res.text();
    return new NextResponse(texto || null, {
      status: res.status,
      headers: { "Content-Type": res.headers.get("Content-Type") ?? "application/json" },
    });
  }

  const buffer = await res.arrayBuffer();
  return new NextResponse(buffer, {
    status: 200,
    headers: {
      "Content-Type": "application/pdf",
      "Content-Disposition": 'attachment; filename="cobrancas-nao-geradas.pdf"',
    },
  });
}
