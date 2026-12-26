"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState, type FormEvent, type ReactNode } from "react";
import { toast } from "sonner";
import {
  CamposEndereco,
  enderecoDeApi,
  enderecoParaApi,
  enderecoVazio,
  selectClass,
  type EnderecoFormulario,
} from "@/components/imoveis/campos-endereco";
import { FormularioCobrancaImovel } from "@/components/imoveis/formulario-cobranca-imovel";
import { FormularioImovel } from "@/components/imoveis/formulario-imovel";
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
import {
  bff,
  BffError,
  type AtualizacaoInquilinoInput,
  type NovoInquilinoInput,
} from "@/lib/api/browser";
import type { HistoricoInquilinoItem } from "@/components/imoveis/historico-types";
import type { Contrato, Imovel, Inquilino } from "@/lib/api/types";
import {
  formatarCpfCnpj,
  formatarData,
  formatarEndereco,
  formatarMoeda,
  mascaraCpfCnpj,
  mascaraTelefone,
} from "@/lib/format";
import { cn } from "@/lib/utils";

type Painel =
  | { tipo: "inquilino-criar" }
  | { tipo: "inquilino-editar" }
  | { tipo: "inquilino-remover" }
  | { tipo: "historico-inquilinos" }
  | { tipo: "historico-contratos" }
  | { tipo: "detalhe-inquilino"; item: HistoricoInquilinoItem }
  | { tipo: "detalhe-contrato"; contrato: Contrato };

