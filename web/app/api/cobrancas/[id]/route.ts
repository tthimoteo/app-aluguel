import { isUuidError, requireUuidSegment } from "@/lib/api/ids";
import { proxyToApi } from "@/lib/api/proxy";

export async function GET(_request: Request, { params }: { params: Promise<{ id: string }> }) {
  const seg = requireUuidSegment((await params).id);
  if (isUuidError(seg)) return seg;
  return proxyToApi(`/api/cobrancas/${seg}`);
}

export async function DELETE(_request: Request, { params }: { params: Promise<{ id: string }> }) {
  const seg = requireUuidSegment((await params).id);
  if (isUuidError(seg)) return seg;
  return proxyToApi(`/api/cobrancas/${seg}`, { method: "DELETE" });
}
