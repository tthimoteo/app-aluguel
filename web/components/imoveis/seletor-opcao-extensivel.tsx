"use client";

import { useState } from "react";
import { selectClass } from "@/components/imoveis/campos-endereco";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";

const NOVA = "__nova__";

/**
 * Lista de valores com opção de cadastrar um novo. O valor novo é gravado no catálogo
 * do locador quando o imóvel é salvo.
 */
export function SeletorOpcaoExtensivel({
  id,
  rotulo,
  rotuloNovo,
  opcoes,
  valor,
  onChange,
  maxLength = 60,
}: {
  id: string;
  rotulo: string;
  rotuloNovo: string;
  opcoes: string[];
  valor: string;
  onChange: (valor: string) => void;
  maxLength?: number;
}) {
  const [novo, setNovo] = useState(false);
  const lista = valor && !opcoes.includes(valor) && !novo ? [...opcoes, valor] : opcoes;

  return (
    <div className="flex flex-col gap-1.5">
      <Label htmlFor={id} className="text-[#333] dark:text-foreground">
        {rotulo} <span className="font-normal text-muted-foreground">(opcional)</span>
      </Label>
      <select
        id={id}
        value={novo ? NOVA : valor}
        onChange={(e) => {
          if (e.target.value === NOVA) {
            setNovo(true);
            onChange("");
          } else {
            setNovo(false);
            onChange(e.target.value);
          }
        }}
        className={selectClass}
      >
        <option value="">Não informado</option>
        {lista.map((o) => (
          <option key={o} value={o}>
            {o}
          </option>
        ))}
        <option value={NOVA}>+ {rotuloNovo}</option>
      </select>
      {novo ? (
        <>
          <Input
            id={`${id}-novo`}
            aria-label={rotuloNovo}
            autoFocus
            maxLength={maxLength}
            value={valor}
            onChange={(e) => onChange(e.target.value)}
            placeholder="Digite o novo tipo"
            className="h-10 rounded-[4px]"
          />
          <p className="text-xs text-muted-foreground">Será adicionado à lista deste locador ao salvar o imóvel.</p>
        </>
      ) : null}
    </div>
  );
}
