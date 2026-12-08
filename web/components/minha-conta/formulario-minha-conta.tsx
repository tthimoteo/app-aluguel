"use client";

import { useRouter } from "next/navigation";
import { useMemo, useState, type FormEvent, type ReactNode } from "react";
import { toast } from "sonner";
import {
  CamposEndereco,
  enderecoDeApi,
  enderecoParaApi,
  selectClass,
  type EnderecoFormulario,
} from "@/components/imoveis/campos-endereco";
import { StatusBadge } from "@/components/data/status-badge";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { IntegracaoBoletoForm } from "@/components/minha-conta/integracao-boleto-form";
import { bff, BffError, type AtualizacaoClienteInput } from "@/lib/api/browser";
import type {
  AssinaturaAtual,
  AuthMe,
  CertificadoDigital,
  Cliente,
  IntegracaoBoletoCliente,
  Plano,
  ProvedorBoleto,
} from "@/lib/api/types";
import { formatarCpfCnpj, formatarData, mascaraTelefone } from "@/lib/format";
import { beneficiosDoPlano, ehPlanoPersonalizado, precoRotulo, tipoMudancaPlano } from "@/lib/planos";
import { cn } from "@/lib/utils";

const REGIMES = [
  { valor: "SimplesNacional", rotulo: "Simples Nacional" },
  { valor: "LucroPresumido", rotulo: "Lucro Presumido" },
  { valor: "LucroReal", rotulo: "Lucro Real" },
  { valor: "Mei", rotulo: "MEI" },
] as const;

/** Padrão recomendado para emissão NFS-e (SEFIN Nacional). */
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

