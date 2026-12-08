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

const REGIMES = [
  { valor: "SimplesNacional", rotulo: "Simples Nacional" },
  { valor: "LucroPresumido", rotulo: "Lucro Presumido" },
  { valor: "LucroReal", rotulo: "Lucro Real" },
  { valor: "Mei", rotulo: "MEI" },
] as const;

const NFSE_PADRAO = {
  cTribNac: "990301",
  cIndOp: "020201",
  cClassTrib: "200027",
} as const;

function validarCodigoNfse6(valor: string, rotulo: string, padrao: string): string | null {
  const digitos = valor.replace(/\D/g, "");
  if (!digitos) return null;
  if (digitos.length !== 6) {
    return `${rotulo} deve ter 6 dígitos (padrão recomendado: ${padrao}).`;
  }
  return null;
}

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
  const [inscricaoMunicipal, setInscricaoMunicipal] = useState("");
  const [email, setEmail] = useState("");
  const [telefone, setTelefone] = useState("");
  const [endereco, setEndereco] = useState<EnderecoFormulario>(enderecoVazio());

  const [cnaePrincipal, setCnaePrincipal] = useState("");
  const [codigoServico, setCodigoServico] = useState<string>(NFSE_PADRAO.cTribNac);
  const [codigoIndicadorOperacao, setCodigoIndicadorOperacao] = useState<string>(NFSE_PADRAO.cIndOp);
  const [classificacaoTributaria, setClassificacaoTributaria] = useState<string>(NFSE_PADRAO.cClassTrib);
  const [regimeTributario, setRegimeTributario] = useState("");
  const [arquivoCert, setArquivoCert] = useState<File | null>(null);
  const [senhaCert, setSenhaCert] = useState("");

  const planoSelecionado = useMemo(
    () => planos.find((p) => p.id === planoId) ?? null,
    [planos, planoId],
  );
  const personalizado = ehPlanoPersonalizado(planoSelecionado);
  const mostraNfse = personalizado ? permiteNfse : Boolean(planoSelecionado?.permiteNfse);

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

    if (mostraNfse) {
      const erroFiscal =
        validarCodigoNfse6(codigoServico, "cTribNac", NFSE_PADRAO.cTribNac) ??
        validarCodigoNfse6(codigoIndicadorOperacao, "cIndOp", NFSE_PADRAO.cIndOp) ??
        validarCodigoNfse6(classificacaoTributaria, "cClassTrib", NFSE_PADRAO.cClassTrib);
      if (erroFiscal) {
        setErro(erroFiscal);
        toast.error(erroFiscal);
        return;
      }
      if (arquivoCert && !senhaCert.trim()) {
        setErro("Informe a senha do certificado A1.");
        toast.error("Informe a senha do certificado A1.");
        return;
      }
      if (!arquivoCert && senhaCert.trim()) {
        setErro("Selecione o arquivo PFX/P12 do certificado A1.");
        toast.error("Selecione o arquivo PFX/P12 do certificado A1.");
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
      cnaePrincipal: mostraNfse ? cnaePrincipal.trim() || null : null,
      codigoServico: mostraNfse ? codigoServico.replace(/\D/g, "") || null : null,
      codigoIndicadorOperacao: mostraNfse ? codigoIndicadorOperacao.replace(/\D/g, "") || null : null,
      classificacaoTributaria: mostraNfse ? classificacaoTributaria.replace(/\D/g, "") || null : null,
      regimeTributario: mostraNfse ? regimeTributario.trim() || null : null,
    };

    if (tipoPessoa === "PF") {
      dados.nome = nome.trim() || null;
      dados.cpf = cpf.replace(/\D/g, "") || null;
    } else {
      dados.razaoSocial = razaoSocial.trim() || null;
      dados.nomeFantasia = nomeFantasia.trim() || null;
      dados.cnpj = cnpj.replace(/\D/g, "") || null;
      dados.inscricaoMunicipal = inscricaoMunicipal.trim() || null;
    }

    setPending(true);
    try {
      const criado = await bff.criarCliente(dados);
      if (mostraNfse && arquivoCert && senhaCert.trim()) {
        try {
          await bff.enviarCertificado(criado.id, arquivoCert, senhaCert);
          toast.success("Cliente cadastrado e certificado A1 enviado.");
        } catch (e) {
          toast.success("Cliente cadastrado.");
          toast.error(
            e instanceof BffError
              ? `Certificado não enviado: ${e.message}`
              : "Cliente criado, mas o certificado A1 não foi enviado.",
          );
        }
      } else {
        toast.success("Cliente cadastrado.");
      }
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
          <Campo rotulo="Inscrição municipal" htmlFor="inscricaoMunicipal">
            <Input
              id="inscricaoMunicipal"
              value={inscricaoMunicipal}
              onChange={(e) => setInscricaoMunicipal(e.target.value)}
              className="h-10 rounded-[4px]"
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

      {mostraNfse ? (
        <section className="rounded-[4px] border border-border bg-muted/20 p-4">
          <h3 className="mb-1 text-sm font-semibold">Dados para emissão de NFS-e</h3>
          <p className="mb-4 text-xs text-muted-foreground">
            Exigidos pelo plano {planoSelecionado?.nome} (emissão de NFS-e habilitada). A senha do certificado nunca
            é exibida após o envio.
          </p>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            <Campo rotulo="CNAE" htmlFor="cnaePrincipal">
              <Input
                id="cnaePrincipal"
                placeholder="Ex.: 6821801"
                value={cnaePrincipal}
                onChange={(e) => setCnaePrincipal(e.target.value)}
                className="h-10 rounded-[4px]"
              />
            </Campo>
            <Campo rotulo="cTribNac (tributação nacional)" htmlFor="codigoServico">
              <Input
                id="codigoServico"
                inputMode="numeric"
                maxLength={6}
                placeholder={NFSE_PADRAO.cTribNac}
                value={codigoServico}
                onChange={(e) => setCodigoServico(e.target.value.replace(/\D/g, "").slice(0, 6))}
                className="h-10 rounded-[4px]"
              />
            </Campo>
            <Campo rotulo="cIndOp (indicação da operação)" htmlFor="codigoIndicadorOperacao">
              <Input
                id="codigoIndicadorOperacao"
                inputMode="numeric"
                maxLength={6}
                placeholder={NFSE_PADRAO.cIndOp}
                value={codigoIndicadorOperacao}
                onChange={(e) => setCodigoIndicadorOperacao(e.target.value.replace(/\D/g, "").slice(0, 6))}
                className="h-10 rounded-[4px]"
              />
            </Campo>
            <Campo rotulo="cClassTrib (classificação tributária)" htmlFor="classificacaoTributaria">
              <Input
                id="classificacaoTributaria"
                inputMode="numeric"
                maxLength={6}
                placeholder={NFSE_PADRAO.cClassTrib}
                value={classificacaoTributaria}
                onChange={(e) => setClassificacaoTributaria(e.target.value.replace(/\D/g, "").slice(0, 6))}
                className="h-10 rounded-[4px]"
              />
            </Campo>
            <Campo rotulo="Regime Tributário" htmlFor="regimeTributario">
              <select
                id="regimeTributario"
                value={regimeTributario}
                onChange={(e) => setRegimeTributario(e.target.value)}
                className={selectClass}
              >
                <option value="">Selecione</option>
                {REGIMES.map((r) => (
                  <option key={r.valor} value={r.valor}>
                    {r.rotulo}
                  </option>
                ))}
              </select>
            </Campo>
          </div>
          <p className="mt-2 text-xs text-muted-foreground">
            Padrão recomendado: cTribNac {NFSE_PADRAO.cTribNac} · cIndOp {NFSE_PADRAO.cIndOp} · cClassTrib{" "}
            {NFSE_PADRAO.cClassTrib} (6 dígitos cada).
          </p>

          <div className="mt-5 rounded-[4px] border border-border bg-[#F8F9FA] p-4 dark:bg-muted/40">
            <p className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
              Certificado digital A1
            </p>
            <p className="mt-2 text-sm text-muted-foreground">
              Opcional no cadastro. Se informar arquivo e senha, o certificado é enviado após criar o cliente.
            </p>
            <div className="mt-3 grid gap-4 sm:grid-cols-2">
              <Campo rotulo="Arquivo PFX/P12" htmlFor="certificadoArquivo">
                <Input
                  id="certificadoArquivo"
                  type="file"
                  accept=".pfx,.p12,application/x-pkcs12"
                  className="h-10 rounded-[4px] pt-1.5"
                  onChange={(e) => setArquivoCert(e.target.files?.[0] ?? null)}
                />
              </Campo>
              <Campo rotulo="Senha do certificado" htmlFor="certificadoSenha">
                <Input
                  id="certificadoSenha"
                  type="password"
                  autoComplete="new-password"
                  value={senhaCert}
                  onChange={(e) => setSenhaCert(e.target.value)}
                  className="h-10 rounded-[4px]"
                  placeholder="Senha do PFX"
                />
              </Campo>
            </div>
          </div>
        </section>
      ) : null}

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
