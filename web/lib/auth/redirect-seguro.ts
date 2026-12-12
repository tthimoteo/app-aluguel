const PREFIXOS_PERMITIDOS = [
  "/inicio",
  "/clientes",
  "/imoveis",
  "/inquilinos",
  "/contratos",
  "/cobrancas",
  "/usuarios",
  "/relatorios",
  "/auditoria",
  "/minha-conta",
] as const;

/** Destino pós-login: só caminhos relativos internos da aplicação. */
export function destinoPosLogin(from: string | null | undefined): string {
  if (!from) return "/inicio";

  let path = from;
  try {
    path = decodeURIComponent(from);
  } catch {
    return "/inicio";
  }

  path = path.split("#")[0] ?? path;
  if (
    !path.startsWith("/") ||
    path.startsWith("//") ||
    path.includes("\\") ||
    path.includes("://") ||
    path.includes("@")
  ) {
    return "/inicio";
  }

  const pathname = (path.split("?")[0] ?? path).replace(/\/+$/, "") || "/";
  if (pathname === "/" || pathname === "/login" || pathname.startsWith("/login/")) {
    return "/inicio";
  }

  const permitido = PREFIXOS_PERMITIDOS.some(
    (prefixo) => pathname === prefixo || pathname.startsWith(`${prefixo}/`),
  );
  return permitido ? path : "/inicio";
}
