import { NextResponse } from "next/server";
import { getApiUrl } from "@/lib/api/config";
import { uuidPathSegment } from "@/lib/api/ids";
import { proxyToApi } from "@/lib/api/proxy";
import { contentLengthExcede, MAX_CERTIFICADO_A1_BYTES } from "@/lib/api/upload-limits";
import { getAccessTokenFromJar } from "@/lib/auth/cookies";

export async function GET(_request: Request, { params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  const seg = uuidPathSegment(id);
  if (!seg) {
    return NextResponse.json({ erro: "Identificador inválido." }, { status: 400 });
  }
  return proxyToApi(`/api/clientes/${seg}/certificado`);
}

/** Encaminha multipart (arquivo + senha) sem forçar Content-Type JSON. */
export async function POST(request: Request, { params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  const seg = uuidPathSegment(id);
  if (!seg) {
    return NextResponse.json({ erro: "Identificador inválido." }, { status: 400 });
  }

  const token = await getAccessTokenFromJar();
  if (!token) {
    return NextResponse.json({ erro: "Não autenticado." }, { status: 401 });
  }

  if (contentLengthExcede(request, MAX_CERTIFICADO_A1_BYTES + 64 * 1024)) {
    return NextResponse.json(
      { erro: "Certificado excede o tamanho máximo permitido (5 MB)." },
      { status: 413 },
    );
  }

  const form = await request.formData();
  const arquivo = form.get("arquivo");
  if (arquivo instanceof File && arquivo.size > MAX_CERTIFICADO_A1_BYTES) {
    return NextResponse.json(
      { erro: "Certificado excede o tamanho máximo permitido (5 MB)." },
      { status: 413 },
    );
  }

  const res = await fetch(`${getApiUrl()}/api/clientes/${seg}/certificado`, {
    method: "POST",
    headers: {
      Accept: "application/json",
      Authorization: `Bearer ${token}`,
    },
    body: form,
    cache: "no-store",
  });

  const texto = await res.text();
  return new NextResponse(texto || null, {
    status: res.status,
    headers: { "Content-Type": res.headers.get("Content-Type") ?? "application/json" },
  });
}
