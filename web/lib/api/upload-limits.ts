/** Limites de upload no BFF (bytes). */
export const MAX_ANEXO_CONTRATO_BYTES = 10 * 1024 * 1024;
export const MAX_CERTIFICADO_A1_BYTES = 5 * 1024 * 1024;

export function contentLengthExcede(request: Request, maxBytes: number): boolean {
  const raw = request.headers.get("content-length");
  if (!raw) return false;
  const n = Number(raw);
  return Number.isFinite(n) && n > maxBytes;
}
