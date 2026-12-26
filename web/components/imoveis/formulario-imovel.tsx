"use client";

import Link from "next/link";
import { useEffect, useState, type FormEvent, type ReactNode } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";
import {
  CamposEndereco,
  enderecoDeApi,
  enderecoObrigatorioPreenchido,
  enderecoParaApi,
  enderecoVazio,
  selectClass,
  type EnderecoFormulario,
} from "@/components/imoveis/campos-endereco";
import { StatusBadge } from "@/components/data/status-badge";
import { SeletorOpcaoExtensivel } from "@/components/imoveis/seletor-opcao-extensivel";
import { Button, buttonVariants } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { bff, BffError, type NovoImovelInput } from "@/lib/api/browser";
import type { Imovel, OpcoesImovel } from "@/lib/api/types";
import type { ClienteOpcao } from "@/lib/clientes-acesso";
import { cn } from "@/lib/utils";

const TIPOS: { valor: NovoImovelInput["tipo"]; rotulo: string }[] = [
  { valor: "Residencial", rotulo: "Residencial" },
  { valor: "Comercial", rotulo: "Comercial" },
  { valor: "Galpao", rotulo: "Galpão" },
  { valor: "Sala", rotulo: "Sala" },
  { valor: "Outro", rotulo: "Outro" },
];

/** Valores iniciais de Finalidade e Área (setor); o locador pode cadastrar outros. */
export const OPCOES_IMOVEL_PADRAO: OpcoesImovel = {
  finalidades: ["Loja", "Galpão", "Estoque", "Loja + Estoque"],
  areasSetor: ["Térreo", "Galeria", "1º andar"],
};

