import { describe, expect, it } from "vitest";
import {
  CBS_RESIDENCIAL_PADRAO,
  duracaoContratoEmDias,
  ehContratoCurtoPrazo,
  ibsCbsCompoemTotal,
  inicioCompetencia,
  resolverPercentualReducao,
  simularCbsResidencial,
} from "./cbs-residencial";

describe("composição de IBS/CBS no total da NFS-e", () => {
  it("calcula o início da competência mensal e semanal", () => {
    expect(inicioCompetencia("03/2027")).toBe("2027-03-01");
    expect(inicioCompetencia("S09/2027")).toBe("2027-03-01");
    expect(inicioCompetencia("S08/2027")).toBe("2027-02-22");
    expect(inicioCompetencia("13/2027")).toBeNull();
  });

  it("não soma IBS/CBS antes de 01/03/2027 e volta a somar depois", () => {
    expect(ibsCbsCompoemTotal("12/2026")).toBe(false);
    expect(ibsCbsCompoemTotal("02/2027")).toBe(false);
    expect(ibsCbsCompoemTotal("S08/2027")).toBe(false);
    expect(ibsCbsCompoemTotal("03/2027")).toBe(true);
    expect(ibsCbsCompoemTotal("S09/2027")).toBe(true);
  });
});

describe("cbs-residencial curto prazo", () => {
  it("calcula duração em dias (fim − início)", () => {
    expect(duracaoContratoEmDias("2026-01-01", "2026-03-31")).toBe(89);
    expect(duracaoContratoEmDias("2026-01-01", "2026-04-01")).toBe(90);
    expect(duracaoContratoEmDias("2026-01-01", null)).toBeNull();
  });

  it("aplica redução de 40% quando o período é inferior a 90 dias", () => {
    expect(ehContratoCurtoPrazo("2026-01-01", "2026-03-31")).toBe(true);
    expect(resolverPercentualReducao("2026-01-01", "2026-03-31")).toBe(40);

    const sim = simularCbsResidencial(3500, CBS_RESIDENCIAL_PADRAO, "2026-01-01", "2026-03-31");
    expect(sim.contratoCurtoPrazo).toBe(true);
    expect(sim.percentualReducaoAliquota).toBe(40);
    expect(sim.aliquotaCbsEfetivaPercentual).toBe(6.24);
    expect(sim.aliquotaIbsEfetivaPercentual).toBe(0.06);
    expect(sim.baseCalculo).toBe(2849);
    expect(sim.valorCbs).toBe(177.78);
    expect(sim.valorIbs).toBe(1.71);
  });

  it("mantém redução de 70% com 90 dias ou mais, ou sem data fim", () => {
    expect(resolverPercentualReducao("2026-01-01", "2026-04-01")).toBe(70);
    expect(resolverPercentualReducao("2026-01-01", null)).toBe(70);

    const sim = simularCbsResidencial(3500, CBS_RESIDENCIAL_PADRAO, "2026-01-01", "2026-04-01");
    expect(sim.contratoCurtoPrazo).toBe(false);
    expect(sim.percentualReducaoAliquota).toBe(70);
    expect(sim.aliquotaCbsEfetivaPercentual).toBe(3.12);
  });
});
