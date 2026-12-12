import { isUuidError, requireUuidSegment } from "@/lib/api/ids";
import { proxyArquivoApi } from "@/lib/api/proxy-arquivo";

export async function GET(_request: Request, { params }: { params: Promise<{ id: string }> }) {
  const seg = requireUuidSegment((await params).id);
  if (isUuidError(seg)) return seg;
  return proxyArquivoApi(`/api/cobrancas/${seg}/recibo.pdf`);
}
