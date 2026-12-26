import type {
  CertificadoDigital,
  Cliente,
  CbsResidencialParametros,
  CobrancaDetalhe,
  AssinaturaAtual,
  CancelarAssinaturaResultado,
  ContratarPlanoResultado,
  GerarCobrancaProximoVencimentoResultado,
  ListarPagamentosAssinaturaResultado,
  Contrato,
  Imovel,
  Inquilino,
  OpcaoTributariaCbs,
  OpcaoImovelItem,
  OpcoesImovel,
  TipoOpcaoImovel,
  PagamentoPlanoPix,
  RemoverCobrancaResultado,
  Usuario,
} from "@/lib/api/types";
import type { EnderecoViaCep } from "@/lib/cep";
import { mensagemApiErro } from "@/lib/api/erro";

export class BffError extends Error {
  constructor(
    public readonly status: number,
    message: string,
  ) {
    super(message);
    this.name = "BffError";
  }
}

async function bffFetch<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(path, {
    ...init,
    headers: {
      Accept: "application/json",
      ...(init?.body ? { "Content-Type": "application/json" } : {}),
      ...init?.headers,
    },
    cache: "no-store",
  });

  if (res.status === 204) {
    return undefined as T;
  }

  const texto = await res.text();
  const body = texto ? (JSON.parse(texto) as unknown) : null;

  if (!res.ok) {
    if (
      res.status === 402 &&
      typeof window !== "undefined" &&
      !window.location.pathname.startsWith("/minha-conta") &&
      !window.location.pathname.startsWith("/login")
    ) {
      window.location.assign("/minha-conta?regularizar=1");
    }
    throw new BffError(res.status, mensagemApiErro(body));
  }

  return body as T;
}

export type UsuarioPorCpf = {
  id: string;
  nome: string;
  email: string;
  telefone: string | null;
  cpf: string;
  jaNoCliente: boolean;
};

export type NovoUsuarioInput = {
  clienteId: string;
  nome: string;
  email: string;
  cpf?: string | null;
  telefone?: string | null;
  perfil: "Gestor" | "Analista";
  senha?: string | null;
};

export type AtualizacaoUsuarioInput = {
  nome: string;
  email: string;
  telefone?: string | null;
  perfil: "Gestor" | "Analista";
  status: "Ativo" | "Inativo" | "Bloqueado";
};

export type NovoImovelInput = {
  clienteId: string;
  nome: string;
  tipo: "Residencial" | "Comercial" | "Galpao" | "Sala" | "Outro";
  numeroIptu?: string | null;
  numeroMatricula?: string | null;
  finalidade?: string | null;
  areaSetor?: string | null;
  endereco?: {
    logradouro?: string | null;
    numero?: string | null;
    complemento?: string | null;
    bairro?: string | null;
    cidade?: string | null;
    uf?: string | null;
    cep?: string | null;
  } | null;
};

export type AtualizacaoImovelInput = {
  nome: string;
  tipo: NovoImovelInput["tipo"];
  numeroIptu?: string | null;
  numeroMatricula?: string | null;
  finalidade?: string | null;
  areaSetor?: string | null;
  status: "Ativo" | "Inativo";
  endereco?: NovoImovelInput["endereco"];
};

export type CobrancaImovelInput = {
  competenciaInicial?: string | null;
  propositoLocacao?:
    | "Comercial"
    | "Residencial"
    | "AdministracaoDeImoveis"
    | "IntermediacaoImobiliaria"
    | null;
  diaVencimentoCobranca?: number | null;
  despesasCondominiais?: number | null;
  valorIptu?: number | null;
  opcaoTributariaCbs?: "TarifaSocial" | "SemTarifaSocial" | null; // legado; ignorado pelo backend
};

export type NovoInquilinoInput = {
  clienteId: string;
  imovelId?: string | null;
  tipoPessoa: "PF" | "PJ";
  nome: string;
  documento: string;
  inscricaoMunicipal?: string | null;
  telefone?: string | null;
  email?: string | null;
  endereco?: NovoImovelInput["endereco"];
};

