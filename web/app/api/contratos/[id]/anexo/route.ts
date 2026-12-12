import { NextResponse } from "next/server";
import { getApiUrl } from "@/lib/api/config";
import { uuidPathSegment } from "@/lib/api/ids";
import { contentLengthExcede, MAX_ANEXO_CONTRATO_BYTES } from "@/lib/api/upload-limits";
import { getAccessTokenFromJar } from "@/lib/auth/cookies";

/** Encaminha multipart (anexo PDF) para a API .NET sem forçar Content-Type JSON. */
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

  if (contentLengthExcede(request, MAX_ANEXO_CONTRATO_BYTES)) {
    return NextResponse.json({ erro: "Anexo excede o tamanho máximo permitido (10 MB)." }, { status: 413 });
  }

  const contentType = request.headers.get("content-type") ?? "";
  const body = await request.arrayBuffer();
  if (body.byteLength > MAX_ANEXO_CONTRATO_BYTES) {
    return NextResponse.json({ erro: "Anexo excede o tamanho máximo permitido (10 MB)." }, { status: 413 });
  }

  const res = await fetch(`${getApiUrl()}/api/contratos/${seg}/anexo`, {
    method: "POST",
    headers: {
      Accept: "application/json",
      Authorization: `Bearer ${token}`,
      "Content-Type": contentType,
    },
    body,
    cache: "no-store",
  });

  const texto = await res.text();
  return new NextResponse(texto || null, {
    status: res.status,
    headers: { "Content-Type": res.headers.get("Content-Type") ?? "application/json" },
  });
}

/** Download do PDF do contrato (stream da API .NET). */
export async function GET(_request: Request, { params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  const seg = uuidPathSegment(id);
  if (!seg) {
    return NextResponse.json({ erro: "Identificador inválido." }, { status: 400 });
  }

  const token = await getAccessTokenFromJar();
  if (!token) {
    return NextResponse.json({ erro: "Não autenticado." }, { status: 401 });
  }

  const res = await fetch(`${getApiUrl()}/api/contratos/${seg}/anexo`, {
    method: "GET",
    headers: {
      Authorization: `Bearer ${token}`,
    },
    cache: "no-store",
  });

  if (!res.ok) {
    const texto = await res.text();
    return new NextResponse(texto || null, {
      status: res.status,
      headers: { "Content-Type": res.headers.get("Content-Type") ?? "application/json" },
    });
  }

  const headers = new Headers();
  const contentType = res.headers.get("Content-Type");
  const disposition = res.headers.get("Content-Disposition");
  if (contentType) headers.set("Content-Type", contentType);
  if (disposition) headers.set("Content-Disposition", disposition);
  headers.set("Cache-Control", "private, no-store");

  return new NextResponse(res.body, { status: 200, headers });
}
