import { PageHeader } from "@/components/data/page-header";
import { PainelPagamentosAssinatura } from "@/components/minha-conta/painel-pagamentos-assinatura";
import { api } from "@/lib/api/server";
import { requireSession, temPerfil } from "@/lib/auth/session";
import { redirect } from "next/navigation";

export default async function PagamentosAssinaturaPage() {
  const usuario = await requireSession();
  if (!temPerfil(usuario, "Gestor")) redirect("/inicio");

  const dados = await api.listarPagamentosAssinatura();
  if (!dados) {
    return (
      <div>
        <PageHeader
          titulo="Pagamentos do plano"
          descricao="Nenhuma assinatura encontrada para o cliente da sessão."
        />
      </div>
    );
  }

  return (
    <div>
      <PageHeader
        titulo="Pagamentos do plano"
        descricao="Consulte os pagamentos realizados e gere o QR Code PIX do próximo vencimento (ciclo de 30 dias)."
      />
      <PainelPagamentosAssinatura
        assinaturaInicial={dados.assinatura}
        pagamentosInicial={dados.pagamentos}
      />
    </div>
  );
}
