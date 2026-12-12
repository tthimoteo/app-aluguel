import { NextResponse } from "next/server";

/** GUID/UUID no formato canônico com hífens (compatível com .NET Guid). */
const UUID_RE =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export function isUuid(value: string): boolean {
  return UUID_RE.test(value);
}

/** Valida e codifica o segmento de rota antes de encaminhar à API .NET. */
export function uuidPathSegment(id: string): string | null {
  if (!isUuid(id)) return null;
  return encodeURIComponent(id);
}

/** Retorna o segmento codificado ou uma resposta 400. */
export function requireUuidSegment(id: string): string | NextResponse {
  const seg = uuidPathSegment(id);
  if (!seg) {
    return NextResponse.json({ erro: "Identificador inválido." }, { status: 400 });
  }
  return seg;
}

export function isUuidError(value: string | NextResponse): value is NextResponse {
  return typeof value !== "string";
}
