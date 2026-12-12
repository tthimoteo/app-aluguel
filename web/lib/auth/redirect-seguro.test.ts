import { describe, expect, it } from "vitest";
import { destinoPosLogin } from "@/lib/auth/redirect-seguro";

describe("destinoPosLogin", () => {
  it("aceita caminhos internos", () => {
    expect(destinoPosLogin("/imoveis")).toBe("/imoveis");
    expect(destinoPosLogin("/cobrancas/abc?x=1")).toBe("/cobrancas/abc?x=1");
  });

  it("rejeita redirecionamentos abertos", () => {
    expect(destinoPosLogin("//evil.example")).toBe("/inicio");
    expect(destinoPosLogin("/\\evil")).toBe("/inicio");
    expect(destinoPosLogin("https://evil.example")).toBe("/inicio");
    expect(destinoPosLogin("/login")).toBe("/inicio");
    expect(destinoPosLogin("/cadastro")).toBe("/inicio");
  });
});