export type AtualizacaoInquilinoInput = {
  nome: string;
  inscricaoMunicipal?: string | null;
  telefone?: string | null;
  email?: string | null;
  status: "Ativo" | "Inativo";
  endereco?: NovoImovelInput["endereco"];
};

export type NovoContratoInput = {
  imovelId: string;
  inquilinoId: string;
  numeroContrato: string;
  dataInicio: string;
  dataFimPrevista?: string | null;
  diaVencimento: number;
  valorAluguel: number;
  jurosAtrasoPct?: number | null;
  multaAtrasoPct?: number | null;
  periodicidadeCobranca?: "Mensal" | "Semanal";
  tipoSemanaCobranca?: "SemanaUtil" | "SemanaCompleta" | null;
  cobrancaAutomatica?: boolean;
  taxaAdministrativa?: number | null;
  emiteNfse?: boolean;
};

export type AtualizacaoContratoInput = {
  dataFimPrevista?: string | null;
  diaVencimento: number;
  valorAluguel: number;
  jurosAtrasoPct?: number | null;
  multaAtrasoPct?: number | null;
  periodicidadeCobranca?: "Mensal" | "Semanal";
  tipoSemanaCobranca?: "SemanaUtil" | "SemanaCompleta" | null;
  cobrancaAutomatica?: boolean;
  taxaAdministrativa?: number | null;
  emiteNfse?: boolean;
};

