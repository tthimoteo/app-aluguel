import { Fragment } from "react";
import Link from "next/link";
import { redirect } from "next/navigation";
import { CardField, DataList, DesktopTable, MobileCard } from "@/components/data/data-list";
import { EmptyState } from "@/components/data/empty-state";
import { PageHeader } from "@/components/data/page-header";
import { StatusBadge } from "@/components/data/status-badge";
import { FiltrosCobranca } from "@/components/cobrancas/filtros-cobranca";
import { GerarCobrancaDialog, type ImovelParaCobranca } from "@/components/cobrancas/gerar-cobranca-dialog";
import { GerarPendentesButton } from "@/components/cobrancas/gerar-pendentes-button";
import { RecebimentoCobranca } from "@/components/cobrancas/recebimento-cobranca";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { ApiError, api } from "@/lib/api/server";
import { listarClientesAcessiveis } from "@/lib/clientes-acesso.server";
import { requireSession, temPerfil } from "@/lib/auth/session";
import { formatarMoeda } from "@/lib/format";

export default async function CobrancasPage({
  searchParams,
}: {
  searchParams: Promise<{
    imovelId?: string;
    clienteId?: string;
    pagamento?: string;
    dataInicio?: string;
    dataFim?: string;
  }>;
}) {
  const usuario = await requireSession();
  const ehAdmin = temPerfil(usuario, "Administrador");
  const me = await api.me();
  const { imovelId, clienteId, pagamento, dataInicio, dataFim } = await searchParams;

  if (!ehAdmin) {
    const vinculo =
      (me.clienteId ? me.clientes?.find((c) => c.clienteId === me.clienteId) : undefined) ??
      me.clientes?.[0];
    if (!vinculo?.permiteCobranca) redirect("/inicio");
  }

  const clientesAcesso = await listarClientesAcessiveis();
  const mostrarCliente = clientesAcesso.length > 1;
  const clienteFiltro =
    clienteId && clientesAcesso.some((c) => c.id === clienteId)
      ? clienteId
      : mostrarCliente
        ? undefined
        : clientesAcesso[0]?.id;

  let pagina;
  try {
    pagina = await api.cobrancas({
      clienteId: clienteFiltro,
      imovelId,
      pagamento,
      dataInicio,
      dataFim,
      take: 100,
    });
  } catch (e) {
    if (e instanceof ApiError && e.status === 400) {
      return (
        <div>
          <PageHeader titulo="Cobrança" descricao="Histórico de cobranças de aluguel com NFS-e." />
          <p className="text-sm text-destructive">{e.message}</p>
        </div>
      );
    }
    throw e;
  }

  const podeGerar = temPerfil(usuario, "Administrador", "Gestor", "Analista");

  const clientesParaImoveis = clienteFiltro
    ? [clienteFiltro]
    : clientesAcesso.map((c) => c.id);
  const paginasImoveis = await Promise.all(
    clientesParaImoveis.map((id) =>
      api.imoveis({ clienteId: id, take: 100 }).catch(() => ({ itens: [], total: 0, skip: 0, take: 0 })),
    ),
  );
  const imoveisPagina = { itens: paginasImoveis.flatMap((p) => p.itens) };

  const paginasContratos = await Promise.all(
    clientesParaImoveis.map((id) =>
      api.contratos({ clienteId: id, status: "Ativo", take: 100 }).catch(() => ({ itens: [], total: 0, skip: 0, take: 0 })),
    ),
  );
  const contratosPagina = { itens: paginasContratos.flatMap((p) => p.itens) };

  const contratosPorImovel = new Map(
    contratosPagina.itens.map((c) => [c.imovelId, c] as const),
  );
  const imoveisParaGerar: ImovelParaCobranca[] = imoveisPagina.itens
    .filter((i) => i.status === "Ativo")
    .map((i) => {
      const contrato = contratosPorImovel.get(i.id);
      return {
        id: i.id,
        nome: i.nome,
        tipo: i.tipo,
        propositoLocacao: i.propositoLocacao,
        competenciaInicial: i.competenciaInicial,
        diaVencimentoCobranca: i.diaVencimentoCobranca,
        despesasCondominiais: i.despesasCondominiais,
        valorIptu: i.valorIptu,
        valorAluguel: contrato?.valorAluguel ?? null,
        taxaAdministrativa: contrato?.taxaAdministrativa ?? null,
        diaVencimentoContrato: contrato?.diaVencimento ?? null,
        periodicidadeCobranca: contrato?.periodicidadeCobranca ?? null,
        tipoSemanaCobranca: contrato?.tipoSemanaCobranca ?? null,
        emiteNfse: contrato?.emiteNfse ?? true,
        temContratoAtivo: Boolean(contrato),
        contratoId: contrato?.id ?? null,
        contratoDataInicio: contrato?.dataInicio ?? null,
        contratoDataFimPrevista: contrato?.dataFimPrevista ?? null,
        opcaoTributariaCbs: i.opcaoTributariaCbs ?? null,
        contratoIdOpcaoTributariaCbs: i.contratoIdOpcaoTributariaCbs ?? null,
      };
    });

  return (
    <div>
      <PageHeader
        titulo="Cobrança"
        descricao="Histórico de cobranças por competência. Consulte NFS-e (XML/PDF) e recibo quando disponíveis."
        acao={
          podeGerar ? (
            <div className="flex flex-wrap gap-2">
              <GerarPendentesButton />
              <GerarCobrancaDialog imoveis={imoveisParaGerar} />
            </div>
          ) : null
        }
      />
      <FiltrosCobranca
        imovelId={imovelId}
        clienteId={clienteFiltro}
        pagamento={pagamento}
        dataInicio={dataInicio}
        dataFim={dataFim}
        mostrarCliente={mostrarCliente}
        imoveis={imoveisPagina.itens.map((i) => ({ id: i.id, nome: i.nome }))}
        clientes={clientesAcesso.map((c) => ({ id: c.id, nome: c.nome }))}
      />
      {pagina.itens.length === 0 ? (
        <EmptyState mensagem="Nenhuma cobrança encontrada. Ajuste os filtros ou aguarde novas emissões." />
      ) : (
        <DataList
          desktop={
            <DesktopTable>
              <Table>
                <TableHeader className="bg-[#34495e] [&_th]:text-white">
                  <TableRow className="hover:bg-transparent">
                    <TableHead className="text-white">Competência</TableHead>
                    <TableHead className="text-white">Imóvel</TableHead>
                    <TableHead className="text-white">Locatário</TableHead>
                    <TableHead className="text-white">Pagamento</TableHead>
                    <TableHead className="text-right text-white">Valor total</TableHead>
                    <TableHead className="text-white">Recebimento</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {pagina.itens.map((c) => {
                    const pendente = !c.temPagamento;
                    return (
                      <Fragment key={c.id}>
                        <TableRow className="hover:bg-transparent">
                          <TableCell
                            colSpan={6}
                            className="bg-muted/60 py-2 font-semibold whitespace-normal text-foreground"
                          >
                            {c.imovelNome} — {c.inquilinoNome ?? "Sem locatário"}
                          </TableCell>
                        </TableRow>
                        <TableRow>
                          <TableCell>
                            <Link
                              href={`/cobrancas/${c.id}`}
                              className={pendente ? "font-medium text-primary hover:underline" : "text-foreground hover:underline"}
                            >
                              {c.competencia}
                            </Link>
                          </TableCell>
                          <TableCell className="whitespace-normal">{c.imovelNome}</TableCell>
                          <TableCell className="whitespace-normal">{c.inquilinoNome ?? "—"}</TableCell>
                          <TableCell>
                            <StatusBadge status={c.temPagamento ? "Pago" : "Pendente"} />
                          </TableCell>
                          <TableCell className="text-right">{formatarMoeda(c.valorFaturado)}</TableCell>
                          <TableCell>
                            {pendente && podeGerar ? (
                              <RecebimentoCobranca
                                cobrancaId={c.id}
                                competencia={c.competencia}
                                valorFaturado={c.valorFaturado}
                              />
                            ) : (
                              "—"
                            )}
                          </TableCell>
                        </TableRow>
                      </Fragment>
                    );
                  })}
                </TableBody>
              </Table>
            </DesktopTable>
          }
          mobile={pagina.itens.map((c) => (
            <MobileCard key={c.id}>
              <p className="mb-2 rounded-md bg-muted/60 px-2 py-1 font-semibold">
                {c.imovelNome} — {c.inquilinoNome ?? "Sem locatário"}
              </p>
              <CardField label="Competência">
                <Link href={`/cobrancas/${c.id}`} className="font-medium text-primary hover:underline">
                  {c.competencia}
                </Link>
              </CardField>
              <CardField label="Imóvel">{c.imovelNome}</CardField>
              <CardField label="Locatário">{c.inquilinoNome ?? "—"}</CardField>
              <CardField label="Pagamento">
                <StatusBadge status={c.temPagamento ? "Pago" : "Pendente"} />
              </CardField>
              <CardField label="Valor total">{formatarMoeda(c.valorFaturado)}</CardField>
              {!c.temPagamento && podeGerar ? (
                <div className="pt-2">
                  <RecebimentoCobranca
                    cobrancaId={c.id}
                    competencia={c.competencia}
                    valorFaturado={c.valorFaturado}
                  />
                </div>
              ) : null}
            </MobileCard>
          ))}
        />
      )}
      <p className="mt-3 text-xs text-muted-foreground">{pagina.total} cobrança(s)</p>
    </div>
  );
}
