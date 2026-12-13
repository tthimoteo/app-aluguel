"use client";

import { useRouter } from "next/navigation";
import { useState, type FormEvent, type ReactNode } from "react";
import { toast } from "sonner";
import { selectClass } from "@/components/imoveis/campos-endereco";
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
  type AtualizacaoContratoInput,
  type CobrancaImovelInput,
  type NovoContratoInput,
} from "@/lib/api/browser";
import type { Contrato, Imovel, Inquilino, OpcaoTributariaCbs, PropositoLocacao } from "@/lib/api/types";
import { ehLocacaoResidencial } from "@/lib/cbs-residencial";
import {
  competenciaValida,
  formatarData,
  formatarMoeda,
  mascaraCompetencia,
  mascaraMoeda,
  mascaraPercentual,
  moedaParaInput,
  parseMoeda,
  parsePercentual,
  percentualParaInput,
  percentualValido,
} from "@/lib/format";
import { cn } from "@/lib/utils";

const PROPOSITOS: { valor: PropositoLocacao; rotulo: string }[] = [
  { valor: "Comercial", rotulo: "Comercial" },
  { valor: "Residencial", rotulo: "Residencial" },
  { valor: "AdministracaoDeImoveis", rotulo: "Administração de imóveis" },
  { valor: "IntermediacaoImobiliaria", rotulo: "Intermediação imobiliária" },
];

function rotuloProposito(valor: string | null | undefined): string {
  if (!valor) return "—";
  return PROPOSITOS.find((p) => p.valor === valor)?.rotulo ?? valor;
}

function isoDate(valor: string | null | undefined): string {
  if (!valor) return "";
  return valor.slice(0, 10);
}

function nomeArquivoAnexo(path: string): string {
  const partes = path.split("/");
  return partes[partes.length - 1] || path;
}

type PainelContrato = "criar" | "renovar" | "encerrar" | null;

/**
 * Seção única de Cobrança: valores, periodicidade e contrato com um único salvamento.
 */
