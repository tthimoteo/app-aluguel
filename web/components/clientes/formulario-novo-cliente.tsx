"use client";

import Link from "next/link";
import { useMemo, useState, type FormEvent, type ReactNode } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";
import {
  CamposEndereco,
  enderecoParaApi,
  enderecoVazio,
  selectClass,
  type EnderecoFormulario,
} from "@/components/imoveis/campos-endereco";
import { Button, buttonVariants } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { bff, BffError, type NovoClienteInput } from "@/lib/api/browser";
import type { Plano } from "@/lib/api/types";
import { mascaraCpfCnpj, mascaraTelefone } from "@/lib/format";
import { ehPlanoPersonalizado, precoRotulo } from "@/lib/planos";
import { cn } from "@/lib/utils";

export function FormularioNovoCliente({ planos }: { planos: Plano[] }) {
  const router = useRouter();
  const [pending, setPending] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [tipoPessoa, setTipoPessoa] = useState<"PF" | "PJ">("PF");
  const [planoId, setPlanoId] = useState(planos[0]?.id ?? "");
  const [maxImoveis, setMaxImoveis] = useState("5");
  const [permiteNfse, setPermiteNfse] = useState(false);
  const [nome, setNome] = useState("");
  const [cpf, setCpf] = useState("");
  const [razaoSocial, setRazaoSocial] = useState("");
  const [nomeFantasia, setNomeFantasia] = useState("");
  const [cnpj, setCnpj] = useState("");
  const [email, setEmail] = useState("");
  const [telefone, setTelefone] = useState("");
  const [endereco, setEndereco] = useState<EnderecoFormulario>(enderecoVazio());

  const planoSelecionado = useMemo(
    () => planos.find((p) => p.id === planoId) ?? null,
    [planos, planoId],
  );
  const personalizado = ehPlanoPersonalizado(planoSelecionado);

  async function onSubmit(ev: FormEvent<HTMLFormElement>) {
    ev.preventDefault();
    setErro(null);

    if (!planoId) {
      setErro("Selecione um plano para o cliente.");
      return;
    }
    if (personalizado) {
      const max = Number.parseInt(maxImoveis, 10);
      if (!Number.isFinite(max) || max < 1) {
        setErro("Informe a quantidade máxima de imóveis (mínimo 1) para o plano Personalizado.");
        return;
      }
    }

    const dados: NovoClienteInput = {
      tipoPessoa,
      planoId,
      planoMaxImoveis: personalizado ? Number.parseInt(maxImoveis, 10) : null,
      planoPermiteNfse: personalizado ? permiteNfse : null,
      telefone: telefone.replace(/\D/g, "") || null,
      email: email.trim() || null,
      endereco: enderecoParaApi(endereco),
    };

    if (tipoPessoa === "PF") {
      dados.nome = nome.trim() || null;
      dados.cpf = cpf.replace(/\D/g, "") || null;
    } else {
      dados.razaoSocial = razaoSocial.trim() || null;
      dados.nomeFantasia = nomeFantasia.trim() || null;
      dados.cnpj = cnpj.replace(/\D/g, "") || null;
    }

    setPending(true);
    try {
      const criado = await bff.criarCliente(dados);
      toast.success("Cliente cadastrado.");
      router.push(`/clientes/${criado.id}`);
      router.refresh();
    } catch (e) {
      const msg = e instanceof BffError ? e.message : "Não foi possível cadastrar o cliente.";
      setErro(msg);
      toast.error(msg);
    } finally {
      setPending(false);
    }
  }

  return (
    <form
      onSubmit={onSubmit}
      className="space-y-5 rounded-lg bg-card p-5 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border"
    >
      <section className="grid gap-4 sm:grid-cols-2">
        <Campo rotulo="Tipo de pessoa" htmlFor="tipoPessoa">
          <select
            id="tipoPessoa"
            className={selectClass}
            value={tipoPessoa}
            onChange={(e) => setTipoPessoa(e.target.value as "PF" | "PJ")}
          >
            <option value="PF">Pessoa física</option>
            <option value="PJ">Pessoa jurídica</option>
          </select>
        </Campo>
        <Campo rotulo="Plano" htmlFor="planoId">
          <select
            id="planoId"
            className={selectClass}
            value={planoId}
            onChange={(e) => setPlanoId(e.target.value)}
            required
          >
            {planos.map((p) => (
              <option key={p.id} value={p.id}>
                {p.nome} — {precoRotulo(p)}
              </option>
            ))}
          </select>
        </Campo>
      </section>

      {personalizado ? (
        <section className="grid gap-4 rounded-[4px] border border-border bg-muted/30 p-4 sm:grid-cols-2">
          <Campo rotulo="Máximo de imóveis" htmlFor="maxImoveis">
            <Input
              id="maxImoveis"
              type="number"
              min={1}
              value={maxImoveis}
              onChange={(e) => setMaxImoveis(e.target.value)}
              className="h-10 rounded-[4px]"
              required
            />
          </Campo>
          <div className="flex items-end pb-1">
            <label className="flex items-center gap-2 text-sm">
              <input
                type="checkbox"
                checked={permiteNfse}
                onChange={(e) => setPermiteNfse(e.target.checked)}
                className="size-4 rounded border-border accent-primary"
              />
              Permitir emissão de NFS-e
            </label>
          </div>
        </section>
      ) : null}

      {tipoPessoa === "PF" ? (
        <section className="grid gap-4 sm:grid-cols-2">
          <Campo rotulo="Nome" htmlFor="nome">
            <Input
              id="nome"
              value={nome}
              onChange={(e) => setNome(e.target.value)}
              className="h-10 rounded-[4px]"
              required
            />
          </Campo>
          <Campo rotulo="CPF" htmlFor="cpf">
            <Input
              id="cpf"
              value={cpf}
              onChange={(e) => setCpf(mascaraCpfCnpj(e.target.value))}
              className="h-10 rounded-[4px]"
              required
            />
          </Campo>
        </section>
      ) : (
        <section className="grid gap-4 sm:grid-cols-2">
          <Campo rotulo="Razão social" htmlFor="razaoSocial">
            <Input
              id="razaoSocial"
              value={razaoSocial}
              onChange={(e) => setRazaoSocial(e.target.value)}
              className="h-10 rounded-[4px]"
              required
            />
          </Campo>
          <Campo rotulo="Nome fantasia" htmlFor="nomeFantasia">
            <Input
              id="nomeFantasia"
              value={nomeFantasia}
              onChange={(e) => setNomeFantasia(e.target.value)}
              className="h-10 rounded-[4px]"
            />
          </Campo>
          <Campo rotulo="CNPJ" htmlFor="cnpj">
            <Input
              id="cnpj"
              value={cnpj}
              onChange={(e) => setCnpj(mascaraCpfCnpj(e.target.value))}
              className="h-10 rounded-[4px]"
              required
            />
          </Campo>
        </section>
      )}

      <section className="grid gap-4 sm:grid-cols-2">
        <Campo rotulo="E-mail" htmlFor="email">
          <Input
            id="email"
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            className="h-10 rounded-[4px]"
          />
        </Campo>
        <Campo rotulo="Telefone" htmlFor="telefone">
          <Input
            id="telefone"
            value={telefone}
            onChange={(e) => setTelefone(mascaraTelefone(e.target.value))}
            className="h-10 rounded-[4px]"
          />
        </Campo>
      </section>

      <section>
        <h3 className="mb-3 text-sm font-semibold">Endereço</h3>
        <CamposEndereco value={endereco} onChange={setEndereco} />
      </section>

      {erro ? <p className="text-sm text-destructive">{erro}</p> : null}

      <div className="flex flex-wrap justify-end gap-2">
        <Link href="/clientes" className={cn(buttonVariants({ variant: "secondary" }), "h-9 rounded-[4px]")}>
          Cancelar
        </Link>
        <Button type="submit" disabled={pending} className="h-9 rounded-[4px] px-5">
          {pending ? "Salvando…" : "Cadastrar cliente"}
        </Button>
      </div>
    </form>
  );
}

function Campo({
  rotulo,
  htmlFor,
  children,
}: {
  rotulo: string;
  htmlFor: string;
  children: ReactNode;
}) {
  return (
    <div className="space-y-1.5">
      <Label htmlFor={htmlFor}>{rotulo}</Label>
      {children}
    </div>
  );
}