export function FormularioMinhaConta({
  me,
  cliente: clienteInicial,
  planos,
  certificado: certificadoInicial,
  boletoProvedores = [],
  integracaoBoleto = null,
  assinatura: assinaturaInicial = null,
  variante = "minha-conta",
}: {
  me: AuthMe;
  cliente: Cliente;
  planos: Plano[];
  certificado: CertificadoDigital | null;
  /** Catálogo expansível de bancos/APIs de boleto (só usado se o plano permite cobrança). */
  boletoProvedores?: ProvedorBoleto[];
  integracaoBoleto?: IntegracaoBoletoCliente | null;
  assinatura?: AssinaturaAtual | null;
  /** Admin edita qualquer cliente e aplica plano sem fluxo de pagamento. */
  variante?: "minha-conta" | "admin";
}) {
  const router = useRouter();
  const ehAdmin = variante === "admin";
  const [cliente, setCliente] = useState(clienteInicial);
  const [certificado, setCertificado] = useState(certificadoInicial);
  const [endereco, setEndereco] = useState<EnderecoFormulario>(enderecoDeApi(clienteInicial.endereco));
  const [nome, setNome] = useState(clienteInicial.nome ?? "");
  const [dataNascimento, setDataNascimento] = useState(clienteInicial.dataNascimento?.slice(0, 10) ?? "");
  const [razaoSocial, setRazaoSocial] = useState(clienteInicial.razaoSocial ?? "");
  const [nomeFantasia, setNomeFantasia] = useState(clienteInicial.nomeFantasia ?? "");
  const [inscricaoMunicipal, setInscricaoMunicipal] = useState(clienteInicial.inscricaoMunicipal ?? "");
  const [email, setEmail] = useState(clienteInicial.email ?? "");
  const [telefone, setTelefone] = useState(clienteInicial.telefone ? mascaraTelefone(clienteInicial.telefone) : "");
  const [cnaePrincipal, setCnaePrincipal] = useState(clienteInicial.cnaePrincipal ?? "");
  const [codigoServico, setCodigoServico] = useState(
    clienteInicial.codigoServico ?? NFSE_PADRAO.cTribNac,
  );
  const [codigoIndicadorOperacao, setCodigoIndicadorOperacao] = useState(
    clienteInicial.codigoIndicadorOperacao ?? NFSE_PADRAO.cIndOp,
  );
  const [classificacaoTributaria, setClassificacaoTributaria] = useState(
    clienteInicial.classificacaoTributaria ?? NFSE_PADRAO.cClassTrib,
  );
  const [regimeTributario, setRegimeTributario] = useState(clienteInicial.regimeTributario ?? "");
  const [statusCliente, setStatusCliente] = useState<"Ativo" | "Inativo" | "Bloqueado">(
    clienteInicial.status === "Inativo" || clienteInicial.status === "Bloqueado"
      ? clienteInicial.status
      : "Ativo",
  );
  const [pending, setPending] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [planoModal, setPlanoModal] = useState<Plano | null>(null);
  const [maxImoveisPersonalizado, setMaxImoveisPersonalizado] = useState("5");
  const [permiteNfsePersonalizado, setPermiteNfsePersonalizado] = useState(false);
  const [aplicandoPlano, setAplicandoPlano] = useState(false);
  const [contratandoPix, setContratandoPix] = useState(false);
  const [assinatura, setAssinatura] = useState<AssinaturaAtual | null>(assinaturaInicial);
  const [cancelando, setCancelando] = useState(false);

  const [arquivoCert, setArquivoCert] = useState<File | null>(null);
  const [senhaCert, setSenhaCert] = useState("");
  const [enviandoCert, setEnviandoCert] = useState(false);

  function sincronizarCampos(c: Cliente) {
    setNome(c.nome ?? "");
    setDataNascimento(c.dataNascimento?.slice(0, 10) ?? "");
    setRazaoSocial(c.razaoSocial ?? "");
    setNomeFantasia(c.nomeFantasia ?? "");
    setInscricaoMunicipal(c.inscricaoMunicipal ?? "");
    setEmail(c.email ?? "");
    setTelefone(c.telefone ? mascaraTelefone(c.telefone) : "");
    setCnaePrincipal(c.cnaePrincipal ?? "");
    setCodigoServico(c.codigoServico ?? NFSE_PADRAO.cTribNac);
    setCodigoIndicadorOperacao(c.codigoIndicadorOperacao ?? NFSE_PADRAO.cIndOp);
    setClassificacaoTributaria(c.classificacaoTributaria ?? NFSE_PADRAO.cClassTrib);
    setRegimeTributario(c.regimeTributario ?? "");
    setEndereco(enderecoDeApi(c.endereco));
    if (c.status === "Inativo" || c.status === "Bloqueado" || c.status === "Ativo") {
      setStatusCliente(c.status);
    }
  }

  const planoVigente = useMemo(
    () => planos.find((p) => p.id === cliente.planoId) ?? null,
    [planos, cliente.planoId],
  );
  const vigentePersonalizado = ehPlanoPersonalizado(planoVigente);
  const mostraNfse = vigentePersonalizado
    ? Boolean(cliente.planoPermiteNfse)
    : Boolean(planoVigente?.permiteNfse);
  /** Boleto só em Avançado/Pro (`permiteBoleto`); NFS-e pode existir sem boleto. */
  const mostraBoleto = Boolean(planoVigente?.permiteBoleto);
  const ehPj = cliente.tipoPessoa === "PJ";

  async function onSubmit(ev: FormEvent<HTMLFormElement>) {
    ev.preventDefault();
    setErro(null);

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
    }

    setPending(true);

    const dados: AtualizacaoClienteInput = {
      planoId: cliente.planoId,
      telefone: telefone.replace(/\D/g, "") || null,
      email: email.trim() || null,
      endereco: enderecoParaApi(endereco),
      cnaePrincipal: mostraNfse ? cnaePrincipal.trim() || null : cliente.cnaePrincipal,
      codigoServico: mostraNfse ? codigoServico.replace(/\D/g, "") || null : cliente.codigoServico,
      codigoIndicadorOperacao: mostraNfse
        ? codigoIndicadorOperacao.replace(/\D/g, "") || null
        : cliente.codigoIndicadorOperacao,
      classificacaoTributaria: mostraNfse
        ? classificacaoTributaria.replace(/\D/g, "") || null
        : cliente.classificacaoTributaria,
      regimeTributario: mostraNfse ? regimeTributario.trim() || null : cliente.regimeTributario,
    };
    if (ehAdmin) dados.status = statusCliente;

    if (ehPj) {
      dados.razaoSocial = razaoSocial.trim() || null;
      dados.nomeFantasia = nomeFantasia.trim() || null;
      dados.inscricaoMunicipal = inscricaoMunicipal.trim() || null;
    } else {
      dados.nome = nome.trim() || null;
      dados.dataNascimento = dataNascimento.trim() || null;
    }

    try {
      const atualizado = await bff.atualizarCliente(cliente.id, dados);
      setCliente(atualizado);
      sincronizarCampos(atualizado);
      toast.success(ehAdmin ? "Cliente atualizado." : "Dados da conta atualizados.");
      router.refresh();
    } catch (e) {
      const msg = e instanceof BffError ? e.message : "Não foi possível salvar.";
      setErro(msg);
      toast.error(msg);
    } finally {
      setPending(false);
    }
  }

  async function onEnviarCertificado() {
    if (!arquivoCert) {
      toast.error("Selecione o arquivo PFX/P12 do certificado A1.");
      return;
    }
    if (!senhaCert.trim()) {
      toast.error("Informe a senha do certificado.");
      return;
    }
    setEnviandoCert(true);
    try {
      const dto = await bff.enviarCertificado(cliente.id, arquivoCert, senhaCert);
      setCertificado(dto);
      setArquivoCert(null);
      setSenhaCert("");
      toast.success("Certificado A1 enviado com sucesso.");
      router.refresh();
    } catch (e) {
      toast.error(e instanceof BffError ? e.message : "Falha ao enviar o certificado.");
    } finally {
      setEnviandoCert(false);
    }
  }

  function onCliquePlano(plano: Plano) {
    if (plano.id === cliente.planoId && !ehPlanoPersonalizado(plano)) return;
    if (ehPlanoPersonalizado(plano)) {
      setMaxImoveisPersonalizado(String(cliente.planoMaxImoveis ?? 5));
      setPermiteNfsePersonalizado(Boolean(cliente.planoPermiteNfse));
    }
    setPlanoModal(plano);
  }

  async function onAplicarPlano(plano: Plano) {
    const personalizado = ehPlanoPersonalizado(plano);
    let max: number | null = null;
    if (personalizado) {
      max = Number.parseInt(maxImoveisPersonalizado, 10);
      if (!Number.isFinite(max) || max < 1) {
        toast.error("Informe a quantidade máxima de imóveis (mínimo 1) para o plano Personalizado.");
        return;
      }
    }

    setAplicandoPlano(true);
    try {
      const atualizado = await bff.atualizarCliente(cliente.id, {
        planoId: plano.id,
        planoMaxImoveis: personalizado ? max : null,
        planoPermiteNfse: personalizado ? permiteNfsePersonalizado : null,
        nome: cliente.nome,
        dataNascimento: cliente.dataNascimento,
        razaoSocial: cliente.razaoSocial,
        nomeFantasia: cliente.nomeFantasia,
        inscricaoMunicipal: cliente.inscricaoMunicipal,
        cnaePrincipal: cliente.cnaePrincipal,
        codigoServico: cliente.codigoServico,
        codigoIndicadorOperacao: cliente.codigoIndicadorOperacao,
        classificacaoTributaria: cliente.classificacaoTributaria,
        regimeTributario: cliente.regimeTributario,
        telefone: cliente.telefone,
        email: cliente.email,
        endereco: enderecoParaApi(enderecoDeApi(cliente.endereco)),
      });
      setCliente(atualizado);
      setPlanoModal(null);
      toast.success(`Plano ${plano.nome} aplicado ao cliente.`);
      router.refresh();
    } catch (e) {
      toast.error(e instanceof BffError ? e.message : "Não foi possível alterar o plano.");
    } finally {
      setAplicandoPlano(false);
    }
  }

  async function onContratarViaPix(plano: Plano) {
    if (plano.valorMensal == null) {
      toast.info("O plano Pro é sob consulta. Entre em contato com a Lucrare.");
      return;
    }
    setContratandoPix(true);
    try {
      const resultado = await bff.contratarPlano(plano.id);
      setPlanoModal(null);
      if (resultado.operacao === "DowngradeAgendado") {
        toast.success(resultado.mensagem);
        try {
          setAssinatura(await bff.assinaturaAtual());
        } catch {
          /* ignore */
        }
        router.refresh();
        return;
      }
      if (!resultado.pagamentoId) {
        toast.error("Cobrança PIX não foi gerada.");
        return;
      }
      router.push(`/minha-conta/pagamento-pix/${resultado.pagamentoId}`);
    } catch (e) {
      toast.error(e instanceof BffError ? e.message : "Não foi possível alterar o plano.");
    } finally {
      setContratandoPix(false);
    }
  }

  async function onCancelarAssinatura() {
    if (
      !window.confirm(
        "Cancelar a assinatura? Você mantém acesso até o fim do período já pago; depois o login será bloqueado. Sem estorno.",
      )
    ) {
      return;
    }
    setCancelando(true);
    try {
      const r = await bff.cancelarAssinatura();
      toast.success(r.mensagem);
      setAssinatura(await bff.assinaturaAtual());
      router.refresh();
    } catch (e) {
      toast.error(e instanceof BffError ? e.message : "Não foi possível cancelar a assinatura.");
    } finally {
      setCancelando(false);
    }
  }

  async function onRevogarCancelamento() {
    setCancelando(true);
    try {
      const r = await bff.revogarCancelamentoAssinatura();
      setAssinatura(r);
      toast.success("Cancelamento revogado. A renovação mensal permanece ativa.");
      router.refresh();
    } catch (e) {
      toast.error(e instanceof BffError ? e.message : "Não foi possível revogar o cancelamento.");
    } finally {
      setCancelando(false);
    }
  }

  const mudancaModal = planoModal ? tipoMudancaPlano(planoVigente, planoModal) : null;

  return (
    <>
      <form onSubmit={(ev) => void onSubmit(ev)} className="space-y-4">
        {!ehAdmin ? (
          <section className="rounded-lg bg-card p-5 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border">
            <h3 className="mb-1 text-sm font-semibold">Usuário</h3>
            <p className="mb-4 text-xs text-muted-foreground">Identidade da sessão (somente leitura).</p>
            <dl className="grid gap-3 text-sm sm:grid-cols-2">
              <Linha rotulo="Nome" valor={me.nome} />
              <Linha rotulo="E-mail" valor={me.email} />
              <Linha
                rotulo="Perfil"
                valor={
                  <span className="flex flex-wrap gap-1">
                    {me.roles.map((r) => (
                      <StatusBadge key={r} status={r} />
                    ))}
                  </span>
                }
              />
              <Linha rotulo="Status do cliente" valor={<StatusBadge status={cliente.status} />} />
            </dl>
          </section>
        ) : (
          <section className="rounded-lg bg-card p-5 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border">
            <h3 className="mb-1 text-sm font-semibold">Situação do cliente</h3>
            <p className="mb-4 text-xs text-muted-foreground">
              Status operacional (Ativo, Inativo ou Bloqueado). O plano vigente é gerenciado na seção de assinatura
              abaixo.
            </p>
            <div className="grid gap-4 sm:grid-cols-2">
              <Campo rotulo="Status" htmlFor="statusCliente">
                <select
                  id="statusCliente"
                  name="statusCliente"
                  value={statusCliente}
                  onChange={(e) => setStatusCliente(e.target.value as "Ativo" | "Inativo" | "Bloqueado")}
                  className={selectClass}
                >
                  <option value="Ativo">Ativo</option>
                  <option value="Inativo">Inativo</option>
                  <option value="Bloqueado">Bloqueado</option>
                </select>
              </Campo>
              <dl className="grid gap-3 text-sm content-start">
                <Linha
                  rotulo="Plano vigente"
                  valor={planoVigente?.nome ?? "Nenhum plano vinculado"}
                />
                <Linha rotulo="Tipo" valor={cliente.tipoPessoa === "PJ" ? "Pessoa jurídica" : "Pessoa física"} />
              </dl>
            </div>
          </section>
        )}

        <section className="rounded-lg bg-card p-5 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border">
          <h3 className="mb-1 text-sm font-semibold">Dados cadastrais do cliente</h3>
          <p className="mb-4 text-xs text-muted-foreground">
            Locador / emitente. CPF/CNPJ e tipo de pessoa não podem ser alterados.
          </p>
          <div className="grid gap-4 sm:grid-cols-2">
            {ehPj ? (
              <>
                <Campo rotulo="Razão social" htmlFor="razaoSocial">
                  <Input
                    id="razaoSocial"
                    name="razaoSocial"
                    required
                    value={razaoSocial}
                    onChange={(e) => setRazaoSocial(e.target.value)}
                    className="h-10 rounded-[4px]"
                  />
                </Campo>
                <Campo rotulo="Nome fantasia" htmlFor="nomeFantasia">
                  <Input
                    id="nomeFantasia"
                    name="nomeFantasia"
                    value={nomeFantasia}
                    onChange={(e) => setNomeFantasia(e.target.value)}
                    className="h-10 rounded-[4px]"
                  />
                </Campo>
                <Campo rotulo="CNPJ" htmlFor="cnpj">
                  <Input
                    id="cnpj"
                    readOnly
                    value={formatarCpfCnpj(cliente.cnpj ?? "")}
                    className="h-10 rounded-[4px] bg-muted/40"
                  />
                </Campo>
                <Campo rotulo="Inscrição municipal" htmlFor="inscricaoMunicipal">
                  <Input
                    id="inscricaoMunicipal"
                    name="inscricaoMunicipal"
                    value={inscricaoMunicipal}
                    onChange={(e) => setInscricaoMunicipal(e.target.value)}
                    className="h-10 rounded-[4px]"
                  />
                </Campo>
              </>
            ) : (
              <>
                <Campo rotulo="Nome" htmlFor="nome">
                  <Input
                    id="nome"
                    name="nome"
                    required
                    value={nome}
                    onChange={(e) => setNome(e.target.value)}
                    className="h-10 rounded-[4px]"
                  />
                </Campo>
                <Campo rotulo="CPF" htmlFor="cpf">
                  <Input
                    id="cpf"
                    readOnly
                    value={formatarCpfCnpj(cliente.cpf ?? "")}
                    className="h-10 rounded-[4px] bg-muted/40"
                  />
                </Campo>
                <Campo rotulo="Data de nascimento" htmlFor="dataNascimento">
                  <Input
                    id="dataNascimento"
                    name="dataNascimento"
                    type="date"
                    value={dataNascimento}
                    onChange={(e) => setDataNascimento(e.target.value)}
                    className="h-10 rounded-[4px]"
                  />
                </Campo>
              </>
            )}
            <Campo rotulo="E-mail" htmlFor="email">
              <Input
                id="email"
                name="email"
                type="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                className="h-10 rounded-[4px]"
              />
            </Campo>
            <Campo rotulo="Telefone" htmlFor="telefone">
              <Input
                id="telefone"
                name="telefone"
                value={telefone}
                onChange={(e) => setTelefone(mascaraTelefone(e.target.value))}
                className="h-10 rounded-[4px]"
              />
            </Campo>
            <div className="sm:col-span-2">
              <CamposEndereco value={endereco} onChange={setEndereco} />
            </div>
          </div>
        </section>

        <section className="rounded-lg bg-card p-5 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border">
          <h3 className="mb-1 text-sm font-semibold">Plano de assinatura</h3>
          <p className="mb-4 text-xs text-muted-foreground">
            Plano vigente{planoVigente ? `: ${planoVigente.nome}` : ""}.{" "}
            {ehAdmin
              ? "Clique em outro plano para aplicá-lo diretamente a este cliente."
              : "Upgrade: cobrança imediata e novo ciclo. Downgrade: agendado na próxima renovação (sem estorno)."}
          </p>

          {!ehAdmin && assinatura ? (
            <div className="mb-4 space-y-2 text-sm">
              {assinatura.proximaCobranca ? (
                <p className="text-xs text-muted-foreground">
                  Próxima renovação: {formatarData(assinatura.proximaCobranca)}
                  {assinatura.fimCicloPago
                    ? ` · Ciclo pago até ${formatarData(assinatura.fimCicloPago)}`
                    : null}
                </p>
              ) : null}
              {assinatura.downgradeAgendado ? (
                <p className="rounded-[4px] bg-[#FFC107]/15 px-3 py-2 text-xs text-[#8A6D00]">
                  Downgrade para <strong>{assinatura.planoAgendadoNome}</strong> agendado na próxima
                  renovação. Sem estorno ou crédito do ciclo atual.
                </p>
              ) : null}
              {assinatura.cancelamentoPendente ? (
                <div className="rounded-[4px] bg-[#E74C3C]/10 px-3 py-2 text-xs text-[#C0392B]">
                  <p>
                    Cancelamento solicitado. Acesso até{" "}
                    <strong>
                      {assinatura.fimCicloPago ? formatarData(assinatura.fimCicloPago) : "o fim do ciclo"}
                    </strong>
                    ; depois o login será bloqueado.
                  </p>
                  <Button
                    type="button"
                    variant="outline"
                    className="mt-2 h-8 rounded-[4px]"
                    disabled={cancelando}
                    onClick={() => void onRevogarCancelamento()}
                  >
                    Revogar cancelamento
                  </Button>
                </div>
              ) : assinatura.status === "Ativa" ? (
                <Button
                  type="button"
                  variant="outline"
                  className="h-8 rounded-[4px] text-destructive"
                  disabled={cancelando}
                  onClick={() => void onCancelarAssinatura()}
                >
                  {cancelando ? "Cancelando…" : "Cancelar assinatura"}
                </Button>
              ) : null}
            </div>
          ) : null}

          <ul className="grid gap-3 md:grid-cols-2 xl:grid-cols-3">
            {planos.map((p) => {
              const vigente = p.id === cliente.planoId;
              const agendado = assinatura?.planoAgendadoId === p.id;
              return (
                <li key={p.id}>
                  <button
                    type="button"
                    onClick={() => onCliquePlano(p)}
                    className={cn(
                      "flex h-full w-full flex-col rounded-[4px] border p-3 text-left transition-colors",
                      vigente
                        ? "border-primary bg-[#F4E4DC]/70 ring-1 ring-primary/40 dark:bg-accent"
                        : agendado
                          ? "border-[#FFC107] bg-[#FFC107]/10"
                          : "border-border hover:border-primary/50",
                    )}
                  >
                    <div className="flex items-start justify-between gap-2">
                      <p className="font-semibold">{p.nome}</p>
                      {vigente ? <StatusBadge status="Vigente" /> : null}
                      {agendado ? <StatusBadge status="Pendente" /> : null}
                    </div>
                    <p className="mt-1 text-sm font-medium text-primary">{precoRotulo(p)}</p>
                    <p className="mt-2 text-xs text-muted-foreground">
                      {ehPlanoPersonalizado(p) && vigente
                        ? `Até ${cliente.planoMaxImoveis ?? "—"} imóveis · ${cliente.planoPermiteNfse ? "NFS-e" : "sem NFS-e"}`
                        : ehPlanoPersonalizado(p)
                          ? "Limites definidos pelo Administrador"
                          : `Até ${p.maxImoveis ?? "∞"} imóveis · ${p.maxUsuarios ?? "∞"} usuários${p.permiteNfse ? " · NFS-e" : ""}${p.permiteBoleto ? " · Boleto" : ""}`}
                    </p>
                  </button>
                </li>
              );
            })}
          </ul>
        </section>

        {mostraNfse ? (
          <section className="rounded-lg bg-card p-5 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border">
            <h3 className="mb-1 text-sm font-semibold">Dados para emissão de NFS-e</h3>
            <p className="mb-4 text-xs text-muted-foreground">
              Exigidos pelo plano {planoVigente?.nome} (emissão de NFS-e habilitada). A senha do certificado nunca é
              exibida após o envio.
            </p>
            <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
              <Campo rotulo="CNAE" htmlFor="cnaePrincipal">
                <Input
                  id="cnaePrincipal"
                  name="cnaePrincipal"
                  placeholder="Ex.: 6821801"
                  value={cnaePrincipal}
                  onChange={(e) => setCnaePrincipal(e.target.value)}
                  className="h-10 rounded-[4px]"
                />
              </Campo>
              <Campo rotulo="cTribNac (tributação nacional)" htmlFor="codigoServico">
                <Input
                  id="codigoServico"
                  name="codigoServico"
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
                  name="codigoIndicadorOperacao"
                  inputMode="numeric"
                  maxLength={6}
                  placeholder={NFSE_PADRAO.cIndOp}
                  value={codigoIndicadorOperacao}
                  onChange={(e) =>
                    setCodigoIndicadorOperacao(e.target.value.replace(/\D/g, "").slice(0, 6))
                  }
                  className="h-10 rounded-[4px]"
                />
              </Campo>
              <Campo rotulo="cClassTrib (classificação tributária)" htmlFor="classificacaoTributaria">
                <Input
                  id="classificacaoTributaria"
                  name="classificacaoTributaria"
                  inputMode="numeric"
                  maxLength={6}
                  placeholder={NFSE_PADRAO.cClassTrib}
                  value={classificacaoTributaria}
                  onChange={(e) =>
                    setClassificacaoTributaria(e.target.value.replace(/\D/g, "").slice(0, 6))
                  }
                  className="h-10 rounded-[4px]"
                />
              </Campo>
              <Campo rotulo="Regime Tributário" htmlFor="regimeTributario">
                <select
                  id="regimeTributario"
                  name="regimeTributario"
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
              Padrão recomendado: cTribNac {NFSE_PADRAO.cTribNac} · cIndOp {NFSE_PADRAO.cIndOp} ·
              cClassTrib {NFSE_PADRAO.cClassTrib} (6 dígitos cada).
            </p>

            <div className="mt-5 rounded-[4px] border border-border bg-[#F8F9FA] p-4 dark:bg-muted/40">
              <p className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
                Certificado digital A1
              </p>
              {certificado ? (
                <dl className="mt-2 grid gap-2 text-sm sm:grid-cols-2">
                  <Linha rotulo="Thumbprint" valor={<span className="break-all font-mono text-xs">{certificado.thumbprint}</span>} />
                  <Linha
                    rotulo="Validade"
                    valor={
                      <span className={certificado.vencido ? "text-destructive" : undefined}>
                        {formatarData(certificado.validade)}
                        {certificado.vencido ? " (vencido)" : ""}
                      </span>
                    }
                  />
                </dl>
              ) : (
                <p className="mt-2 text-sm text-muted-foreground">Nenhum certificado A1 ativo cadastrado.</p>
              )}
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
              <div className="mt-3 flex justify-end">
                <Button
                  type="button"
                  variant="outline"
                  className="h-9 rounded-[4px]"
                  disabled={enviandoCert}
                  onClick={() => void onEnviarCertificado()}
                >
                  {enviandoCert ? "Enviando…" : certificado ? "Substituir certificado" : "Enviar certificado"}
                </Button>
              </div>
            </div>
          </section>
        ) : null}

        {mostraBoleto ? (
          <section className="rounded-lg bg-card p-5 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border">
            <h3 className="mb-1 text-sm font-semibold">Integração bancária (boletos)</h3>
            <p className="mb-4 text-xs text-muted-foreground">
              Credenciais da API do banco para emissão de boletos de cobrança. Visível somente com plano que permite
              o módulo Cobrança ({planoVigente?.nome}). Novos bancos podem ser adicionados ao catálogo sem alterar o
              cadastro do cliente.
            </p>
            <IntegracaoBoletoForm
              clienteId={cliente.id}
              provedores={boletoProvedores}
              integracaoInicial={integracaoBoleto}
            />
          </section>
        ) : null}

        {erro ? <p className="text-sm text-destructive">{erro}</p> : null}

        <div className="flex justify-end">
          <Button type="submit" disabled={pending} className="h-9 rounded-[4px] px-5">
            {pending ? "Salvando…" : "Salvar alterações"}
          </Button>
        </div>
      </form>

      <Dialog open={planoModal !== null} onOpenChange={(aberto) => { if (!aberto) setPlanoModal(null); }}>
        {planoModal ? (
          <DialogContent className="sm:max-w-md">
            <div className="m-[10px] flex flex-col">
              <DialogHeader className="border-0 p-0 pr-10">
                <DialogTitle>Plano {planoModal.nome}</DialogTitle>
                <DialogDescription>
                  {ehAdmin
                    ? "Detalhes dos serviços. Como Administrador, você pode aplicar este plano ao cliente sem passar pelo pagamento."
                    : mudancaModal === "downgrade"
                      ? "Downgrade agendado para a próxima renovação. Sem estorno e sem crédito do ciclo atual. Exige limites compatíveis."
                      : mudancaModal === "upgrade"
                        ? "Upgrade imediato: geramos PIX do novo valor e reiniciamos o ciclo após a liquidação."
                        : "Ao continuar, geramos um QR Code PIX dinâmico via Banco Inter."}
                </DialogDescription>
              </DialogHeader>
              <div className="py-3">
                <p className="text-lg font-semibold text-primary">{precoRotulo(planoModal)}</p>
                <ul className="mt-3 list-disc space-y-1.5 pl-5 text-sm">
                  {beneficiosDoPlano(planoModal).map((item) => (
                    <li key={item}>{item}</li>
                  ))}
                </ul>
                {ehAdmin && ehPlanoPersonalizado(planoModal) ? (
                  <div className="mt-4 space-y-3 rounded-[4px] border border-border bg-muted/30 p-3">
                    <div className="space-y-1.5">
                      <Label htmlFor="maxImoveisPersonalizado">Máximo de imóveis</Label>
                      <Input
                        id="maxImoveisPersonalizado"
                        type="number"
                        min={1}
                        value={maxImoveisPersonalizado}
                        onChange={(e) => setMaxImoveisPersonalizado(e.target.value)}
                        className="h-10 rounded-[4px]"
                      />
                    </div>
                    <label className="flex items-center gap-2 text-sm">
                      <input
                        type="checkbox"
                        checked={permiteNfsePersonalizado}
                        onChange={(e) => setPermiteNfsePersonalizado(e.target.checked)}
                        className="size-4 rounded border-border accent-primary"
                      />
                      Permitir emissão de NFS-e
                    </label>
                  </div>
                ) : mudancaModal !== "downgrade" ? (
                  <p className="mt-4 text-xs text-muted-foreground">
                    Pagamento via PIX destinado a TTHIMOTEO Consultoria e Serviços de Eng. Ltda — CNPJ
                    15.809.930/0001-68 · Banco Inter · CC 44588184-4.
                  </p>
                ) : (
                  <p className="mt-4 text-xs text-muted-foreground">
                    Na próxima renovação o plano muda para {planoModal.nome} e a cobrança passa a ser{" "}
                    {precoRotulo(planoModal)}.
                  </p>
                )}
              </div>
              <DialogFooter className="border-0 p-0">
                <Button
                  type="button"
                  variant="secondary"
                  className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]"
                  onClick={() => setPlanoModal(null)}
                  disabled={aplicandoPlano || contratandoPix}
                >
                  Fechar
                </Button>
                {ehAdmin ? (
                  <Button
                    type="button"
                    className="h-9 rounded-[4px]"
                    disabled={aplicandoPlano}
                    onClick={() => void onAplicarPlano(planoModal)}
                  >
                    {aplicandoPlano ? "Aplicando…" : "Aplicar plano"}
                  </Button>
                ) : ehPlanoPersonalizado(planoModal) ? null : (
                  <Button
                    type="button"
                    className="h-9 rounded-[4px]"
                    disabled={contratandoPix || planoModal.valorMensal == null}
                    onClick={() => void onContratarViaPix(planoModal)}
                  >
                    {contratandoPix
                      ? mudancaModal === "downgrade"
                        ? "Agendando…"
                        : "Gerando PIX…"
                      : planoModal.valorMensal == null
                        ? "Sob consulta"
                        : mudancaModal === "downgrade"
                          ? "Agendar downgrade"
                          : mudancaModal === "upgrade"
                            ? "Pagar upgrade via PIX"
                            : "Pagar com PIX"}
                  </Button>
                )}
              </DialogFooter>
            </div>
          </DialogContent>
        ) : null}
      </Dialog>
    </>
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
    <div className="flex flex-col gap-1.5">
      <Label htmlFor={htmlFor} className="text-[#333] dark:text-foreground">
        {rotulo}
      </Label>
      {children}
    </div>
  );
}

function Linha({ rotulo, valor }: { rotulo: string; valor: ReactNode }) {
  return (
    <div className="flex items-start justify-between gap-4 border-b border-muted py-2 last:border-0">
      <dt className="text-muted-foreground">{rotulo}</dt>
      <dd className="text-right font-medium">{valor}</dd>
    </div>
  );
}
