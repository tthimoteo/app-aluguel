import { describe, expect, it } from "vitest";
import {
  competenciaAtualParaPeriodicidade,
  competenciaSemanalAtual,
  rotuloSegundaDaSemana,
  segundaDaSemana,
} from "./competencia-semanal";

describe("competência semanal", () => {
  it("usa a segunda-feira da semana ISO, inclusive no domingo", () => {
    // 13/12/2026 é domingo; a segunda da semana ISO é 07/12/2026.
    const segunda = segundaDaSemana(2026, 12, 13);
    expect(segunda.toISOString().slice(0, 10)).toBe("2026-12-07");
  });

  it("preenche S50/2026 para a semana de 12/12/2026", () => {
    const sabado = new Date("2026-12-12T15:00:00-03:00");
    expect(competenciaSemanalAtual(sabado)).toBe("S50/2026");
    expect(rotuloSegundaDaSemana(sabado)).toBe("07/12/2026");
  });

  it("mantém o mês quando a cobrança é mensal", () => {
    const sabado = new Date("2026-12-12T15:00:00-03:00");
    expect(competenciaAtualParaPeriodicidade("Mensal", sabado)).toBe("12/2026");
    expect(competenciaAtualParaPeriodicidade("Semanal", sabado)).toBe("S50/2026");
  });
});
