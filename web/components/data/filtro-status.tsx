"use client";

import { useSearchParams } from "next/navigation";
import { selectClass } from "@/components/imoveis/campos-endereco";
import { Label } from "@/components/ui/label";
import { statusSelecionado, type OpcaoStatus } from "@/lib/filtro-status";
import { cn } from "@/lib/utils";

/**
 * Seletor de status que recarrega a página com `?status=`, mantendo os demais parâmetros.
 * Usa um formulário GET comum (navegação completa), como a busca das mesmas telas.
 */
export function FiltroStatus({
  opcoes,
  id = "filtro-status",
  className,
}: {
  opcoes: OpcaoStatus[];
  id?: string;
  className?: string;
}) {
  const search = useSearchParams();
  const valor = statusSelecionado(search.get("status"), opcoes);
  const outros = Array.from(search.entries()).filter(([chave]) => chave !== "status");

  return (
    <form method="get" className={cn("flex items-center gap-2", className)}>
      {outros.map(([chave, v]) => (
        <input key={chave} type="hidden" name={chave} value={v} />
      ))}
      <Label htmlFor={id} className="text-xs text-muted-foreground">
        Status
      </Label>
      <select
        id={id}
        name="status"
        defaultValue={valor}
        onChange={(e) => e.currentTarget.form?.requestSubmit()}
        className={cn(selectClass, "h-9 w-auto min-w-32")}
      >
        {opcoes.map((o) => (
          <option key={o.valor} value={o.valor}>
            {o.rotulo}
          </option>
        ))}
      </select>
      <noscript>
        <button type="submit" className="text-xs underline">
          Aplicar
        </button>
      </noscript>
    </form>
  );
}
