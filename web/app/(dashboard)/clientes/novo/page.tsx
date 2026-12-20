import Link from "next/link";
import { redirect } from "next/navigation";
import { FormularioNovoCliente } from "@/components/clientes/formulario-novo-cliente";
import { PageHeader } from "@/components/data/page-header";
import { api } from "@/lib/api/server";
import { requireSession, temPerfil } from "@/lib/auth/session";

export default async function NovoClientePage() {
  const usuario = await requireSession();
  if (!temPerfil(usuario, "Administrador")) redirect("/inicio");

  const planos = await api.planos();

  return (
    <div>
      <p className="mb-3">
        <Link href="/clientes" className="text-sm font-medium text-primary hover:text-primary/80">
          ← Locadores
        </Link>
      </p>
      <PageHeader
        titulo="Novo locador"
        descricao="Cadastro manual pelo Administrador, com alocação imediata de plano (incluindo limites do Pro)."
      />
      <FormularioNovoCliente planos={planos} />
    </div>
  );
}
