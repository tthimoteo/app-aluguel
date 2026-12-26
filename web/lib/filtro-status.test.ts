import { describe, expect, it } from "vitest";
import {
  OPCOES_STATUS_IMOVEL,
  OPCOES_STATUS_LOCADOR,
  rotuloStatus,
  statusParaApi,
  statusSelecionado,
} from "./filtro-status";

describe("filtro de status", () => {
  it("mostra só os ativos quando não há filtro ou o valor é inválido", () => {
    expect(statusSelecionado(undefined, OPCOES_STATUS_IMOVEL)).toBe("Ativo");
    expect(statusSelecionado("xyz", OPCOES_STATUS_IMOVEL)).toBe("Ativo");
    expect(statusParaApi(null, OPCOES_STATUS_LOCADOR)).toBe("Ativo");
  });

  it("aceita inativos, bloqueados (só locador) e todos", () => {
    expect(statusParaApi("inativo", OPCOES_STATUS_IMOVEL)).toBe("Inativo");
    expect(statusParaApi("Bloqueado", OPCOES_STATUS_LOCADOR)).toBe("Bloqueado");
    expect(statusParaApi("Bloqueado", OPCOES_STATUS_IMOVEL)).toBe("Ativo");
    expect(statusParaApi("todos", OPCOES_STATUS_IMOVEL)).toBeUndefined();
    expect(rotuloStatus("todos", OPCOES_STATUS_LOCADOR)).toBe("Todos");
  });
});
