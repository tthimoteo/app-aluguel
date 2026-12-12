import { isUuidError, requireUuidSegment } from "@/lib/api/ids";
import { proxyToApi } from "@/lib/api/proxy";

export async function POST(request: Request, { params }: { params: Promise<{ id: string }> }) {
  const seg = requireUuidSegment((await params).id);
  if (isUuidError(seg)) return seg;
  const body = await request.text();
  return proxyToApi(`/api/cobrancas/${seg}/pagamento`, { method: "POST", body });
}