export function FormularioImovel({
  clientes = [],
  clienteInicial = "",
  imovel,
  embutido = false,
}: {
  clientes?: ClienteOpcao[];
  clienteInicial?: string;
  imovel?: Imovel;
  embutido?: boolean;
}) {
  const router = useRouter();
  const edicao = Boolean(imovel);
  const [pending, setPending] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [clienteId, setClienteId] = useState(imovel?.clienteId ?? clienteInicial);
  const [endereco, setEndereco] = useState<EnderecoFormulario>(() =>
    imovel ? enderecoDeApi(imovel.endereco) : enderecoVazio(),
  );
  const [tipo, setTipo] = useState<string>(imovel?.tipo ?? "Residencial");
  const [finalidade, setFinalidade] = useState(imovel?.finalidade ?? "");
  const [areaSetor, setAreaSetor] = useState(imovel?.areaSetor ?? "");
  const [opcoes, setOpcoes] = useState<OpcoesImovel>(OPCOES_IMOVEL_PADRAO);
  const comercial = tipo !== "Residencial";
  const clienteOpcoes = imovel?.clienteId ?? clienteId;

  useEffect(() => {
    if (!comercial || !clienteOpcoes) return;
    let cancelado = false;
    bff
      .opcoesImovel(clienteOpcoes)
      .then((o) => {
        if (!cancelado) setOpcoes(o);
      })
      .catch(() => {
        if (!cancelado) setOpcoes(OPCOES_IMOVEL_PADRAO);
      });
    return () => {
      cancelado = true;
    };
  }, [comercial, clienteOpcoes]);

  async function onSubmit(ev: FormEvent<HTMLFormElement>) {
    ev.preventDefault();
    setErro(null);
    if (!enderecoObrigatorioPreenchido(endereco)) {
      setErro("Preencha o endereço completo: CEP, logradouro, número, bairro, cidade e UF.");
      return;
    }

    const form = new FormData(ev.currentTarget);
    const tipoApi = TIPOS.some((t) => t.valor === tipo) ? (tipo as NovoImovelInput["tipo"]) : "Residencial";
    const enderecoApi = enderecoParaApi(endereco);
    const finalidadeApi = comercial ? finalidade.trim() || null : null;
    const areaSetorApi = comercial ? areaSetor.trim() || null : null;

    setPending(true);
    try {
      if (edicao && imovel) {
        await bff.atualizarImovel(imovel.id, {
          nome: String(form.get("nome") ?? "").trim(),
          tipo: tipoApi,
          numeroIptu: textoOuNulo(form.get("numeroIptu")),
          numeroMatricula: textoOuNulo(form.get("numeroMatricula")),
          finalidade: finalidadeApi,
          areaSetor: areaSetorApi,
          status: form.get("status") === "Inativo" ? "Inativo" : "Ativo",
          endereco: enderecoApi,
        });
        setOpcoes((o) => incluirOpcoes(o, finalidadeApi, areaSetorApi));
        toast.success("Imóvel atualizado.");
        router.refresh();
      } else {
        const dados: NovoImovelInput = {
          clienteId: String(form.get("clienteId") ?? clienteId),
          nome: String(form.get("nome") ?? "").trim(),
          tipo: tipoApi,
          numeroIptu: textoOuNulo(form.get("numeroIptu")),
          numeroMatricula: textoOuNulo(form.get("numeroMatricula")),
          finalidade: finalidadeApi,
          areaSetor: areaSetorApi,
          endereco: enderecoApi,
        };
        await bff.criarImovel(dados);
        toast.success("Imóvel incluído.");
        router.push(`/imoveis?clienteId=${encodeURIComponent(dados.clienteId)}`);
        router.refresh();
      }
    } catch (e) {
      setErro(
        e instanceof BffError || e instanceof Error
          ? e.message
          : edicao
            ? "Não foi possível atualizar o imóvel."
            : "Não foi possível incluir o imóvel.",
      );
    } finally {
      setPending(false);
    }
  }

  return (
    <form
      onSubmit={(ev) => void onSubmit(ev)}
      className={
        embutido
          ? ""
          : "max-w-3xl rounded-lg bg-card p-6 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border"
      }
    >
      {edicao && imovel ? (
        <div className="mb-4 flex flex-wrap items-start justify-between gap-3">
          <div>
            <h2 className="text-xl font-semibold">{imovel.nome}</h2>
            <p className="mt-1 text-sm text-muted-foreground">Cadastro do imóvel (UC003). Altere os dados e salve.</p>
          </div>
          <StatusBadge status={imovel.status} />
        </div>
      ) : null}

      <div className="grid gap-4 sm:grid-cols-2">
        {!edicao ? (
          <Campo rotulo="Locador" htmlFor="clienteId" classe="sm:col-span-2">
            <select
              id="clienteId"
              name="clienteId"
              required
              value={clienteId}
              onChange={(e) => setClienteId(e.target.value)}
              className={selectClass}
              data-cliente-inicial={clienteInicial}
            >
              {clientes.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.nome}
                  {c.detalhe ? ` (${c.detalhe})` : ""}
                </option>
              ))}
            </select>
          </Campo>
        ) : null}

        <Campo rotulo="Nome" htmlFor="nome">
          <Input
            id="nome"
            name="nome"
            required
            maxLength={150}
            defaultValue={imovel?.nome ?? ""}
            className="h-10 rounded-[4px]"
          />
        </Campo>
        <Campo rotulo="Tipo" htmlFor="tipo">
          <select
            id="tipo"
            name="tipo"
            required
            value={tipo}
            onChange={(e) => setTipo(e.target.value)}
            className={selectClass}
          >
            {TIPOS.map((t) => (
              <option key={t.valor} value={t.valor}>
                {t.rotulo}
              </option>
            ))}
          </select>
        </Campo>
        <Campo rotulo="Nr. IPTU" htmlFor="numeroIptu">
          <Input
            id="numeroIptu"
            name="numeroIptu"
            maxLength={30}
            defaultValue={imovel?.numeroIptu ?? ""}
            className="h-10 rounded-[4px]"
          />
        </Campo>
        <Campo rotulo="Nr. Matrícula" htmlFor="numeroMatricula">
          <Input
            id="numeroMatricula"
            name="numeroMatricula"
            maxLength={30}
            defaultValue={imovel?.numeroMatricula ?? ""}
            className="h-10 rounded-[4px]"
          />
        </Campo>
        {comercial ? (
          <>
            <SeletorOpcaoExtensivel
              id={edicao ? "finalidade-edicao" : "finalidade"}
              rotulo="Finalidade"
              rotuloNovo="Cadastrar nova finalidade"
              opcoes={opcoes.finalidades}
              valor={finalidade}
              onChange={setFinalidade}
            />
            <SeletorOpcaoExtensivel
              id={edicao ? "area-setor-edicao" : "area-setor"}
              rotulo="Área (setor)"
              rotuloNovo="Cadastrar nova área (setor)"
              opcoes={opcoes.areasSetor}
              valor={areaSetor}
              onChange={setAreaSetor}
            />
            {clienteOpcoes ? (
              <p className="-mt-2 text-xs text-muted-foreground sm:col-span-2">
                <Link
                  href={`/imoveis/opcoes?clienteId=${encodeURIComponent(clienteOpcoes)}`}
                  className="font-medium text-primary hover:text-primary/80"
                >
                  Gerenciar finalidades e áreas
                </Link>{" "}
                (incluir, editar ou remover tipos deste locador).
              </p>
            ) : null}
          </>
        ) : null}
        {edicao ? (
          <Campo rotulo="Status" htmlFor="status">
            <select
              id="status"
              name="status"
              required
              defaultValue={imovel?.status === "Inativo" ? "Inativo" : "Ativo"}
              className={selectClass}
            >
              <option value="Ativo">Ativo</option>
              <option value="Inativo">Inativo</option>
            </select>
          </Campo>
        ) : null}
      </div>

      <h3 className="mt-6 mb-3 text-sm font-semibold">Endereço</h3>
      <CamposEndereco
        idPrefix={edicao ? "imovel-edicao" : "imovel"}
        value={endereco}
        onChange={setEndereco}
        obrigatorio
      />

      {erro ? (
        <p className="mt-4 rounded-[4px] bg-[#f8d7da] px-3 py-2 text-sm text-[#721c24]" role="alert">
          {erro}
        </p>
      ) : null}

      <div className="mt-6 flex flex-wrap gap-2">
        <Button type="submit" disabled={pending} className="h-9 rounded-[4px] px-4">
          {pending ? "Salvando…" : "Salvar"}
        </Button>
        {!edicao ? (
          <Link
            href={clienteId ? `/imoveis?clienteId=${encodeURIComponent(clienteId)}` : "/imoveis"}
            className={cn(
              buttonVariants({ variant: "secondary" }),
              "h-9 rounded-[4px] bg-[#95A5A6] px-4 text-white hover:bg-[#7F8C8D]",
            )}
          >
            Cancelar
          </Link>
        ) : null}
      </div>
    </form>
  );
}

function Campo({
  rotulo,
  htmlFor,
  children,
  classe,
}: {
  rotulo: string;
  htmlFor: string;
  children: ReactNode;
  classe?: string;
}) {
  return (
    <div className={cn("flex flex-col gap-1.5", classe)}>
      <Label htmlFor={htmlFor} className="text-[#333] dark:text-foreground">
        {rotulo}
      </Label>
      {children}
    </div>
  );
}

function incluirOpcoes(o: OpcoesImovel, finalidade: string | null, areaSetor: string | null): OpcoesImovel {
  const semDuplicar = (lista: string[], v: string | null) =>
    v && !lista.some((x) => x.toLowerCase() === v.toLowerCase()) ? [...lista, v] : lista;
  return {
    finalidades: semDuplicar(o.finalidades, finalidade),
    areasSetor: semDuplicar(o.areasSetor, areaSetor),
  };
}

function textoOuNulo(valor: FormDataEntryValue | null): string | null {
  const s = String(valor ?? "").trim();
  return s.length ? s : null;
}
