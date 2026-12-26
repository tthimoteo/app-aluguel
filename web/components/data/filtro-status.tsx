"use client";

import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { selectClass } from "@/components/imoveis/campos-endereco";
import { Label } from "@/components/ui/label";
import { STATUS_PADRAO, statusSelecionado, type OpcaoStatus } from "@/lib/filtro-status";
import { cn } from "@/lib/utils";

/** Seletor de status que atualiza `?status=` mantendo os demais parâmetros da URL. */
export function FiltroStatus({
  opcoes,
  id = "filtro-status",
  className,
}: {
  opcoes: OpcaoStatus[];
  id?: string;
  className?: string;
}) {
  const router = useRouter();
  const pathname = usePathname();
  const search = useSearchParams();
  const valor = statusSelecionado(search.get("status"), opcoes);

  return (
    <div className={cn("flex items-center gap-2", className)}>
      <Label htmlFor={id} className="text-xs text-muted-foreground">
        Status
      </Label>
      <select
        id={id}
        value={valor}
        onChange={(e) => {
          const params = new URLSearchParams(search.toString());
          if (e.target.value === STATUS_PADRAO) params.delete("status");
          else params.set("status", e.target.value);
          const qs = params.toString();
          router.push(qs ? `${pathname}?${qs}` : pathname);
        }}
        className={cn(selectClass, "h-9 w-auto min-w-32")}
      >
        {opcoes.map((o) => (
          <option key={o.valor} value={o.valor}>
            {o.rotulo}
          </option>
        ))}
      </select>
    </div>
  );
}
