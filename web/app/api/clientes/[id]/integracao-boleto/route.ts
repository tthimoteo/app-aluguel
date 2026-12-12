import { isUuidError, requireUuidSegment } from "@/lib/api/ids";
import { proxyToApi } from "@/lib/api/proxy";

export async function GET(_request: Request, { params }: { params: Promise<{ id: string }> }) {
  const seg = requireUuidSegment((await params).id);
  if (isUuidError(seg)) return seg;
  return proxyToApi(`/api/clientes/${seg}/integracao-boleto`);
}

export async function PUT(request: Request, { params }: { params: Promise<{ id: string }> }) {
  const seg = requireUuidSegment((await params).id);
  if (isUuidError(seg)) return seg;
  const body = await request.text();
  return proxyToApi(`/api/clientes/${seg}/integracao-boleto`, {
    method: "PUT",
    body,
  });
}
