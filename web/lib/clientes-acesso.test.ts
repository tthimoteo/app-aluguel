import { describe, expect, it } from "vitest";
import { clientePreselecionado, filtrarClientesAcessiveis, podeGerenciarCadastros } from "./clientes-acesso";

describe("filtrarClientesAcessiveis", () => {
  const clientes = [
    { id: "1", nome: "Cliente Demo", detalhe: "Gestor" },
    { id: "2", nome: "Cliente Extra", detalhe: "Analista" },
  ];

  it("retorna todos sem termo", () => {
    expect(filtrarClientesAcessiveis(clientes)).toHaveLength(2);
  });

  it("filtra por nome", () => {
    const r = filtrarClientesAcessiveis(clientes, "extra");
    expect(r).toHaveLength(1);
    expect(r[0]?.id).toBe("2");
  });
});

describe("clientePreselecionado", () => {
  const clientes = [{ id: "a" }, { id: "b" }];

  it("usa o primeiro preferido que existe na lista", () => {
    expect(clientePreselecionado(clientes, "x", "b", "a")).toBe("b");
  });

  it("cai no primeiro cliente quando nenhum preferido bate", () => {
    expect(clientePreselecionado(clientes, "z")).toBe("a");
  });

  it("retorna vazio sem clientes", () => {
    expect(clientePreselecionado([], "a")).toBe("");
  });
});

describe("podeGerenciarCadastros", () => {
  const vinculos = [
    { clienteId: "A", perfil: "Gestor", status: "Ativo" },
    { clienteId: "B", perfil: "Analista", status: "Ativo" },
    { clienteId: "C", perfil: "Gestor", status: "Inativo" },
  ];
  const gestorEmA = { roles: ["Gestor"], clienteId: "A" };

  it("permite o Administrador em qualquer locador", () => {
    expect(podeGerenciarCadastros({ roles: ["Administrador"], clienteId: null }, [], "X")).toBe(true);
  });

  it("permite o Gestor no locador do login e em outro onde também é Gestor", () => {
    expect(podeGerenciarCadastros(gestorEmA, vinculos, "A")).toBe(true);
    expect(podeGerenciarCadastros(gestorEmA, [...vinculos, { clienteId: "D", perfil: "Gestor", status: "Ativo" }], "D")).toBe(true);
  });

  it("bloqueia o locador em que o usuário é Analista, mesmo logado como Gestor", () => {
    expect(podeGerenciarCadastros(gestorEmA, vinculos, "B")).toBe(false);
  });

  it("bloqueia vínculo inativo, locador sem vínculo e sessão de Analista", () => {
    expect(podeGerenciarCadastros(gestorEmA, vinculos, "C")).toBe(false);
    expect(podeGerenciarCadastros(gestorEmA, vinculos, "Z")).toBe(false);
    expect(podeGerenciarCadastros({ roles: ["Analista"], clienteId: "B" }, vinculos, "A")).toBe(false);
    expect(podeGerenciarCadastros({ roles: ["Analista"], clienteId: "B" }, vinculos, "B")).toBe(false);
  });
});
