"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";
import { selectClass } from "@/components/imoveis/campos-endereco";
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
import { bff, BffError } from "@/lib/api/browser";
import type { OpcaoTributariaCbs } from "@/lib/api/types";
import {
  CBS_RESIDENCIAL_PADRAO,
  ehLocacaoResidencial,
  simularCbsResidencial,
  type CbsResidencialParametros,
} from "@/lib/cbs-residencial";
import {
  competenciaAtualParaPeriodicidade,
  rotuloSegundaDaSemana,
} from "@/lib/competencia-semanal";
import {
  competenciaValida,
  formatarMoeda,
  mascaraCompetencia,
  mascaraMoeda,
  moedaParaInput,
  parseMoeda,
} from "@/lib/format";

export type ImovelParaCobranca = {
  id: string;
  nome: string;
  tipo: string;
  propositoLocacao: string | null;
  competenciaInicial: string | null;
  diaVencimentoCobranca: number | null;
  despesasCondominiais: number | null;
  valorIptu: number | null;
  valorAluguel: number | null;
  taxaAdministrativa: number | null;
  diaVencimentoContrato: number | null;
  periodicidadeCobranca: string | null;
  tipoSemanaCobranca: string | null;
  emiteNfse: boolean;
  temContratoAtivo: boolean;
  contratoId: string | null;
  opcaoTributariaCbs: OpcaoTributariaCbs | string | null;
  contratoIdOpcaoTributariaCbs: string | null;
};

function formatarAliquota(pct: number): string {
  return `${pct.toLocaleString("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}%`;
}