export function FormularioCobrancaImovel({
  imovel,
  contratoAtivo,
  inquilino,
  listaInquilinos,
  podeGerenciar,
  onHistoricoContratos,
}: {
  imovel: Imovel;
  contratoAtivo: Contrato | null;
  inquilino: Inquilino | null;
  listaInquilinos: Inquilino[];
  podeGerenciar: boolean;
  onHistoricoContratos: () => void;
}) {
  const router = useRouter();
  const [pending, setPending] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const [painel, setPainel] = useState<PainelContrato>(null);

  const [competencia, setCompetencia] = useState(imovel.competenciaInicial ?? "");
  const [proposito, setProposito] = useState(imovel.propositoLocacao ?? "");
  const [opcaoCbs, setOpcaoCbs] = useState<OpcaoTributariaCbs | "">(
    imovel.opcaoTributariaCbs === "TarifaSocial" || imovel.opcaoTributariaCbs === "SemTarifaSocial"
      ? imovel.opcaoTributariaCbs
      : "",
  );
  const residencial = ehLocacaoResidencial(imovel.tipo, proposito || null);
  const [aluguel, setAluguel] = useState(moedaParaInput(contratoAtivo?.valorAluguel));
  const [condominio, setCondominio] = useState(moedaParaInput(imovel.despesasCondominiais));
  const [iptu, setIptu] = useState(moedaParaInput(imovel.valorIptu));
  const [taxaAdmin, setTaxaAdmin] = useState(moedaParaInput(contratoAtivo?.taxaAdministrativa));

  const [periodicidade, setPeriodicidade] = useState<"Mensal" | "Semanal">(
    contratoAtivo?.periodicidadeCobranca === "Semanal" ? "Semanal" : "Mensal",
  );
  const [tipoSemana, setTipoSemana] = useState<"SemanaUtil" | "SemanaCompleta">(
    contratoAtivo?.tipoSemanaCobranca === "SemanaCompleta" ? "SemanaCompleta" : "SemanaUtil",
  );
  const [diaVencimento, setDiaVencimento] = useState(
    String(contratoAtivo?.diaVencimento ?? imovel.diaVencimentoCobranca ?? 10),
  );
  const [cobrancaAutomatica, setCobrancaAutomatica] = useState(
    contratoAtivo?.cobrancaAutomatica ?? false,
  );
  const [emiteNfse, setEmiteNfse] = useState(contratoAtivo?.emiteNfse ?? true);
  const [juros, setJuros] = useState(percentualParaInput(contratoAtivo?.jurosAtrasoPct));
  const [multa, setMulta] = useState(percentualParaInput(contratoAtivo?.multaAtrasoPct));
  const [dataFimPrevista, setDataFimPrevista] = useState(
    isoDate(contratoAtivo?.dataFimPrevista),
  );
  const [anexoArquivo, setAnexoArquivo] = useState<File | null>(null);

  function fecharPainel() {
    setPainel(null);
    setErro(null);
    setAnexoArquivo(null);
  }

  function validarValores(): {
    aluguel: number;
    condominio: number | null;
    iptu: number | null;
    taxa: number | null;
    jurosAtrasoPct: number | null;
    multaAtrasoPct: number | null;
  } | null {
    if (!competenciaValida(competencia)) {
      setErro("Competência inicial deve estar no formato MM/AAAA.");
      return null;
    }

    if (residencial && opcaoCbs !== "TarifaSocial" && opcaoCbs !== "SemTarifaSocial") {
      setErro(
        "Na primeira NFS-e de imóvel residencial, selecione a opção de CBS: TarifaSocial (desconto + alíquota maior) ou SemTarifaSocial (alíquota reduzida).",
      );
      return null;
    }

    const valorAluguel = parseMoeda(aluguel);
    if (!Number.isFinite(valorAluguel) || valorAluguel <= 0) {
      setErro("Informe um valor de aluguel válido maior que zero.");
      return null;
    }

    const valorCondo = condominio.trim() ? parseMoeda(condominio) : null;
    if (valorCondo != null && (Number.isNaN(valorCondo) || valorCondo < 0)) {
      setErro("Informe um valor válido para condomínio.");
      return null;
    }

    const valorIptu = iptu.trim() ? parseMoeda(iptu) : null;
    if (valorIptu != null && (Number.isNaN(valorIptu) || valorIptu < 0)) {
      setErro("Informe um valor válido para IPTU.");
      return null;
    }

    const valorTaxa = taxaAdmin.trim() ? parseMoeda(taxaAdmin) : null;
    if (valorTaxa != null && (Number.isNaN(valorTaxa) || valorTaxa < 0)) {
      setErro("Informe uma taxa administrativa válida.");
      return null;
    }

    if (!percentualValido(juros)) {
      setErro("Juros atraso deve ser numérico, maior que zero e com no máximo 2 casas decimais.");
      return null;
    }
    if (!percentualValido(multa)) {
      setErro("Multa atraso deve ser numérica, maior que zero e com no máximo 2 casas decimais.");
      return null;
    }

    if (periodicidade === "Mensal") {
      const dia = Number(diaVencimento);
      if (!Number.isInteger(dia) || dia < 1 || dia > 31) {
        setErro("Dia de vencimento deve ser um número entre 1 e 31.");
        return null;
      }
    }

    return {
      aluguel: valorAluguel,
      condominio: valorCondo,
      iptu: valorIptu,
      taxa: valorTaxa,
      jurosAtrasoPct: parsePercentual(juros),
      multaAtrasoPct: parsePercentual(multa),
    };
  }

  function validarAnexo(arquivo: File | null): boolean {
    if (!arquivo) return true;
    if (!arquivo.name.toLowerCase().endsWith(".pdf")) {
      setErro("Anexe o contrato em PDF (.pdf).");
      return false;
    }
    if (arquivo.size > 10 * 1024 * 1024) {
      setErro("O anexo do contrato deve ter no máximo 10 MB.");
      return false;
    }
    return true;
  }

  async function salvarImovelCobranca(valores: {
    condominio: number | null;
    iptu: number | null;
  }) {
    const dados: CobrancaImovelInput = {
      competenciaInicial: competencia.trim() || null,
      propositoLocacao: (proposito || null) as CobrancaImovelInput["propositoLocacao"],
      diaVencimentoCobranca: null,
      despesasCondominiais: valores.condominio,
      valorIptu: valores.iptu,
      opcaoTributariaCbs: residencial ? (opcaoCbs as OpcaoTributariaCbs) : null,
    };
    await bff.definirCobrancaImovel(imovel.id, dados);
  }

  function montarAtualizacaoContrato(valores: {
    aluguel: number;
    taxa: number | null;
    jurosAtrasoPct: number | null;
    multaAtrasoPct: number | null;
  }): AtualizacaoContratoInput {
    return {
      dataFimPrevista: dataFimPrevista.trim() || null,
      diaVencimento: periodicidade === "Mensal" ? Number(diaVencimento) : 1,
      valorAluguel: valores.aluguel,
      jurosAtrasoPct: valores.jurosAtrasoPct,
      multaAtrasoPct: valores.multaAtrasoPct,
      periodicidadeCobranca: periodicidade,
      tipoSemanaCobranca: periodicidade === "Semanal" ? tipoSemana : null,
      cobrancaAutomatica,
      taxaAdministrativa: valores.taxa,
      emiteNfse,
    };
  }

  async function onSalvarCobranca(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setErro(null);
    const valores = validarValores();
    if (!valores) return;
    if (!validarAnexo(anexoArquivo)) return;

    if (!contratoAtivo) {
      setErro("Inclua um contrato para gravar aluguel, periodicidade e opções de cobrança.");
      return;
    }

    if (residencial && !opcaoCbs) {
      setErro(
        "Na primeira NFS-e de imóvel residencial, selecione a opção de CBS: TarifaSocial (desconto + alíquota maior) ou SemTarifaSocial (alíquota reduzida).",
      );
      return;
    }

    setPending(true);
    try {
      await salvarImovelCobranca(valores);
      await bff.atualizarContrato(contratoAtivo.id, montarAtualizacaoContrato(valores));
      if (anexoArquivo) {
        await bff.anexarContrato(contratoAtivo.id, anexoArquivo);
        setAnexoArquivo(null);
      }
      toast.success("Cobrança salva.");
      router.refresh();
    } catch (err) {
      setErro(err instanceof Error ? err.message : "Não foi possível salvar a cobrança.");
    } finally {
      setPending(false);
    }
  }

  async function onCriarOuRenovarContrato(form: FormData, renovar: boolean) {
    setErro(null);
    const valores = validarValores();
    if (!valores) return;
    if (!validarAnexo(anexoArquivo)) return;
    if (residencial && opcaoCbs !== "TarifaSocial" && opcaoCbs !== "SemTarifaSocial") {
      setErro(
        "Na primeira NFS-e de imóvel residencial, selecione a opção de CBS: TarifaSocial (desconto + alíquota maior) ou SemTarifaSocial (alíquota reduzida).",
      );
      return;
    }

    const dados: NovoContratoInput = {
      imovelId: imovel.id,
      inquilinoId: String(form.get("inquilinoId") ?? inquilino?.id ?? ""),
      numeroContrato: String(form.get("numeroContrato") ?? "").trim(),
      dataInicio: String(form.get("dataInicio") ?? ""),
      dataFimPrevista: dataFimPrevista.trim() || null,
      diaVencimento: periodicidade === "Mensal" ? Number(diaVencimento) : 1,
      valorAluguel: valores.aluguel,
      jurosAtrasoPct: valores.jurosAtrasoPct,
      multaAtrasoPct: valores.multaAtrasoPct,
      periodicidadeCobranca: periodicidade,
      tipoSemanaCobranca: periodicidade === "Semanal" ? tipoSemana : null,
      cobrancaAutomatica,
      taxaAdministrativa: valores.taxa,
      emiteNfse,
    };

    setPending(true);
    try {
      if (renovar && contratoAtivo) {
        await bff.encerrarContrato(contratoAtivo.id);
      }
      await salvarImovelCobranca(valores);
      const criado = await bff.criarContrato(dados);
      if (anexoArquivo) {
        await bff.anexarContrato(criado.id, anexoArquivo);
        setAnexoArquivo(null);
      }
      toast.success(renovar ? "Contrato renovado e cobrança salva." : "Contrato incluído e cobrança salva.");
      fecharPainel();
      router.refresh();
    } catch (err) {
      setErro(err instanceof Error ? err.message : "Não foi possível salvar o contrato.");
    } finally {
      setPending(false);
    }
  }

  async function onEncerrarContrato() {
    if (!contratoAtivo) return;
    setErro(null);
    setPending(true);
    try {
      await bff.encerrarContrato(contratoAtivo.id);
      toast.success("Contrato encerrado.");
      fecharPainel();
      router.refresh();
    } catch (err) {
      setErro(err instanceof Error ? err.message : "Não foi possível encerrar o contrato.");
    } finally {
      setPending(false);
    }
  }

  if (!podeGerenciar) {
    return (
      <section className="rounded-lg bg-card p-6 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border">
        <div className="mb-4 flex flex-wrap items-start justify-between gap-3">
          <div>
            <h3 className="text-sm font-semibold">Cobrança</h3>
            <p className="mt-1 text-xs text-muted-foreground">
              Consulta dos valores e do contrato. Sem permissão para editar.
            </p>
            <button
              type="button"
              className="mt-1 text-xs font-medium text-[#DB6838] underline-offset-2 hover:underline"
              onClick={onHistoricoContratos}
            >
              Ver histórico de contratos
            </button>
          </div>
        </div>

        <BlocoTitulo>Valores</BlocoTitulo>
        <dl className="mb-6 grid gap-4 sm:grid-cols-2">
          <CampoDetalhe rotulo="Aluguel" valor={formatarMoeda(contratoAtivo?.valorAluguel)} />
          <CampoDetalhe rotulo="Condomínio" valor={formatarMoeda(imovel.despesasCondominiais)} />
          <CampoDetalhe rotulo="IPTU" valor={formatarMoeda(imovel.valorIptu)} />
          <CampoDetalhe
            rotulo="Taxa administrativa"
            valor={formatarMoeda(contratoAtivo?.taxaAdministrativa)}
          />
        </dl>

        <BlocoTitulo>Periodicidade e vencimento</BlocoTitulo>
        <dl className="mb-6 grid gap-4 sm:grid-cols-2">
          <CampoDetalhe rotulo="Competência inicial" valor={imovel.competenciaInicial ?? "—"} />
          <CampoDetalhe rotulo="Propósito" valor={rotuloProposito(imovel.propositoLocacao)} />
          {ehLocacaoResidencial(imovel.tipo, imovel.propositoLocacao) ? (
            <CampoDetalhe
              rotulo="Opção de CBS"
              valor={
                imovel.opcaoTributariaCbs === "TarifaSocial"
                  ? "TarifaSocial (desconto + alíquota maior)"
                  : imovel.opcaoTributariaCbs === "SemTarifaSocial"
                    ? "SemTarifaSocial (alíquota reduzida)"
                    : "—"
              }
            />
          ) : null}
          <CampoDetalhe
            rotulo="Periodicidade"
            valor={
              contratoAtivo?.periodicidadeCobranca === "Semanal"
                ? contratoAtivo.tipoSemanaCobranca === "SemanaCompleta"
                  ? "Semanal — semana completa"
                  : "Semanal — semana útil"
                : contratoAtivo
                  ? "Mensal"
                  : "—"
            }
          />
          <CampoDetalhe
            rotulo="Vencimento"
            valor={
              !contratoAtivo
                ? "—"
                : contratoAtivo.periodicidadeCobranca === "Semanal"
                  ? contratoAtivo.tipoSemanaCobranca === "SemanaCompleta"
                    ? "Sábado (geração na segunda)"
                    : "Sexta-feira (geração na segunda)"
                  : `Dia ${contratoAtivo.diaVencimento}`
            }
          />
        </dl>

        {contratoAtivo ? (
          <>
            <BlocoTitulo>Contrato</BlocoTitulo>
            <dl className="grid gap-4 sm:grid-cols-2">
              <CampoDetalhe rotulo="Número" valor={contratoAtivo.numeroContrato} />
              <CampoDetalhe rotulo="Status" valor={<StatusBadge status={contratoAtivo.status} />} />
              <CampoDetalhe rotulo="Início" valor={formatarData(contratoAtivo.dataInicio)} />
              <CampoDetalhe rotulo="Fim previsto" valor={formatarData(contratoAtivo.dataFimPrevista)} />
              <CampoDetalhe
                rotulo="Cobrança automática"
                valor={contratoAtivo.cobrancaAutomatica ? "Sim" : "Não"}
              />
              <CampoDetalhe
                rotulo="Emite NFS-e"
                valor={contratoAtivo.emiteNfse ? "Sim" : "Não"}
              />
              <CampoDetalhe
                rotulo="Anexo"
                valor={
                  contratoAtivo.anexoPath ? (
                    <a
                      href={`/api/contratos/${contratoAtivo.id}/anexo`}
                      target="_blank"
                      rel="noopener noreferrer"
                      className="font-medium text-[#DB6838] underline-offset-2 hover:underline"
                    >
                      Baixar PDF — {contratoAtivo.numeroContrato}
                    </a>
                  ) : (
                    "—"
                  )
                }
              />
            </dl>
          </>
        ) : (
          <p className="text-sm text-muted-foreground">Nenhum contrato ativo neste imóvel.</p>
        )}
      </section>
    );
  }

  return (
    <section className="rounded-lg bg-card p-6 shadow-[0_2px_8px_rgba(0,0,0,0.1)] ring-1 ring-border">
      <div className="mb-5 flex flex-wrap items-start justify-between gap-3">
        <div>
          <h3 className="text-sm font-semibold">Cobrança</h3>
          <p className="mt-1 text-xs text-muted-foreground">
            Defina os valores e a periodicidade em um único salvamento.
          </p>
          <button
            type="button"
            className="mt-1 text-xs font-medium text-[#DB6838] underline-offset-2 hover:underline"
            onClick={onHistoricoContratos}
          >
            Ver histórico de contratos
          </button>
        </div>
        <div className="flex flex-wrap gap-2">
          {contratoAtivo ? (
            <>
              <Button
                type="button"
                className="h-8 rounded-[4px] px-3 text-xs"
                onClick={() => {
                  setErro(null);
                  setPainel("renovar");
                }}
              >
                Renovar contrato
              </Button>
              <Button
                type="button"
                variant="outline"
                className="h-8 rounded-[4px] px-3 text-xs"
                onClick={() => {
                  setErro(null);
                  setPainel("encerrar");
                }}
              >
                Encerrar
              </Button>
            </>
          ) : (
            <Button
              type="button"
              className="h-8 rounded-[4px] px-3 text-xs"
              disabled={listaInquilinos.length === 0}
              title={
                listaInquilinos.length === 0 ? "Inclua o inquilino antes do contrato." : undefined
              }
              onClick={() => {
                setErro(null);
                setPainel("criar");
              }}
            >
              Incluir contrato
            </Button>
          )}
        </div>
      </div>

      {contratoAtivo ? (
        <p className="mb-4 text-xs text-muted-foreground">
          Contrato <span className="font-medium text-foreground">{contratoAtivo.numeroContrato}</span>
          {" · "}
          <StatusBadge status={contratoAtivo.status} />
          {" · início "}
          {formatarData(contratoAtivo.dataInicio)}
          {contratoAtivo.anexoPath ? (
            <>
              {" · "}
              <a
                href={`/api/contratos/${contratoAtivo.id}/anexo`}
                target="_blank"
                rel="noopener noreferrer"
                className="font-medium text-[#DB6838] underline-offset-2 hover:underline"
              >
                Baixar PDF
              </a>
            </>
          ) : null}
        </p>
      ) : (
        <p className="mb-4 rounded-[4px] bg-[#FFF3CD] px-3 py-2 text-xs text-[#856404]">
          Preencha os valores abaixo e inclua o contrato. O primeiro salvamento completo acontece ao
          incluir o contrato; depois use o botão Salvar cobrança.
        </p>
      )}

      <form onSubmit={(e) => void onSalvarCobranca(e)}>
        <BlocoTitulo>Valores</BlocoTitulo>
        <div className="mb-6 grid gap-4 sm:grid-cols-2">
          <Campo rotulo="Aluguel" htmlFor="cobranca-aluguel">
            <Input
              id="cobranca-aluguel"
              inputMode="numeric"
              required
              placeholder="R$ 0,00"
              value={aluguel}
              onChange={(e) => {
                setErro(null);
                setAluguel(mascaraMoeda(e.target.value));
              }}
              className="h-10 rounded-[4px]"
            />
          </Campo>
          <Campo rotulo="Condomínio" htmlFor="cobranca-condominio">
            <Input
              id="cobranca-condominio"
              inputMode="numeric"
              placeholder="R$ 0,00"
              value={condominio}
              onChange={(e) => {
                setErro(null);
                setCondominio(mascaraMoeda(e.target.value));
              }}
              className="h-10 rounded-[4px]"
            />
          </Campo>
          <Campo rotulo="IPTU" htmlFor="cobranca-iptu">
            <Input
              id="cobranca-iptu"
              inputMode="numeric"
              placeholder="R$ 0,00"
              value={iptu}
              onChange={(e) => {
                setErro(null);
                setIptu(mascaraMoeda(e.target.value));
              }}
              className="h-10 rounded-[4px]"
            />
          </Campo>
          <Campo rotulo="Taxa administrativa" htmlFor="cobranca-taxa">
            <Input
              id="cobranca-taxa"
              inputMode="numeric"
              placeholder="R$ 0,00"
              value={taxaAdmin}
              onChange={(e) => {
                setErro(null);
                setTaxaAdmin(mascaraMoeda(e.target.value));
              }}
              className="h-10 rounded-[4px]"
            />
          </Campo>
        </div>

        <BlocoTitulo>Periodicidade e vencimento</BlocoTitulo>
        <div className="mb-6 grid gap-4 sm:grid-cols-2">
          <Campo rotulo="Competência inicial" htmlFor="cobranca-competencia">
            <Input
              id="cobranca-competencia"
              inputMode="numeric"
              placeholder="MM/AAAA"
              maxLength={7}
              value={competencia}
              onChange={(e) => setCompetencia(mascaraCompetencia(e.target.value))}
              className="h-10 rounded-[4px]"
            />
          </Campo>
          <Campo rotulo="Propósito da locação" htmlFor="cobranca-proposito">
            <select
              id="cobranca-proposito"
              value={proposito}
              onChange={(e) => setProposito(e.target.value)}
              className={selectClass}
            >
              <option value="">Selecione…</option>
              {PROPOSITOS.map((p) => (
                <option key={p.valor} value={p.valor}>
                  {p.rotulo}
                </option>
              ))}
            </select>
          </Campo>
          {residencial ? (
            <div className="sm:col-span-2">
              <p className="mb-2 text-sm font-medium">
                Na primeira NFS-e de imóvel residencial, selecione a opção de CBS:
              </p>
              <div className="grid gap-2">
                <label className="flex cursor-pointer items-start gap-2 rounded-[4px] border border-border p-3 text-sm">
                  <input
                    type="radio"
                    name="cobranca-opcao-cbs"
                    className="mt-0.5 size-4 accent-[#DB6838]"
                    checked={opcaoCbs === "TarifaSocial"}
                    onChange={() => {
                      setErro(null);
                      setOpcaoCbs("TarifaSocial");
                    }}
                  />
                  <span>TarifaSocial (desconto + alíquota maior)</span>
                </label>
                <label className="flex cursor-pointer items-start gap-2 rounded-[4px] border border-border p-3 text-sm">
                  <input
                    type="radio"
                    name="cobranca-opcao-cbs"
                    className="mt-0.5 size-4 accent-[#DB6838]"
                    checked={opcaoCbs === "SemTarifaSocial"}
                    onChange={() => {
                      setErro(null);
                      setOpcaoCbs("SemTarifaSocial");
                    }}
                  />
                  <span>SemTarifaSocial (alíquota reduzida)</span>
                </label>
              </div>
            </div>
          ) : null}
          <Campo rotulo="Periodicidade" htmlFor="cobranca-periodicidade">
            <select
              id="cobranca-periodicidade"
              className={selectClass}
              value={periodicidade}
              onChange={(e) =>
                setPeriodicidade(e.target.value === "Semanal" ? "Semanal" : "Mensal")
              }
            >
              <option value="Mensal">Mensal</option>
              <option value="Semanal">Semanal</option>
            </select>
          </Campo>
          {periodicidade === "Mensal" ? (
            <Campo rotulo="Dia de vencimento" htmlFor="cobranca-dia">
              <Input
                id="cobranca-dia"
                type="number"
                min={1}
                max={31}
                required
                value={diaVencimento}
                onChange={(e) => setDiaVencimento(e.target.value)}
                className="h-10 rounded-[4px]"
              />
            </Campo>
          ) : (
            <Campo rotulo="Tipo de semana" htmlFor="cobranca-tipo-semana">
              <select
                id="cobranca-tipo-semana"
                className={selectClass}
                value={tipoSemana}
                onChange={(e) =>
                  setTipoSemana(
                    e.target.value === "SemanaCompleta" ? "SemanaCompleta" : "SemanaUtil",
                  )
                }
              >
                <option value="SemanaUtil">Semana útil (vencimento na sexta)</option>
                <option value="SemanaCompleta">Semana completa (vencimento no sábado)</option>
              </select>
              <p className="text-xs text-muted-foreground">
                Geração automática na segunda-feira. Sem dia de vencimento.
              </p>
            </Campo>
          )}
        </div>

        <BlocoTitulo>Opções do contrato</BlocoTitulo>
        <div className="mb-6 grid gap-4 sm:grid-cols-2">
          <Campo rotulo="Fim previsto" htmlFor="cobranca-fim">
            <Input
              id="cobranca-fim"
              type="date"
              value={dataFimPrevista}
              onChange={(e) => setDataFimPrevista(e.target.value)}
              className="h-10 rounded-[4px]"
            />
          </Campo>
          <Campo rotulo="Anexo do contrato (PDF)" htmlFor="cobranca-anexo">
            <Input
              id="cobranca-anexo"
              type="file"
              accept="application/pdf,.pdf"
              onChange={(e) => {
                setErro(null);
                setAnexoArquivo(e.target.files?.[0] ?? null);
              }}
              className="h-10 rounded-[4px] pt-1.5 file:mr-3 file:rounded-[4px] file:border-0 file:bg-[#DB6838]/10 file:px-2 file:py-1 file:text-sm file:font-medium file:text-[#DB6838]"
            />
            <p className="text-xs text-muted-foreground">
              {anexoArquivo
                ? `Selecionado: ${anexoArquivo.name}`
                : contratoAtivo?.anexoPath
                  ? `Atual: ${nomeArquivoAnexo(contratoAtivo.anexoPath)}. Escolha outro PDF para substituir.`
                  : "Opcional. PDF até 10 MB."}
            </p>
          </Campo>
          <Campo rotulo="Juros atraso (%)" htmlFor="cobranca-juros">
            <Input
              id="cobranca-juros"
              inputMode="decimal"
              value={juros}
              onChange={(e) => {
                setErro(null);
                setJuros(mascaraPercentual(e.target.value));
              }}
              placeholder="Ex.: 2,00"
              className="h-10 rounded-[4px]"
            />
          </Campo>
          <Campo rotulo="Multa atraso (%)" htmlFor="cobranca-multa">
            <Input
              id="cobranca-multa"
              inputMode="decimal"
              value={multa}
              onChange={(e) => {
                setErro(null);
                setMulta(mascaraPercentual(e.target.value));
              }}
              placeholder="Ex.: 10,00"
              className="h-10 rounded-[4px]"
            />
          </Campo>
          <label className="flex items-start gap-2 text-sm sm:col-span-2">
            <input
              type="checkbox"
              className="mt-1"
              checked={cobrancaAutomatica}
              onChange={(e) => setCobrancaAutomatica(e.target.checked)}
            />
            <span>
              Cobrança automática
              <span className="mt-0.5 block text-xs text-muted-foreground">
                {periodicidade === "Semanal"
                  ? `Gera toda segunda-feira; vencimento ${tipoSemana === "SemanaCompleta" ? "no sábado" : "na sexta-feira"}.`
                  : "Gera no primeiro dia útil do mês."}
              </span>
            </span>
          </label>
          <label className="flex items-start gap-2 text-sm sm:col-span-2">
            <input
              type="checkbox"
              className="mt-1"
              checked={emiteNfse}
              onChange={(e) => setEmiteNfse(e.target.checked)}
            />
            <span>Emitir NFS-e na cobrança</span>
          </label>
        </div>

        {erro && !painel ? (
          <p className="mb-4 rounded-[4px] bg-[#f8d7da] px-3 py-2 text-sm text-[#721c24]" role="alert">
            {erro}
          </p>
        ) : null}

        <Button
          type="submit"
          disabled={pending || !contratoAtivo}
          className="h-9 rounded-[4px] px-4"
          title={!contratoAtivo ? "Inclua o contrato para salvar a cobrança." : undefined}
        >
          {pending && !painel ? "Salvando…" : "Salvar cobrança"}
        </Button>
      </form>

      <Dialog
        open={painel === "criar" || painel === "renovar"}
        onOpenChange={(aberto) => {
          if (!aberto) fecharPainel();
        }}
      >
        <DialogContent className="max-h-[90vh] overflow-y-auto sm:max-w-md">
          <form
            className="flex flex-col"
            onSubmit={(ev: FormEvent<HTMLFormElement>) => {
              ev.preventDefault();
              void onCriarOuRenovarContrato(new FormData(ev.currentTarget), painel === "renovar");
            }}
          >
            <DialogHeader className="border-0 px-0 pt-0">
              <DialogTitle className="pl-4">
                {painel === "renovar" ? "Renovar contrato" : "Incluir contrato"}
              </DialogTitle>
              <DialogDescription className="pl-4">
                {painel === "renovar"
                  ? "O contrato atual será encerrado. Valores e periodicidade vêm do formulário de Cobrança."
                  : "Informe identificação do contrato. Valores e periodicidade já estão no formulário."}
              </DialogDescription>
            </DialogHeader>
            <div className="grid gap-4 px-6 py-2">
              <Campo rotulo="Inquilino" htmlFor="inquilinoId">
                <select
                  id="inquilinoId"
                  name="inquilinoId"
                  required
                  defaultValue={inquilino?.id ?? listaInquilinos[0]?.id}
                  className={selectClass}
                >
                  {listaInquilinos.map((i) => (
                    <option key={i.id} value={i.id}>
                      {i.nome}
                    </option>
                  ))}
                </select>
              </Campo>
              <Campo rotulo="Número do contrato" htmlFor="numeroContrato">
                <Input id="numeroContrato" name="numeroContrato" required className="h-10 rounded-[4px]" />
              </Campo>
              <Campo rotulo="Início" htmlFor="dataInicio">
                <Input id="dataInicio" name="dataInicio" type="date" required className="h-10 rounded-[4px]" />
              </Campo>
              <p className="text-xs text-muted-foreground">
                Aluguel {aluguel || "—"} · Condomínio {condominio || "—"} · IPTU {iptu || "—"} · Taxa{" "}
                {taxaAdmin || "—"} · {periodicidade}
                {periodicidade === "Semanal"
                  ? tipoSemana === "SemanaCompleta"
                    ? " (semana completa)"
                    : " (semana útil)"
                  : ` · dia ${diaVencimento}`}
              </p>
            </div>
            {erro && painel ? (
              <p className="mx-6 mb-2 rounded-[4px] bg-[#f8d7da] px-3 py-2 text-sm text-[#721c24]" role="alert">
                {erro}
              </p>
            ) : null}
            <DialogFooter className="border-0 px-0 pb-0">
              <Button
                type="button"
                variant="secondary"
                className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]"
                onClick={fecharPainel}
              >
                Cancelar
              </Button>
              <Button type="submit" disabled={pending} className="h-9 rounded-[4px] px-4">
                {pending ? "Salvando…" : "Confirmar"}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      <Dialog
        open={painel === "encerrar"}
        onOpenChange={(aberto) => {
          if (!aberto) fecharPainel();
        }}
      >
        <DialogContent>
          <DialogHeader>
            <DialogTitle className="pl-4">Encerrar contrato</DialogTitle>
            <DialogDescription className="pl-4">
              O contrato {contratoAtivo?.numeroContrato} será encerrado e o imóvel ficará livre para
              renovação.
            </DialogDescription>
          </DialogHeader>
          {erro ? (
            <p className="rounded-[4px] bg-[#f8d7da] px-3 py-2 text-sm text-[#721c24]" role="alert">
              {erro}
            </p>
          ) : null}
          <DialogFooter>
            <Button
              type="button"
              variant="secondary"
              className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]"
              onClick={fecharPainel}
            >
              Cancelar
            </Button>
            <Button
              type="button"
              disabled={pending}
              className="h-9 rounded-[4px] bg-[#E74C3C] px-4 text-white hover:bg-[#C0392B]"
              onClick={() => void onEncerrarContrato()}
            >
              Encerrar
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </section>
  );
}

function BlocoTitulo({ children }: { children: ReactNode }) {
  return (
    <h4 className="mb-3 text-xs font-semibold uppercase tracking-wide text-muted-foreground">
      {children}
    </h4>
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
    <div className={cn("space-y-1.5", classe)}>
      <Label htmlFor={htmlFor}>{rotulo}</Label>
      {children}
    </div>
  );
}

function CampoDetalhe({ rotulo, valor }: { rotulo: string; valor: ReactNode }) {
  return (
    <div>
      <dt className="text-xs font-medium text-muted-foreground">{rotulo}</dt>
      <dd className="mt-0.5 text-sm">{valor}</dd>
    </div>
  );
}