export const bff = {
  usuario: (id: string, clienteId?: string) =>
    bffFetch<Usuario>(`/api/usuarios/${id}${clienteId ? `?clienteId=${encodeURIComponent(clienteId)}` : ""}`),
  usuarioPorCpf: (clienteId: string, cpf: string) =>
    bffFetch<UsuarioPorCpf | null>(
      `/api/usuarios/por-cpf?clienteId=${encodeURIComponent(clienteId)}&cpf=${encodeURIComponent(cpf)}`,
    ),
  criarUsuario: (dados: NovoUsuarioInput) =>
    bffFetch<Usuario>("/api/usuarios", { method: "POST", body: JSON.stringify(dados) }),
  atualizarUsuario: (id: string, dados: AtualizacaoUsuarioInput, clienteId?: string) =>
    bffFetch<Usuario>(
      `/api/usuarios/${id}${clienteId ? `?clienteId=${encodeURIComponent(clienteId)}` : ""}`,
      { method: "PUT", body: JSON.stringify(dados) },
    ),
  removerUsuario: (id: string, clienteId?: string) =>
    bffFetch<void>(
      `/api/usuarios/${id}${clienteId ? `?clienteId=${encodeURIComponent(clienteId)}` : ""}`,
      { method: "DELETE" },
    ),
  alterarSenhaUsuario: (id: string, novaSenha: string, clienteId?: string) =>
    bffFetch<void>(
      `/api/usuarios/${id}/senha${clienteId ? `?clienteId=${encodeURIComponent(clienteId)}` : ""}`,
      { method: "POST", body: JSON.stringify({ novaSenha }) },
    ),
  opcoesImovel: (clienteId: string) =>
    bffFetch<OpcoesImovel>(`/api/imoveis/opcoes?clienteId=${encodeURIComponent(clienteId)}`),
  criarOpcaoImovel: (clienteId: string, tipo: TipoOpcaoImovel, nome: string) =>
    bffFetch<OpcaoImovelItem>("/api/imoveis/opcoes", {
      method: "POST",
      body: JSON.stringify({ clienteId, tipo, nome }),
    }),
  atualizarOpcaoImovel: (id: string, nome: string) =>
    bffFetch<OpcaoImovelItem>(`/api/imoveis/opcoes/${id}`, { method: "PUT", body: JSON.stringify({ nome }) }),
  removerOpcaoImovel: (id: string) =>
    bffFetch<{ imoveisAfetados: number }>(`/api/imoveis/opcoes/${id}`, { method: "DELETE" }),
  criarImovel: (dados: NovoImovelInput) =>
    bffFetch<Imovel>("/api/imoveis", { method: "POST", body: JSON.stringify(dados) }),
  atualizarImovel: (id: string, dados: AtualizacaoImovelInput) =>
    bffFetch<Imovel>(`/api/imoveis/${id}`, { method: "PUT", body: JSON.stringify(dados) }),
  definirCobrancaImovel: (id: string, dados: CobrancaImovelInput) =>
    bffFetch<Imovel>(`/api/imoveis/${id}/cobranca`, { method: "PUT", body: JSON.stringify(dados) }),
  consultarCep: (cep: string) => bffFetch<EnderecoViaCep>(`/api/cep/${encodeURIComponent(cep)}`),
  criarInquilino: (dados: NovoInquilinoInput) =>
    bffFetch<Inquilino>("/api/inquilinos", { method: "POST", body: JSON.stringify(dados) }),
  atualizarInquilino: (id: string, dados: AtualizacaoInquilinoInput) =>
    bffFetch<Inquilino>(`/api/inquilinos/${id}`, { method: "PUT", body: JSON.stringify(dados) }),
  removerInquilino: (id: string) =>
    bffFetch<void>(`/api/inquilinos/${id}`, { method: "DELETE" }),
  criarContrato: (dados: NovoContratoInput) =>
    bffFetch<Contrato>("/api/contratos", { method: "POST", body: JSON.stringify(dados) }),
  atualizarContrato: (id: string, dados: AtualizacaoContratoInput) =>
    bffFetch<Contrato>(`/api/contratos/${id}`, { method: "PUT", body: JSON.stringify(dados) }),
  anexarContrato: async (id: string, arquivo: File) => {
    const form = new FormData();
    form.append("arquivo", arquivo);
    const res = await fetch(`/api/contratos/${id}/anexo`, {
      method: "POST",
      body: form,
      cache: "no-store",
    });
    const texto = await res.text();
    const body = texto ? (JSON.parse(texto) as unknown) : null;
    if (!res.ok) {
      throw new BffError(res.status, mensagemApiErro(body));
    }
    return body as Contrato;
  },
  encerrarContrato: (id: string) =>
    bffFetch<Contrato>(`/api/contratos/${id}/encerrar`, { method: "POST" }),
  selecionarCliente: (clienteId: string) =>
    bffFetch<{ usuario: unknown }>("/api/auth/contexto", {
      method: "POST",
      body: JSON.stringify({ clienteId }),
    }),
  criarCliente: (dados: NovoClienteInput) =>
    bffFetch<Cliente>("/api/clientes", { method: "POST", body: JSON.stringify(dados) }),
  atualizarCliente: (id: string, dados: AtualizacaoClienteInput) =>
    bffFetch<Cliente>(`/api/clientes/${id}`, { method: "PUT", body: JSON.stringify(dados) }),
  obterParametrosCbsResidencial: () =>
    bffFetch<CbsResidencialParametros>("/api/cobrancas/parametros-cbs-residencial"),
  gerarCobrancasPendentes: () =>
    bffFetch<{ geradas: number; falhas: { imovelNome: string; inquilinoNome: string; competencia: string; motivo: string }[] }>(
      "/api/cobrancas/gerar-pendentes",
      { method: "POST" },
    ),
  gerarCobranca: (dados: {
    imovelId: string;
    competencia: string;
    valorAluguel: number;
    incluirCondominio: boolean;
    valorCondominio?: number | null;
    incluirIptu: boolean;
    valorIptu?: number | null;
    incluirTaxaAdministrativa?: boolean;
    valorTaxaAdministrativa?: number | null;
    diaVencimento: number;
    emitirNfse: boolean;
    opcaoTributariaCbs?: OpcaoTributariaCbs | null;
  }) => bffFetch<CobrancaDetalhe>("/api/cobrancas", { method: "POST", body: JSON.stringify(dados) }),
  registrarPagamentoCobranca: (
    id: string,
    dados?: { dataPagamento?: string | null; valorPago?: number | null },
  ) =>
    bffFetch<CobrancaDetalhe>(`/api/cobrancas/${id}/pagamento`, {
      method: "POST",
      body: JSON.stringify(dados ?? {}),
    }),
  removerCobranca: (id: string) =>
    bffFetch<RemoverCobrancaResultado>(`/api/cobrancas/${id}`, { method: "DELETE" }),
  enviarCertificado: async (clienteId: string, arquivo: File, senha: string) => {
    const form = new FormData();
    form.append("arquivo", arquivo);
    form.append("senha", senha);
    const res = await fetch(`/api/clientes/${clienteId}/certificado`, {
      method: "POST",
      body: form,
      cache: "no-store",
    });
    const texto = await res.text();
    const body = texto ? (JSON.parse(texto) as unknown) : null;
    if (!res.ok) {
      throw new BffError(res.status, mensagemApiErro(body));
    }
    return body as CertificadoDigital;
  },
  contratarPlano: (planoId: string) =>
    bffFetch<ContratarPlanoResultado>("/api/assinaturas/contratar", {
      method: "POST",
      body: JSON.stringify({ planoId }),
    }),
  assinaturaAtual: () => bffFetch<AssinaturaAtual>("/api/assinaturas/atual"),
  cancelarAssinatura: () =>
    bffFetch<CancelarAssinaturaResultado>("/api/assinaturas/cancelar", { method: "POST" }),
  revogarCancelamentoAssinatura: () =>
    bffFetch<AssinaturaAtual>("/api/assinaturas/revogar-cancelamento", { method: "POST" }),
  listarPagamentosAssinatura: () =>
    bffFetch<ListarPagamentosAssinaturaResultado>("/api/assinaturas/pagamentos"),
  gerarCobrancaProximoVencimento: () =>
    bffFetch<GerarCobrancaProximoVencimentoResultado>(
      "/api/assinaturas/pagamentos/proximo-vencimento",
      { method: "POST" },
    ),
  pagamentoPlano: (pagamentoId: string) =>
    bffFetch<PagamentoPlanoPix>(`/api/assinaturas/pagamentos/${pagamentoId}`),
  simularPagamentoPix: (pagamentoId: string) =>
    bffFetch<{ processados: number; ignorados: number; mensagens: string[] }>(
      `/api/assinaturas/pagamentos/${pagamentoId}/simular-pagamento`,
      { method: "POST" },
    ),
};

