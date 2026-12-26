import { isUuidError, requireUuidSegment } from "@/lib/api/ids";
import { proxyToApi } from "@/lib/api/proxy";

type Params = { params: Promise<{ opcaoId: string }> };

export async function PUT(request: Request, { params }: Params) {
  const seg = requireUuidSegment((await params).opcaoId);
  if (isUuidError(seg)) return seg;
  const body = await request.text();
  return proxyToApi(`/api/imoveis/opcoes/${seg}`, { method: "PUT", body });
}

export async function DELETE(_request: Request, { params }: Params) {
  const seg = requireUuidSegment((await params).opcaoId);
  if (isUuidError(seg)) return seg;
  return proxyToApi(`/api/imoveis/opcoes/${seg}`, { method: "DELETE" });
}
