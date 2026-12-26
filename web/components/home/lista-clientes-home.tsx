import { CardField, DataList, DesktopTable, MobileCard } from "@/components/data/data-list";
import { EmptyState } from "@/components/data/empty-state";
import { StatusBadge } from "@/components/data/status-badge";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import type { Cliente, Plano } from "@/lib/api/types";
import { documentoCliente, nomeCliente, nomeDoPlano } from "@/lib/format";
import Link from "next/link";
import type { ReactNode } from "react";

export function ListaClientesHome({
  clientes,
  planos,
  filtro,
  vazio = "Nenhum locador cadastrado.",
}: {
  clientes: { itens: Cliente[]; total: number };
  planos: Plano[];
  filtro?: ReactNode;
  vazio?: string;
}) {
  return (
    <section>
      <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
        <h3 className="text-sm font-semibold">Locadores</h3>
        <div className="flex items-center gap-4">
          {filtro}
          <Link href="/clientes" className="text-sm font-medium text-primary hover:text-primary/80">
            Ver todos
          </Link>
        </div>
      </div>

      {clientes.itens.length === 0 ? (
        <EmptyState mensagem={vazio} />
      ) : (
        <DataList
          desktop={
            <DesktopTable>
              <Table>
                <TableHeader className="bg-[#34495e] [&_th]:text-white">
                  <TableRow className="hover:bg-transparent">
                    <TableHead className="text-white">Nome (razão social)</TableHead>
                    <TableHead className="text-white">CPF ou CNPJ</TableHead>
                    <TableHead className="text-white">Plano</TableHead>
                    <TableHead className="text-white">Status</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {clientes.itens.map((cliente) => (
                    <TableRow key={cliente.id}>
                      <TableCell className="font-medium">{nomeCliente(cliente)}</TableCell>
                      <TableCell>{documentoCliente(cliente)}</TableCell>
                      <TableCell>{nomeDoPlano(planos, cliente.planoId)}</TableCell>
                      <TableCell>
                        <StatusBadge status={cliente.status} />
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </DesktopTable>
          }
          mobile={clientes.itens.map((cliente) => (
            <MobileCard key={cliente.id}>
              <p className="mb-2 font-semibold">{nomeCliente(cliente)}</p>
              <CardField label="CPF ou CNPJ">{documentoCliente(cliente)}</CardField>
              <CardField label="Plano">{nomeDoPlano(planos, cliente.planoId)}</CardField>
              <CardField label="Status">
                <StatusBadge status={cliente.status} />
              </CardField>
            </MobileCard>
          ))}
        />
      )}
    </section>
  );
}