export type AtualizacaoClienteInput = {
  planoId?: string | null;
  planoMaxImoveis?: number | null;
  planoPermiteNfse?: boolean | null;
  status?: "Ativo" | "Inativo" | "Bloqueado" | null;
  nome?: string | null;
  dataNascimento?: string | null;
  razaoSocial?: string | null;
  nomeFantasia?: string | null;
  inscricaoMunicipal?: string | null;
  cnaePrincipal?: string | null;
  codigoServico?: string | null;
  codigoIndicadorOperacao?: string | null;
  classificacaoTributaria?: string | null;
  regimeTributario?: string | null;
  telefone?: string | null;
  email?: string | null;
  endereco?: {
    logradouro?: string | null;
    numero?: string | null;
    complemento?: string | null;
    bairro?: string | null;
    cidade?: string | null;
    uf?: string | null;
    cep?: string | null;
  } | null;
};

export type NovoClienteInput = {
  tipoPessoa: "PF" | "PJ";
  planoId?: string | null;
  planoMaxImoveis?: number | null;
  planoPermiteNfse?: boolean | null;
  nome?: string | null;
  cpf?: string | null;
  dataNascimento?: string | null;
  razaoSocial?: string | null;
  nomeFantasia?: string | null;
  cnpj?: string | null;
  inscricaoMunicipal?: string | null;
  cnaePrincipal?: string | null;
  codigoServico?: string | null;
  codigoIndicadorOperacao?: string | null;
  classificacaoTributaria?: string | null;
  regimeTributario?: string | null;
  telefone?: string | null;
  email?: string | null;
  endereco?: AtualizacaoClienteInput["endereco"];
};