export function GerarCobrancaDialog({ imoveis }: { imoveis: ImovelParaCobranca[] }) {
  const router = useRouter();
  const [aberto, setAberto] = useState(false);
  const [imovelId, setImovelId] = useState(imoveis[0]?.id ?? "");
  const [competencia, setCompetencia] = useState(() =>
    competenciaAtualParaPeriodicidade(imoveis[0]?.periodicidadeCobranca),
  );
  const [pending, setPending] = useState(false);

  const [incluirCondo, setIncluirCondo] = useState(true);
  const [incluirIptu, setIncluirIptu] = useState(true);
  const [incluirTaxa, setIncluirTaxa] = useState(false);
  const [emitirNfse, setEmitirNfse] = useState(true);
  const [aluguelTxt, setAluguelTxt] = useState("");
  const [condoTxt, setCondoTxt] = useState("");
  const [iptuTxt, setIptuTxt] = useState("");
  const [taxaTxt, setTaxaTxt] = useState("");
  const [diaVencimento, setDiaVencimento] = useState("10");
  const [opcaoCbs, setOpcaoCbs] = useState<OpcaoTributariaCbs | "">("");
  const [cbsParams, setCbsParams] = useState<CbsResidencialParametros>(CBS_RESIDENCIAL_PADRAO);
  const [erroEmissao, setErroEmissao] = useState<string | null>(null);

  const selecionado = useMemo(
    () => imoveis.find((i) => i.id === imovelId) ?? null,
    [imoveis, imovelId],
  );

  const residencial = Boolean(
    selecionado && ehLocacaoResidencial(selecionado.tipo, selecionado.propositoLocacao),
  );

  const opcaoCbsSalva =
    selecionado &&
    (selecionado.opcaoTributariaCbs === "TarifaSocial" ||
      selecionado.opcaoTributariaCbs === "SemTarifaSocial") &&
    (!selecionado.contratoId ||
      !selecionado.contratoIdOpcaoTributariaCbs ||
      selecionado.contratoIdOpcaoTributariaCbs === selecionado.contratoId)
      ? (selecionado.opcaoTributariaCbs as OpcaoTributariaCbs)
      : null;

  const precisaEscolherCbs = emitirNfse && residencial && !opcaoCbsSalva;
  const opcaoCbsEfetiva: OpcaoTributariaCbs | null = opcaoCbsSalva ?? (opcaoCbs || null);

  useEffect(() => {
    if (!aberto) return;
    let cancelado = false;
    void bff
      .obterParametrosCbsResidencial()
      .then((p) => {
        if (!cancelado) setCbsParams(p);
      })
      .catch(() => {
        if (!cancelado) setCbsParams(CBS_RESIDENCIAL_PADRAO);
      });
    return () => {
      cancelado = true;
    };
  }, [aberto]);

  useEffect(() => {
    if (!aberto) return;
    setCompetencia(competenciaAtualParaPeriodicidade(selecionado?.periodicidadeCobranca));
  }, [aberto, selecionado]);

  useEffect(() => {
    if (!selecionado) return;
    setAluguelTxt(moedaParaInput(selecionado.valorAluguel ?? 0));
    setCondoTxt(moedaParaInput(selecionado.despesasCondominiais ?? 0));
    setIptuTxt(moedaParaInput(selecionado.valorIptu ?? 0));
    setTaxaTxt(moedaParaInput(selecionado.taxaAdministrativa ?? 0));
    setIncluirCondo((selecionado.despesasCondominiais ?? 0) > 0);
    setIncluirIptu((selecionado.valorIptu ?? 0) > 0);
    setIncluirTaxa((selecionado.taxaAdministrativa ?? 0) > 0);
    setEmitirNfse(selecionado.emiteNfse);
    const dia = selecionado.diaVencimentoCobranca ?? selecionado.diaVencimentoContrato ?? 10;
    setDiaVencimento(String(dia));
    setOpcaoCbs("");
    setErroEmissao(null);
  }, [selecionado]);

  const aluguel = parseMoeda(aluguelTxt);
  const condo = incluirCondo ? parseMoeda(condoTxt) : 0;
  const iptu = incluirIptu ? parseMoeda(iptuTxt) : 0;
  const taxa = incluirTaxa ? parseMoeda(taxaTxt) : 0;
  const subtotal =
    (Number.isNaN(aluguel) ? 0 : aluguel) +
    (Number.isNaN(condo) ? 0 : condo) +
    (Number.isNaN(iptu) ? 0 : iptu) +
    (Number.isNaN(taxa) ? 0 : taxa);

  const simTarifa = simularCbsResidencial(
    Number.isNaN(aluguel) ? 0 : aluguel,
    "TarifaSocial",
    cbsParams,
  );
  const simSemTarifa = simularCbsResidencial(
    Number.isNaN(aluguel) ? 0 : aluguel,
    "SemTarifaSocial",
    cbsParams,
  );
  const simEfetiva =
    emitirNfse && residencial && opcaoCbsEfetiva
      ? simularCbsResidencial(Number.isNaN(aluguel) ? 0 : aluguel, opcaoCbsEfetiva, cbsParams)
      : null;
  const total = subtotal + (simEfetiva?.valorTributos ?? 0);

  async function onGerar() {
    if (!selecionado) {
      toast.error("Selecione um imóvel.");
      return;
    }
    const semanal = selecionado.periodicidadeCobranca === "Semanal";
    if (semanal) {
      if (!/^S\d{2}\/\d{4}$/.test(competencia.trim())) {
        toast.error("Informe a competência semanal no formato Sww/AAAA (ex.: S11/2026).");
        return;
      }
    } else if (!competenciaValida(competencia)) {
      toast.error("Informe a competência no formato MM/AAAA.");
      return;
    }
    if (!selecionado.temContratoAtivo) {
      toast.error("O imóvel precisa de contrato ativo para gerar a cobrança.");
      return;
    }
    if (!selecionado.competenciaInicial) {
      toast.error("Cadastre os dados de cobrança do imóvel (competência inicial) antes de gerar.");
      return;
    }
    if (Number.isNaN(aluguel) || aluguel < 0) {
      toast.error("Informe um valor válido para o aluguel.");
      return;
    }
    if (incluirCondo && (Number.isNaN(condo) || condo < 0)) {
      toast.error("Informe um valor válido para o condomínio.");
      return;
    }
    if (incluirIptu && (Number.isNaN(iptu) || iptu < 0)) {
      toast.error("Informe um valor válido para o IPTU.");
      return;
    }
    if (incluirTaxa && (Number.isNaN(taxa) || taxa < 0)) {
      toast.error("Informe um valor válido para a taxa administrativa.");
      return;
    }
    const dia = semanal ? 1 : Number(diaVencimento);
    if (!semanal && (!Number.isInteger(dia) || dia < 1 || dia > 31)) {
      toast.error("Dia de cobrança deve ser um número entre 1 e 31.");
      return;
    }
    if (total <= 0) {
      toast.error("O valor total da cobrança deve ser maior que zero.");
      return;
    }
    if (precisaEscolherCbs && !opcaoCbs) {
      toast.error("Selecione a opção de CBS (tarifa social ou alíquota reduzida) para a primeira NFS-e.");
      return;
    }

    setPending(true);
    setErroEmissao(null);
    try {
      const criada = await bff.gerarCobranca({
        imovelId: selecionado.id,
        competencia,
        valorAluguel: aluguel,
        incluirCondominio: incluirCondo,
        valorCondominio: incluirCondo ? condo : 0,
        incluirIptu,
        valorIptu: incluirIptu ? iptu : 0,
        incluirTaxaAdministrativa: incluirTaxa,
        valorTaxaAdministrativa: incluirTaxa ? taxa : 0,
        diaVencimento: dia,
        emitirNfse,
        opcaoTributariaCbs: precisaEscolherCbs ? opcaoCbs || null : undefined,
      });
      toast.success(
        emitirNfse
          ? `Cobrança ${criada.competencia} gerada com NFS-e.`
          : `Cobrança ${criada.competencia} gerada (sem NFS-e).`,
      );
      setAberto(false);
      router.push(`/cobrancas/${criada.id}`);
      router.refresh();
    } catch (e) {
      const msg =
        e instanceof BffError
          ? e.message
          : emitirNfse
            ? "Não foi possível emitir a NFS-e. Tente novamente ou verifique o certificado e os dados fiscais."
            : "Não foi possível gerar a cobrança.";
      setErroEmissao(msg);
      toast.error(msg);
    } finally {
      setPending(false);
    }
  }

  if (imoveis.length === 0) return null;

  return (
    <>
      <Button type="button" className="h-9 rounded-[4px] px-4" onClick={() => setAberto(true)}>
        Gerar nova cobrança
      </Button>
      <Dialog
        open={aberto}
        onOpenChange={(open) => {
          setAberto(open);
          if (!open) setErroEmissao(null);
        }}
      >
        <DialogContent className="sm:max-w-lg">
          <div className="m-[10px] flex max-h-[80vh] flex-col gap-4 overflow-y-auto">
            <DialogHeader className="border-0 p-0 pr-10">
              <DialogTitle>Gerar nova cobrança</DialogTitle>
              <DialogDescription>
                Ajuste os valores a partir do cadastro do imóvel e do contrato. Um imóvel não pode ter
                duas cobranças na mesma competência.
              </DialogDescription>
            </DialogHeader>

            {erroEmissao ? (
              <div
                role="alert"
                className="rounded-[4px] border border-[#E74C3C]/40 bg-[#E74C3C]/10 px-3 py-2 text-sm text-[#C0392B] dark:text-[#FF8A80]"
              >
                <p className="font-medium">Erro na emissão</p>
                <p className="mt-1 whitespace-pre-wrap break-words">{erroEmissao}</p>
              </div>
            ) : null}

            <div className="grid gap-3">
              <div className="flex flex-col gap-1.5">
                <Label htmlFor="gerar-imovel">Imóvel</Label>
                <select
                  id="gerar-imovel"
                  value={imovelId}
                  onChange={(e) => setImovelId(e.target.value)}
                  className={selectClass}
                >
                  {imoveis.map((i) => (
                    <option key={i.id} value={i.id}>
                      {i.nome}
                      {!i.temContratoAtivo ? " (sem contrato ativo)" : ""}
                      {!i.competenciaInicial ? " (sem dados de cobrança)" : ""}
                    </option>
                  ))}
                </select>
              </div>

              <div className="grid gap-3 sm:grid-cols-2">
                <div className="flex flex-col gap-1.5">
                  <Label htmlFor="gerar-competencia">Competência</Label>
                  <Input
                    id="gerar-competencia"
                    value={competencia}
                    onChange={(e) =>
                      setCompetencia(
                        selecionado?.periodicidadeCobranca === "Semanal"
                          ? e.target.value.toUpperCase()
                          : mascaraCompetencia(e.target.value),
                      )
                    }
                    placeholder={
                      selecionado?.periodicidadeCobranca === "Semanal" ? "Sww/AAAA" : "MM/AAAA"
                    }
                    className="h-10 rounded-[4px]"
                  />
                  {selecionado?.periodicidadeCobranca === "Semanal" ? (
                    <p className="text-xs text-muted-foreground">
                      Segunda-feira da semana: {rotuloSegundaDaSemana()}
                    </p>
                  ) : null}
                  {selecionado?.competenciaInicial ? (
                    <p className="text-xs text-muted-foreground">
                      Inicial do imóvel: {selecionado.competenciaInicial}
                    </p>
                  ) : null}
                </div>
                {selecionado?.periodicidadeCobranca === "Semanal" ? (
                  <div className="flex flex-col justify-end gap-1.5">
                    <p className="text-sm text-muted-foreground">
                      Vencimento:{" "}
                      {selecionado.tipoSemanaCobranca === "SemanaCompleta"
                        ? "sábado (semana completa)"
                        : "sexta-feira (semana útil)"}
                      . Sem dia de vencimento.
                    </p>
                  </div>
                ) : (
                  <div className="flex flex-col gap-1.5">
                    <Label htmlFor="gerar-dia">Dia de cobrança</Label>
                    <Input
                      id="gerar-dia"
                      type="number"
                      min={1}
                      max={31}
                      value={diaVencimento}
                      onChange={(e) => setDiaVencimento(e.target.value)}
                      className="h-10 rounded-[4px]"
                    />
                  </div>
                )}
              </div>

              <div className="flex flex-col gap-1.5">
                <Label htmlFor="gerar-aluguel">Valor do aluguel</Label>
                <Input
                  id="gerar-aluguel"
                  value={aluguelTxt}
                  onChange={(e) => setAluguelTxt(mascaraMoeda(e.target.value))}
                  className="h-10 rounded-[4px]"
                />
              </div>

              <div className="rounded-[4px] border border-border p-3">
                <label className="flex items-center gap-2 text-sm font-medium">
                  <input
                    type="checkbox"
                    checked={incluirCondo}
                    onChange={(e) => setIncluirCondo(e.target.checked)}
                    className="size-4 rounded border-input accent-[#DB6838]"
                  />
                  Considerar condomínio
                </label>
                <div className="mt-2 flex flex-col gap-1.5">
                  <Label htmlFor="gerar-condo" className="text-xs text-muted-foreground">
                    Valor do condomínio
                  </Label>
                  <Input
                    id="gerar-condo"
                    value={condoTxt}
                    onChange={(e) => setCondoTxt(mascaraMoeda(e.target.value))}
                    disabled={!incluirCondo}
                    className="h-10 rounded-[4px]"
                  />
                </div>
              </div>

              <div className="rounded-[4px] border border-border p-3">
                <label className="flex items-center gap-2 text-sm font-medium">
                  <input
                    type="checkbox"
                    checked={incluirIptu}
                    onChange={(e) => setIncluirIptu(e.target.checked)}
                    className="size-4 rounded border-input accent-[#DB6838]"
                  />
                  Considerar IPTU
                </label>
                <div className="mt-2 flex flex-col gap-1.5">
                  <Label htmlFor="gerar-iptu" className="text-xs text-muted-foreground">
                    Valor do IPTU
                  </Label>
                  <Input
                    id="gerar-iptu"
                    value={iptuTxt}
                    onChange={(e) => setIptuTxt(mascaraMoeda(e.target.value))}
                    disabled={!incluirIptu}
                    className="h-10 rounded-[4px]"
                  />
                </div>
              </div>

              <div className="rounded-[4px] border border-border p-3">
                <label className="flex items-center gap-2 text-sm font-medium">
                  <input
                    type="checkbox"
                    checked={incluirTaxa}
                    onChange={(e) => setIncluirTaxa(e.target.checked)}
                    className="size-4 rounded border-input accent-[#DB6838]"
                  />
                  Considerar taxa administrativa
                </label>
                <div className="mt-2 flex flex-col gap-1.5">
                  <Label htmlFor="gerar-taxa" className="text-xs text-muted-foreground">
                    Valor da taxa administrativa
                  </Label>
                  <Input
                    id="gerar-taxa"
                    value={taxaTxt}
                    onChange={(e) => setTaxaTxt(mascaraMoeda(e.target.value))}
                    disabled={!incluirTaxa}
                    className="h-10 rounded-[4px]"
                  />
                </div>
              </div>

              <label className="flex items-center gap-2 rounded-[4px] border border-border p-3 text-sm font-medium">
                <input
                  type="checkbox"
                  checked={emitirNfse}
                  onChange={(e) => setEmitirNfse(e.target.checked)}
                  className="size-4 rounded border-input accent-[#DB6838]"
                />
                Emitir NFS-e nesta cobrança
              </label>

              {emitirNfse && residencial ? (
                <div className="rounded-[4px] border border-border p-3">
                  <p className="text-sm font-medium text-[#2C3E50] dark:text-foreground">
                    Opção de CBS (locação residencial)
                  </p>
                  {opcaoCbsSalva ? (
                    <p className="mt-1 text-xs text-muted-foreground">
                      Opção já definida na primeira NFS-e deste contrato e válida até o fim da
                      vigência.
                    </p>
                  ) : (
                    <p className="mt-1 text-xs text-muted-foreground">
                      Escolha na primeira emissão. A opção fica salva para este imóvel até o
                      encerramento do contrato.
                    </p>
                  )}

                  <div className="mt-3 grid gap-2">
                    <label
                      className={`flex cursor-pointer flex-col gap-1 rounded-[4px] border p-3 text-sm ${
                        opcaoCbsEfetiva === "TarifaSocial"
                          ? "border-[#DB6838] bg-[#DB6838]/5"
                          : "border-border"
                      } ${opcaoCbsSalva ? "cursor-default opacity-90" : ""}`}
                    >
                      <span className="flex items-start gap-2 font-medium">
                        <input
                          type="radio"
                          name="opcao-cbs"
                          className="mt-0.5 size-4 accent-[#DB6838]"
                          checked={opcaoCbsEfetiva === "TarifaSocial"}
                          disabled={Boolean(opcaoCbsSalva)}
                          onChange={() => setOpcaoCbs("TarifaSocial")}
                        />
                        Tarifa social — desconto de {formatarMoeda(cbsParams.descontoTarifaSocial)}{" "}
                        + CBS {formatarAliquota(cbsParams.aliquotaTarifaSocialPercentual)}
                        {" / "}IBS {formatarAliquota(cbsParams.aliquotaIbsTarifaSocialPercentual)}
                      </span>
                      <span className="pl-6 text-xs text-muted-foreground">
                        Base {formatarMoeda(simTarifa.baseCalculo)} → CBS{" "}
                        {formatarMoeda(simTarifa.valorCbs)} + IBS {formatarMoeda(simTarifa.valorIbs)}
                      </span>
                    </label>

                    <label
                      className={`flex cursor-pointer flex-col gap-1 rounded-[4px] border p-3 text-sm ${
                        opcaoCbsEfetiva === "SemTarifaSocial"
                          ? "border-[#DB6838] bg-[#DB6838]/5"
                          : "border-border"
                      } ${opcaoCbsSalva ? "cursor-default opacity-90" : ""}`}
                    >
                      <span className="flex items-start gap-2 font-medium">
                        <input
                          type="radio"
                          name="opcao-cbs"
                          className="mt-0.5 size-4 accent-[#DB6838]"
                          checked={opcaoCbsEfetiva === "SemTarifaSocial"}
                          disabled={Boolean(opcaoCbsSalva)}
                          onChange={() => setOpcaoCbs("SemTarifaSocial")}
                        />
                        Sem tarifa social — CBS{" "}
                        {formatarAliquota(cbsParams.aliquotaSemTarifaSocialPercentual)}
                        {" / "}IBS {formatarAliquota(cbsParams.aliquotaIbsSemTarifaSocialPercentual)}{" "}
                        sobre o aluguel
                      </span>
                      <span className="pl-6 text-xs text-muted-foreground">
                        Base {formatarMoeda(simSemTarifa.baseCalculo)} → CBS{" "}
                        {formatarMoeda(simSemTarifa.valorCbs)} + IBS{" "}
                        {formatarMoeda(simSemTarifa.valorIbs)}
                      </span>
                    </label>
                  </div>

                  {simEfetiva ? (
                    <dl className="mt-3 grid gap-1.5 rounded-[4px] bg-[#F8F9FA] p-3 text-xs dark:bg-muted/40">
                      <Linha
                        rotulo="Desconto aplicado"
                        valor={formatarMoeda(simEfetiva.descontoAplicado)}
                      />
                      <Linha
                        rotulo="Base de cálculo IBS/CBS"
                        valor={formatarMoeda(simEfetiva.baseCalculo)}
                      />
                      <Linha
                        rotulo="Alíquota CBS"
                        valor={formatarAliquota(simEfetiva.aliquotaCbsPercentual)}
                      />
                      <Linha
                        rotulo="Alíquota IBS"
                        valor={formatarAliquota(simEfetiva.aliquotaIbsPercentual)}
                      />
                      <Linha rotulo="CBS" valor={formatarMoeda(simEfetiva.valorCbs)} />
                      <Linha rotulo="IBS" valor={formatarMoeda(simEfetiva.valorIbs)} />
                      <Linha
                        rotulo="IBS + CBS"
                        valor={formatarMoeda(simEfetiva.valorTributos)}
                        destaque
                      />
                    </dl>
                  ) : null}
                </div>
              ) : null}
              {selecionado?.periodicidadeCobranca === "Semanal" ? (
                <p className="text-xs text-muted-foreground">
                  Contrato semanal: a competência usa a segunda-feira da semana atual. Geração automática na segunda;
                  vencimento:{" "}
                  {selecionado.tipoSemanaCobranca === "SemanaCompleta" ? "sábado" : "sexta-feira"}.
                </p>
              ) : null}
            </div>

            <dl className="grid gap-2 rounded-[4px] border border-border bg-[#F8F9FA] p-3 text-sm dark:bg-muted/40">
              <Linha rotulo="Aluguel" valor={formatarMoeda(Number.isNaN(aluguel) ? 0 : aluguel)} />
              <Linha
                rotulo="Condomínio"
                valor={incluirCondo ? formatarMoeda(Number.isNaN(condo) ? 0 : condo) : "Não considerado"}
              />
              <Linha
                rotulo="IPTU"
                valor={incluirIptu ? formatarMoeda(Number.isNaN(iptu) ? 0 : iptu) : "Não considerado"}
              />
              <Linha
                rotulo="Taxa administrativa"
                valor={incluirTaxa ? formatarMoeda(Number.isNaN(taxa) ? 0 : taxa) : "Não considerada"}
              />
              {simEfetiva ? (
                <>
                  <Linha rotulo="CBS (só sobre aluguel)" valor={formatarMoeda(simEfetiva.valorCbs)} />
                  <Linha rotulo="IBS (só sobre aluguel)" valor={formatarMoeda(simEfetiva.valorIbs)} />
                </>
              ) : null}
              <Linha rotulo="Total da cobrança" valor={formatarMoeda(total)} destaque />
              <Linha
                rotulo="NFS-e"
                valor={emitirNfse ? "Será emitida" : "Não emitir"}
              />
            </dl>

            <DialogFooter className="border-0 p-0">
              <Button
                type="button"
                variant="secondary"
                className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]"
                onClick={() => setAberto(false)}
                disabled={pending}
              >
                Cancelar
              </Button>
              <Button type="button" className="h-9 rounded-[4px]" disabled={pending} onClick={() => void onGerar()}>
                {pending ? "Gerando…" : "Gerar cobrança"}
              </Button>
            </DialogFooter>
          </div>
        </DialogContent>
      </Dialog>
    </>
  );
}

function Linha({
  rotulo,
  valor,
  destaque,
}: {
  rotulo: string;
  valor: string;
  destaque?: boolean;
}) {
  return (
    <div className="flex items-center justify-between gap-3">
      <dt className={destaque ? "font-semibold" : "text-muted-foreground"}>{rotulo}</dt>
      <dd className={destaque ? "font-semibold text-primary" : "font-medium"}>{valor}</dd>
    </div>
  );
}