export function CadastroImovel({
  imovel,
  inquilino: inquilinoProp,
  contratoAtivo,
  inquilinosCliente,
  historicoContratos,
  historicoInquilinos,
  podeGerenciar,
}: {
  imovel: Imovel;
  inquilino: Inquilino | null;
  contratoAtivo: Contrato | null;
  inquilinosCliente: Inquilino[];
  historicoContratos: Contrato[];
  historicoInquilinos: HistoricoInquilinoItem[];
  podeGerenciar: boolean;
}) {
  const router = useRouter();
  const [painel, setPainel] = useState<Painel | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [enderecoInq, setEnderecoInq] = useState<EnderecoFormulario>(enderecoVazio());
  const [inquilinoLocal, setInquilinoLocal] = useState<Inquilino | null>(null);
  const [documentoMascarado, setDocumentoMascarado] = useState("");
  const [telefoneMascarado, setTelefoneMascarado] = useState("");
  const inquilino = inquilinoProp ?? inquilinoLocal;

  function fechar() {
    setPainel(null);
    setErro(null);
    setDocumentoMascarado("");
    setTelefoneMascarado("");
  }

  function recarregar() {
    router.refresh();
  }

  async function onCriarInquilino(form: FormData) {
    setErro(null);
    const dados: NovoInquilinoInput = {
      clienteId: imovel.clienteId,
      imovelId: imovel.id,
      tipoPessoa: form.get("tipoPessoa") === "PJ" ? "PJ" : "PF",
      nome: String(form.get("nome") ?? "").trim(),
      documento: String(form.get("documento") ?? "").trim(),
      inscricaoMunicipal: textoOuNulo(form.get("inscricaoMunicipal")),
      telefone: textoOuNulo(form.get("telefone")),
      email: textoOuNulo(form.get("email")),
      endereco: enderecoParaApi(enderecoInq),
    };
    setPending(true);
    try {
      const criado = await bff.criarInquilino(dados);
      setInquilinoLocal(criado);
      toast.success("Locatário incluído.");
      fechar();
      router.replace(`/imoveis/${imovel.id}`);
      recarregar();
    } catch (e) {
      setErro(e instanceof Error ? e.message : "Não foi possível incluir o locatário.");
    } finally {
      setPending(false);
    }
  }

  async function onEditarInquilino(form: FormData) {
    if (!inquilino) return;
    setErro(null);
    const dados: AtualizacaoInquilinoInput = {
      nome: String(form.get("nome") ?? "").trim(),
      inscricaoMunicipal: textoOuNulo(form.get("inscricaoMunicipal")),
      telefone: textoOuNulo(form.get("telefone")),
      email: textoOuNulo(form.get("email")),
      status: form.get("status") === "Inativo" ? "Inativo" : "Ativo",
      endereco: enderecoParaApi(enderecoInq),
    };
    setPending(true);
    try {
      await bff.atualizarInquilino(inquilino.id, dados);
      toast.success("Locatário atualizado.");
      fechar();
      recarregar();
    } catch (e) {
      setErro(e instanceof Error ? e.message : "Não foi possível atualizar o locatário.");
    } finally {
      setPending(false);
    }
  }

  async function onRemoverInquilino() {
    if (!inquilino) return;
    setErro(null);
    setPending(true);
    try {
      await bff.removerInquilino(inquilino.id);
      setInquilinoLocal(null);
      toast.success("Locatário removido.");
      fechar();
      router.replace(`/imoveis/${imovel.id}`);
      recarregar();
    } catch (e) {
      setErro(e instanceof BffError || e instanceof Error ? e.message : "Não foi possível remover o locatário.");
    } finally {
      setPending(false);
    }
  }

  const listaInquilinos = inquilino
    ? [inquilino, ...inquilinosCliente.filter((i) => i.id !== inquilino.id)]
    : inquilinosCliente;

  return (
    <div className="space-y-6">
      <p>
        <Link
          href={`/imoveis?clienteId=${imovel.clienteId}`}
          className="text-sm font-medium text-primary hover:text-primary/80"
        >
          ← Imóveis
        </Link>
      </p>

      <section className="rounded-lg bg-card p-6 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border">
        {podeGerenciar ? (
          <FormularioImovel key={imovel.id} imovel={imovel} embutido />
        ) : (
          <>
            <div className="mb-4 flex flex-wrap items-start justify-between gap-3">
              <div>
                <h2 className="text-xl font-semibold">{imovel.nome}</h2>
                <p className="mt-1 text-sm text-muted-foreground">Cadastro do imóvel (UC003).</p>
              </div>
              <StatusBadge status={imovel.status} />
            </div>
            <dl className="grid gap-4 sm:grid-cols-2">
              <CampoDetalhe rotulo="Tipo" valor={rotuloTipo(imovel.tipo)} />
              {imovel.tipo !== "Residencial" ? (
                <>
                  <CampoDetalhe rotulo="Finalidade" valor={imovel.finalidade ?? "—"} />
                  <CampoDetalhe rotulo="Área (setor)" valor={imovel.areaSetor ?? "—"} />
                </>
              ) : null}
              <CampoDetalhe rotulo="Nr. IPTU" valor={imovel.numeroIptu ?? "—"} />
              <CampoDetalhe rotulo="Nr. Matrícula" valor={imovel.numeroMatricula ?? "—"} />
              <CampoDetalhe rotulo="CEP" valor={imovel.endereco.cep ?? "—"} />
              <CampoDetalhe rotulo="Endereço" valor={formatarEndereco(imovel.endereco)} />
            </dl>
          </>
        )}
      </section>

      <section className="rounded-lg bg-card p-6 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border">
        <div className="mb-4 flex flex-wrap items-start justify-between gap-3">
          <div>
            <h3 className="text-sm font-semibold">Locatário</h3>
            <p className="mt-1 text-xs text-muted-foreground">
              {podeGerenciar
                ? "Um locatário por vez neste imóvel."
                : "Consulta do locatário atual e do histórico. Sem permissão para editar ou remover."}
            </p>
            <button
              type="button"
              className="mt-1 text-xs font-medium text-[#DB6838] underline-offset-2 hover:underline"
              onClick={() => {
                setErro(null);
                setPainel({ tipo: "historico-inquilinos" });
              }}
            >
              Ver histórico de locatários
            </button>
          </div>
          {podeGerenciar ? (
            <div className="flex flex-wrap gap-2">
              {inquilino ? (
                <>
                  <Button
                    type="button"
                    className="h-8 rounded-[4px] px-3 text-xs"
                    onClick={() => {
                      setErro(null);
                      setEnderecoInq(enderecoDeApi(inquilino.endereco));
                      setDocumentoMascarado("");
                      setTelefoneMascarado(inquilino.telefone || "");
                      setPainel({ tipo: "inquilino-editar" });
                    }}
                  >
                    Editar
                  </Button>
                  <Button
                    type="button"
                    variant="outline"
                    className="h-8 rounded-[4px] px-3 text-xs"
                    disabled={!!contratoAtivo}
                    title={contratoAtivo ? "Encerre o contrato antes de remover o locatário." : undefined}
                    onClick={() => {
                      setErro(null);
                      setPainel({ tipo: "inquilino-remover" });
                    }}
                  >
                    Remover
                  </Button>
                </>
              ) : (
                <Button
                  type="button"
                  className="h-8 rounded-[4px] px-3 text-xs"
                  onClick={() => {
                    setErro(null);
                    setEnderecoInq(enderecoVazio());
                    setDocumentoMascarado("");
                    setTelefoneMascarado("");
                    setPainel({ tipo: "inquilino-criar" });
                  }}
                >
                  Incluir locatário
                </Button>
              )}
            </div>
          ) : null}
        </div>
        {inquilino ? (
          <dl className="grid gap-4 sm:grid-cols-2">
            <CampoDetalhe rotulo="Nome" valor={inquilino.nome} />
            <CampoDetalhe rotulo="Tipo" valor={inquilino.tipoPessoa === "PJ" ? "Pessoa jurídica" : "Pessoa física"} />
            <CampoDetalhe rotulo="Documento" valor={formatarCpfCnpj(inquilino.documento)} />
            <CampoDetalhe rotulo="E-mail" valor={inquilino.email ?? "—"} />
            <CampoDetalhe rotulo="Telefone" valor={inquilino.telefone ?? "—"} />
            <CampoDetalhe rotulo="Status" valor={<StatusBadge status={inquilino.status} />} />
            <CampoDetalhe rotulo="Endereço" valor={formatarEndereco(inquilino.endereco)} />
          </dl>
        ) : (
          <p className="text-sm text-muted-foreground">
            {podeGerenciar
              ? "Nenhum locatário vinculado. Inclua o locatário para emitir NFS-e e gerar o contrato."
              : "Nenhum locatário vinculado a este imóvel. Consulte o histórico se houver registros anteriores."}
          </p>
        )}
      </section>

      <FormularioCobrancaImovel
        key={`cobranca-${imovel.id}-${contratoAtivo?.id ?? "sem-contrato"}-${imovel.updatedAt ?? ""}`}
        imovel={imovel}
        contratoAtivo={contratoAtivo}
        inquilino={inquilino}
        listaInquilinos={listaInquilinos}
        podeGerenciar={podeGerenciar}
        onHistoricoContratos={() => {
          setErro(null);
          setPainel({ tipo: "historico-contratos" });
        }}
      />

      <Dialog open={painel !== null} onOpenChange={(aberto) => { if (!aberto) fechar(); }}>
        {painel?.tipo === "inquilino-criar" || painel?.tipo === "inquilino-editar" ? (
          <DialogContent className="max-h-[90vh] overflow-y-auto sm:max-w-xl">
            <form
              className="flex flex-col"
              onSubmit={(ev: FormEvent<HTMLFormElement>) => {
                ev.preventDefault();
                const form = new FormData(ev.currentTarget);
                if (painel.tipo === "inquilino-criar") void onCriarInquilino(form);
                else void onEditarInquilino(form);
              }}
            >
              <DialogHeader className="border-0 px-0 pt-0">
                <DialogTitle className="pl-4">{painel.tipo === "inquilino-criar" ? "Incluir locatário" : "Editar locatário"}</DialogTitle>
                <DialogDescription className="pl-4">Destinatário da NFS-e deste imóvel.</DialogDescription>
              </DialogHeader>
              <div className="grid gap-4 px-6 py-2 sm:grid-cols-2">
                {painel.tipo === "inquilino-criar" ? (
                  <Campo rotulo="Tipo" htmlFor="tipoPessoa">
                    <select id="tipoPessoa" name="tipoPessoa" defaultValue="PF" className={selectClass}>
                      <option value="PF">Pessoa física</option>
                      <option value="PJ">Pessoa jurídica</option>
                    </select>
                  </Campo>
                ) : (
                  <CampoDetalhe rotulo="Tipo" valor={inquilino?.tipoPessoa === "PJ" ? "Pessoa jurídica" : "Pessoa física"} />
                )}
                <Campo rotulo="Nome / Razão social" htmlFor="nomeInq">
                  <Input id="nomeInq" name="nome" required defaultValue={inquilino?.nome ?? ""} className="h-10 rounded-[4px]" />
                </Campo>
                {painel.tipo === "inquilino-criar" ? (
                  <Campo rotulo="CPF ou CNPJ" htmlFor="documento">
                    <Input
                      id="documento"
                      name="documento"
                      required
                      value={documentoMascarado}
                      onChange={(e) => setDocumentoMascarado(mascaraCpfCnpj(e.target.value))}
                      className="h-10 rounded-[4px]"
                    />
                  </Campo>
                ) : (
                  <CampoDetalhe rotulo="Documento" valor={formatarCpfCnpj(inquilino?.documento)} />
                )}
                <Campo rotulo="E-mail" htmlFor="emailInq">
                  <Input id="emailInq" name="email" type="email" defaultValue={inquilino?.email ?? ""} className="h-10 rounded-[4px]" />
                </Campo>
                <Campo rotulo="Telefone" htmlFor="telefoneInq">
                  <Input
                    id="telefoneInq"
                    name="telefone"
                    value={telefoneMascarado}
                    onChange={(e) => setTelefoneMascarado(mascaraTelefone(e.target.value))}
                    className="h-10 rounded-[4px]"
                  />
                </Campo>
                <Campo rotulo="Inscrição municipal" htmlFor="inscricaoMunicipal">
                  <Input id="inscricaoMunicipal" name="inscricaoMunicipal" defaultValue={inquilino?.inscricaoMunicipal ?? ""} className="h-10 rounded-[4px]" />
                </Campo>
                {painel.tipo === "inquilino-editar" ? (
                  <Campo rotulo="Status" htmlFor="statusInq">
                    <select id="statusInq" name="status" defaultValue={inquilino?.status ?? "Ativo"} className={selectClass}>
                      <option value="Ativo">Ativo</option>
                      <option value="Inativo">Inativo</option>
                    </select>
                  </Campo>
                ) : null}
                <div className="sm:col-span-2">
                  <p className="mb-2 text-sm font-medium">Endereço</p>
                  <CamposEndereco idPrefix="inquilino" value={enderecoInq} onChange={setEnderecoInq} />
                </div>
              </div>
              <AlertaErro mensagem={erro} />
              <DialogFooter className="border-0 px-0 pb-0">
                <Button type="button" variant="secondary" className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]" onClick={fechar}>
                  Cancelar
                </Button>
                <Button type="submit" disabled={pending} className="h-9 rounded-[4px] px-4">
                  Salvar
                </Button>
              </DialogFooter>
            </form>
          </DialogContent>
        ) : null}

        {painel?.tipo === "inquilino-remover" ? (
          <DialogContent>
            <DialogHeader>
              <DialogTitle className="pl-4">Remover locatário</DialogTitle>
              <DialogDescription className="pl-4">{inquilino?.nome} será desativado neste cadastro.</DialogDescription>
            </DialogHeader>
            <AlertaErro mensagem={erro} />
            <DialogFooter>
              <Button type="button" variant="secondary" className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]" onClick={fechar}>
                Cancelar
              </Button>
              <Button type="button" disabled={pending} className="h-9 rounded-[4px] bg-[#E74C3C] px-4 text-white hover:bg-[#C0392B]" onClick={() => void onRemoverInquilino()}>
                Remover
              </Button>
            </DialogFooter>
          </DialogContent>
        ) : null}

        {painel?.tipo === "historico-inquilinos" ? (
          <DialogContent className="max-h-[90vh] overflow-y-auto sm:max-w-2xl">
            <div className="m-[10px] flex flex-col">
            <DialogHeader className="border-0 p-0 pr-10">
              <DialogTitle>Histórico de locatários</DialogTitle>
              <DialogDescription>
                Locatários que já estiveram vinculados a este imóvel (via contrato ou cadastro). Clique no nome para ver o detalhe.
              </DialogDescription>
            </DialogHeader>
            <div className="py-2">
              {historicoInquilinos.length === 0 ? (
                <p className="text-sm text-muted-foreground">Nenhum histórico de locatário neste imóvel.</p>
              ) : (
                <div className="overflow-x-auto rounded-[4px] ring-1 ring-border">
                  <table className="w-full min-w-[480px] text-left text-sm">
                    <thead className="bg-[#34495e] text-white">
                      <tr>
                        <th className="px-3 py-2 font-medium">Nome</th>
                        <th className="px-3 py-2 font-medium">Documento</th>
                        <th className="px-3 py-2 font-medium">Período</th>
                        <th className="px-3 py-2 font-medium">Status</th>
                      </tr>
                    </thead>
                    <tbody>
                      {historicoInquilinos.map((item) => (
                        <tr key={item.inquilinoId} className="border-t border-border">
                          <td className="px-3 py-2 font-medium">
                            <button
                              type="button"
                              className="text-left font-medium text-[#DB6838] underline-offset-2 hover:underline"
                              onClick={() => setPainel({ tipo: "detalhe-inquilino", item })}
                            >
                              {item.nome}
                            </button>
                          </td>
                          <td className="px-3 py-2">{item.documento ? formatarCpfCnpj(item.documento) : "—"}</td>
                          <td className="px-3 py-2">
                            {item.dataInicio
                              ? `${formatarData(item.dataInicio)} – ${item.dataFim ? formatarData(item.dataFim) : "…"}`
                              : "—"}
                          </td>
                          <td className="px-3 py-2">
                            {item.removido ? (
                              <span className="text-xs text-muted-foreground">Removido</span>
                            ) : item.status ? (
                              <StatusBadge status={item.status} />
                            ) : (
                              "—"
                            )}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
            <DialogFooter className="border-0 p-0">
              <Button type="button" variant="secondary" className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]" onClick={fechar}>
                Fechar
              </Button>
            </DialogFooter>
            </div>
          </DialogContent>
        ) : null}

        {painel?.tipo === "detalhe-inquilino" ? (
          <DialogContent className="max-h-[90vh] overflow-y-auto sm:max-w-xl">
            <div className="m-[10px] flex flex-col">
              <DialogHeader className="border-0 p-0 pr-10">
                <DialogTitle>Detalhe do locatário</DialogTitle>
                <DialogDescription>
                  {painel.item.removido
                    ? "O cadastro deste locatário foi removido; restam os dados do histórico."
                    : "Informações cadastrais do locatário neste imóvel."}
                </DialogDescription>
              </DialogHeader>
              <dl className="grid gap-4 py-2 sm:grid-cols-2">
                <CampoDetalhe rotulo="Nome" valor={painel.item.detalhe?.nome ?? painel.item.nome} />
                <CampoDetalhe
                  rotulo="Tipo"
                  valor={
                    painel.item.detalhe
                      ? painel.item.detalhe.tipoPessoa === "PJ"
                        ? "Pessoa jurídica"
                        : "Pessoa física"
                      : "—"
                  }
                />
                <CampoDetalhe
                  rotulo="Documento"
                  valor={
                    painel.item.detalhe?.documento || painel.item.documento
                      ? formatarCpfCnpj(painel.item.detalhe?.documento ?? painel.item.documento)
                      : "—"
                  }
                />
                <CampoDetalhe rotulo="E-mail" valor={painel.item.detalhe?.email ?? "—"} />
                <CampoDetalhe rotulo="Telefone" valor={painel.item.detalhe?.telefone ?? "—"} />
                <CampoDetalhe
                  rotulo="Status"
                  valor={
                    painel.item.removido ? (
                      <span className="text-sm text-muted-foreground">Removido</span>
                    ) : painel.item.detalhe?.status || painel.item.status ? (
                      <StatusBadge status={painel.item.detalhe?.status ?? painel.item.status ?? ""} />
                    ) : (
                      "—"
                    )
                  }
                />
                <CampoDetalhe
                  rotulo="Período no imóvel"
                  valor={
                    painel.item.dataInicio
                      ? `${formatarData(painel.item.dataInicio)} – ${painel.item.dataFim ? formatarData(painel.item.dataFim) : "…"}`
                      : "—"
                  }
                />
                <div className="sm:col-span-2">
                  <CampoDetalhe
                    rotulo="Endereço"
                    valor={painel.item.detalhe ? formatarEndereco(painel.item.detalhe.endereco) : "—"}
                  />
                </div>
              </dl>
              <DialogFooter className="border-0 p-0">
                <Button
                  type="button"
                  variant="outline"
                  className="h-9 rounded-[4px]"
                  onClick={() => setPainel({ tipo: "historico-inquilinos" })}
                >
                  Voltar ao histórico
                </Button>
                <Button type="button" variant="secondary" className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]" onClick={fechar}>
                  Fechar
                </Button>
              </DialogFooter>
            </div>
          </DialogContent>
        ) : null}

        {painel?.tipo === "historico-contratos" ? (
          <DialogContent className="max-h-[90vh] overflow-y-auto sm:max-w-2xl">
            <div className="m-[10px] flex flex-col">
            <DialogHeader className="border-0 p-0 pr-10">
              <DialogTitle>Histórico de contratos</DialogTitle>
              <DialogDescription>
                Contratos deste imóvel, do mais recente ao mais antigo. Clique no número para ver o detalhe.
              </DialogDescription>
            </DialogHeader>
            <div className="py-2">
              {historicoContratos.length === 0 ? (
                <p className="text-sm text-muted-foreground">Nenhum contrato registrado neste imóvel.</p>
              ) : (
                <div className="overflow-x-auto rounded-[4px] ring-1 ring-border">
                  <table className="w-full min-w-[520px] text-left text-sm">
                    <thead className="bg-[#34495e] text-white">
                      <tr>
                        <th className="px-3 py-2 font-medium">Número</th>
                        <th className="px-3 py-2 font-medium">Locatário</th>
                        <th className="px-3 py-2 font-medium">Início</th>
                        <th className="px-3 py-2 font-medium">Aluguel</th>
                        <th className="px-3 py-2 font-medium">Status</th>
                        <th className="px-3 py-2 font-medium">Anexo</th>
                      </tr>
                    </thead>
                    <tbody>
                      {historicoContratos.map((c) => {
                        const nomeInq =
                          historicoInquilinos.find((i) => i.inquilinoId === c.inquilinoId)?.nome
                          ?? inquilinosCliente.find((i) => i.id === c.inquilinoId)?.nome
                          ?? "—";
                        return (
                          <tr key={c.id} className="border-t border-border">
                            <td className="px-3 py-2 font-medium">
                              <button
                                type="button"
                                className="text-left font-medium text-[#DB6838] underline-offset-2 hover:underline"
                                onClick={() => setPainel({ tipo: "detalhe-contrato", contrato: c })}
                              >
                                {c.numeroContrato}
                              </button>
                            </td>
                            <td className="px-3 py-2">{nomeInq}</td>
                            <td className="px-3 py-2">{formatarData(c.dataInicio)}</td>
                            <td className="px-3 py-2">{formatarMoeda(c.valorAluguel)}</td>
                            <td className="px-3 py-2">
                              <StatusBadge status={c.status} />
                            </td>
                            <td className="px-3 py-2">
                              {c.anexoPath ? (
                                <a
                                  href={`/api/contratos/${c.id}/anexo`}
                                  target="_blank"
                                  rel="noopener noreferrer"
                                  download
                                  className="font-medium text-[#DB6838] underline-offset-2 hover:underline"
                                  onClick={(e) => e.stopPropagation()}
                                >
                                  Baixar
                                </a>
                              ) : (
                                "—"
                              )}
                            </td>
                          </tr>
                        );
                      })}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
            <DialogFooter className="border-0 p-0">
              <Button type="button" variant="secondary" className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]" onClick={fechar}>
                Fechar
              </Button>
            </DialogFooter>
            </div>
          </DialogContent>
        ) : null}

        {painel?.tipo === "detalhe-contrato" ? (
          <DialogContent className="max-h-[90vh] overflow-y-auto sm:max-w-xl">
            <div className="m-[10px] flex flex-col">
              <DialogHeader className="border-0 p-0 pr-10">
                <DialogTitle>Detalhe do contrato</DialogTitle>
                <DialogDescription>
                  {painel.contrato.numeroContrato} — informações completas do contrato neste imóvel.
                </DialogDescription>
              </DialogHeader>
              <dl className="grid gap-4 py-2 sm:grid-cols-2">
                <CampoDetalhe rotulo="Número" valor={painel.contrato.numeroContrato} />
                <CampoDetalhe rotulo="Status" valor={<StatusBadge status={painel.contrato.status} />} />
                <CampoDetalhe
                  rotulo="Locatário"
                  valor={
                    historicoInquilinos.find((i) => i.inquilinoId === painel.contrato.inquilinoId)?.nome
                    ?? inquilinosCliente.find((i) => i.id === painel.contrato.inquilinoId)?.nome
                    ?? "—"
                  }
                />
                <CampoDetalhe rotulo="Vencimento" valor={`Dia ${painel.contrato.diaVencimento}`} />
                <CampoDetalhe rotulo="Início" valor={formatarData(painel.contrato.dataInicio)} />
                <CampoDetalhe rotulo="Fim previsto" valor={formatarData(painel.contrato.dataFimPrevista)} />
                <CampoDetalhe rotulo="Aluguel" valor={formatarMoeda(painel.contrato.valorAluguel)} />
                <CampoDetalhe
                  rotulo="Juros atraso"
                  valor={painel.contrato.jurosAtrasoPct != null ? `${String(painel.contrato.jurosAtrasoPct).replace(".", ",")}%` : "—"}
                />
                <CampoDetalhe
                  rotulo="Multa atraso"
                  valor={painel.contrato.multaAtrasoPct != null ? `${String(painel.contrato.multaAtrasoPct).replace(".", ",")}%` : "—"}
                />
              </dl>
              <div className="mb-3 rounded-[4px] border border-border bg-[#F8F9FA] p-3 dark:bg-muted/40">
                <p className="text-xs font-medium tracking-wide text-muted-foreground uppercase">Anexo do contrato</p>
                {painel.contrato.anexoPath ? (
                  <div className="mt-2 flex flex-wrap items-center gap-3">
                    <a
                      href={`/api/contratos/${painel.contrato.id}/anexo`}
                      target="_blank"
                      rel="noopener noreferrer"
                      download
                      className="inline-flex h-9 items-center rounded-[4px] bg-[#DB6838] px-4 text-sm font-medium text-white hover:bg-[#C55A32]"
                    >
                      Baixar PDF do contrato
                    </a>
                    <span className="text-xs text-muted-foreground">
                      {nomeArquivoAnexo(painel.contrato.anexoPath)}
                    </span>
                  </div>
                ) : (
                  <p className="mt-1 text-sm text-muted-foreground">Nenhum anexo registrado neste contrato.</p>
                )}
              </div>
              <DialogFooter className="border-0 p-0">
                <Button
                  type="button"
                  variant="outline"
                  className="h-9 rounded-[4px]"
                  onClick={() => setPainel({ tipo: "historico-contratos" })}
                >
                  Voltar ao histórico
                </Button>
                <Button type="button" variant="secondary" className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]" onClick={fechar}>
                  Fechar
                </Button>
              </DialogFooter>
            </div>
          </DialogContent>
        ) : null}
      </Dialog>
    </div>
  );
}

function rotuloTipo(tipo: string): string {
  if (tipo === "Galpao") return "Galpão";
  return tipo;
}

function nomeArquivoAnexo(path: string): string {
  const partes = path.split("/").filter(Boolean);
  return partes[partes.length - 1] ?? path;
}

function textoOuNulo(valor: FormDataEntryValue | null): string | null {
  const s = String(valor ?? "").trim();
  return s.length ? s : null;
}

function Campo({ rotulo, htmlFor, children, classe }: { rotulo: string; htmlFor: string; children: ReactNode; classe?: string }) {
  return (
    <div className={cn("flex flex-col gap-1.5", classe)}>
      <Label htmlFor={htmlFor} className="text-[#333] dark:text-foreground">
        {rotulo}
      </Label>
      {children}
    </div>
  );
}

function CampoDetalhe({ rotulo, valor }: { rotulo: string; valor: ReactNode }) {
  return (
    <div>
      <dt className="text-xs font-medium tracking-wide text-muted-foreground uppercase">{rotulo}</dt>
      <dd className="mt-1 text-sm">{valor}</dd>
    </div>
  );
}

function AlertaErro({ mensagem, classe }: { mensagem: string | null; classe?: string }) {
  if (!mensagem) return null;
  return (
    <p className={cn("mx-6 mb-2 rounded-[4px] bg-[#f8d7da] px-3 py-2 text-sm text-[#721c24]", classe)} role="alert">
      {mensagem}
    </p>
  );
}
