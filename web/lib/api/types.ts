export type PerfilUsuario = "Administrador" | "Gestor" | "Analista";

export type VinculoCliente = {
  clienteId: string;
  nome: string;
  perfil: string;
  status: string;
  /** Plano permite NFS-e e boletos (módulo Cobrança). */
  permiteCobranca?: boolean;
  /** True quando só Minha Conta / pagamento estão liberados (trial expirado / inadimplência). */
  acessoRestrito?: boolean;
  motivoRestricao?: string | null;
};

export type CobrancaListItem = {
  id: string;
  clienteId: string;
  clienteNome: string;
  imovelId: string;
  imovelNome: string;
  inquilinoNome: string | null;
  competencia: string;
  valorFaturado: number;
  statusNfse: string;
  temPagamento: boolean;
  dataPagamento: string | null;
  temXml: boolean;
  temPdfNfse: boolean;
  temBoletoPdf: boolean;
  temRecibo: boolean;
};

export type CobrancaResumo = {
  emAberto: number;
  atrasadas: number;
};

export type CobrancaDetalhe = {
  id: string;
  clienteId: string;
  clienteNome: string;
  imovelId: string;
  imovelNome: string;
  inquilinoId: string | null;
  inquilinoNome: string | null;
  competencia: string;
  numeroNfse: number | null;
  serie: string | null;
  chaveAcesso: string | null;
  statusNfse: string;
  valorServico: number;
  desconto: number;
  multa: number;
  juros: number;
  valorFaturado: number;
  dataEmissao: string | null;
  temPagamento: boolean;
  dataPagamento: string | null;
  valorPago: number | null;
  temXml: boolean;
  temPdfNfse: boolean;
  temBoletoPdf: boolean;
  temRecibo: boolean;
  boletoId: string | null;
  nossoNumero: string | null;
  linhaDigitavel: string | null;
  dataVencimentoBoleto: string | null;
  valorBoleto: number | null;
  statusBoleto: string | null;
};

/** Resultado de DELETE /api/cobrancas/{id} — inclui orientação sobre cancelamento da NFS-e. */
export type RemoverCobrancaResultado = {
  removida: boolean;
  cancelamentoNfse: "SemNfseEmitida" | "CanceladaAutomaticamente" | "RequerCancelamentoManual";
  mensagem: string;
};

export type UsuarioAutenticado = {
  id: string;
  email: string;
  nome: string;
  tenantId: string;
  clienteId: string | null;
  roles: string[];
  clientes?: VinculoCliente[];
};

export type TokensAutenticacao = {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
  refreshTokenExpiresAtUtc: string;
  usuario: UsuarioAutenticado;
};

export type Pagina<T> = {
  itens: T[];
  total: number;
  skip: number;
  take: number;
};

export type Endereco = {
  logradouro: string | null;
  numero: string | null;
  complemento: string | null;
  bairro: string | null;
  cidade: string | null;
  uf: string | null;
  cep: string | null;
};

export type Plano = {
  id: string;
  codigo: string;
  nome: string;
  maxImoveis: number | null;
  maxUsuarios: number | null;
  permiteNfse: boolean;
  /** Geração de boleto bancário (Avançado/Pro). */
  permiteBoleto: boolean;
  trialDias: number;
  valorMensal: number | null;
  /** Reservado (compat). Plano Pro usa overrides no cliente. */
  somenteAdministrador?: boolean;
};

export type BeneficiarioPix = {
  nome: string;
  cnpj: string;
  banco: string;
  contaCorrente: string;
};

export type PagamentoPlanoPix = {
  id: string;
  assinaturaId: string;
  clienteId: string;
  planoDestinoId: string;
  planoNome: string;
  valor: number;
  status: string;
  metodoPagamento: string | null;
  dataVencimento: string;
  dataPagamento: string | null;
  pixTxId: string | null;
  pixCopiaCola: string | null;
  pixQrCodeBase64: string | null;
  beneficiario: BeneficiarioPix;
};

export type ContratarPlanoResultado = {
  assinaturaId: string;
  pagamentoId: string | null;
  statusAssinatura: string;
  operacao: "Contratacao" | "Upgrade" | "DowngradeAgendado" | string;
  mensagem: string;
  pagamento: PagamentoPlanoPix | null;
  proximaCobranca: string | null;
  fimCicloPago: string | null;
  planoAgendadoId: string | null;
  planoAgendadoNome: string | null;
};

export type AssinaturaAtual = {
  id: string;
  clienteId: string;
  planoId: string;
  planoNome: string;
  planoCodigo: string;
  status: string;
  valorMensal: number;
  proximaCobranca: string | null;
  fimCicloPago: string | null;
  planoAgendadoId: string | null;
  planoAgendadoNome: string | null;
  cancelamentoSolicitadoEm: string | null;
  cancelamentoPendente: boolean;
  downgradeAgendado: boolean;
};

export type CancelarAssinaturaResultado = {
  assinaturaId: string;
  statusAssinatura: string;
  fimCicloPago: string | null;
  cancelamentoSolicitadoEm: string;
  mensagem: string;
};

export type ListarPagamentosAssinaturaResultado = {
  assinatura: AssinaturaAtual;
  pagamentos: PagamentoPlanoPix[];
};

export type GerarCobrancaProximoVencimentoResultado = {
  assinaturaId: string;
  pagamentoId: string;
  statusAssinatura: string;
  mensagem: string;
  pagamento: PagamentoPlanoPix;
  proximaCobranca: string | null;
  fimCicloPago: string | null;
};

export type CertificadoDigital = {
  id: string;
  clienteId: string;
  thumbprint: string;
  validade: string;
  ativo: boolean;
  vencido: boolean;
  createdAt: string;
};

export type CampoProvedorBoleto = {
  chave: string;
  rotulo: string;
  tipo: "Texto" | "Segredo" | "Numero" | string;
  obrigatorio: boolean;
  placeholder: string | null;
  ajuda: string | null;
};

export type ProvedorBoleto = {
  codigo: string;
  nome: string;
  codigoBanco: string;
  campos: CampoProvedorBoleto[];
};

export type IntegracaoBoletoCliente = {
  id: string;
  clienteId: string;
  provedorCodigo: string;
  provedorNome: string;
  ativo: boolean;
  camposPublicos: Record<string, string>;
  camposSegredoPreenchidos: string[];
  updatedAt: string;
};

export type RegimeTributario =
  | "SimplesNacional"
  | "LucroPresumido"
  | "LucroReal"
  | "Mei";

export type Cliente = {
  id: string;
  tipoPessoa: string;
  tenantId: string;
  planoId: string | null;
  /** Override do plano Pro. */
  planoMaxImoveis?: number | null;
  /** Override do plano Pro. */
  planoPermiteNfse?: boolean | null;
  status: string;
  nomeExibicao: string;
  nome: string | null;
  cpf: string | null;
  dataNascimento: string | null;
  razaoSocial: string | null;
  nomeFantasia: string | null;
  cnpj: string | null;
  inscricaoMunicipal: string | null;
  cnaePrincipal: string | null;
  /** cTribNac — 6 dígitos (padrão recomendado: 990301) */
  codigoServico: string | null;
  /** cIndOp — 6 dígitos (padrão recomendado: 020101) */
  codigoIndicadorOperacao: string | null;
  /** cClassTrib — 6 dígitos (padrão recomendado: 200027) */
  classificacaoTributaria: string | null;
  regimeTributario: RegimeTributario | string | null;
  telefone: string | null;
  email: string | null;
  endereco: Endereco;
};

export type PropositoLocacao =
  | "Comercial"
  | "Residencial"
  | "AdministracaoDeImoveis"
  | "IntermediacaoImobiliaria";

/** Legado: a regra vigente é única e não exige escolha. */
export type OpcaoTributariaCbs = "TarifaSocial" | "SemTarifaSocial";

export type CbsResidencialParametros = {
  descontoTarifaSocial: number;
  aliquotaCbsOriginalPercentual: number;
  aliquotaIbsOriginalPercentual: number;
  percentualReducaoAliquota: number;
  percentualReducaoAliquotaCurtoPrazo: number;
  diasLimiteCurtoPrazo: number;
  aliquotaCbsEfetivaPercentual: number;
  aliquotaIbsEfetivaPercentual: number;
  aliquotaCbsEfetivaCurtoPrazoPercentual: number;
  aliquotaIbsEfetivaCurtoPrazoPercentual: number;
};

export type Imovel = {
  id: string;
  tenantId: string;
  clienteId: string;
  nome: string;
  tipo: string;
  numeroIptu: string | null;
  numeroMatricula: string | null;
  status: string;
  finalidade: string | null;
  areaSetor: string | null;
  competenciaInicial: string | null;
  propositoLocacao: PropositoLocacao | string | null;
  diaVencimentoCobranca: number | null;
  despesasCondominiais: number | null;
  valorIptu: number | null;
  opcaoTributariaCbs: OpcaoTributariaCbs | string | null;
  contratoIdOpcaoTributariaCbs: string | null;
  endereco: Endereco;
  createdAt?: string;
  updatedAt?: string;
};

/** Valores de Finalidade e Área (setor) do imóvel comercial: padrão + cadastrados pelo locador. */
export type OpcoesImovel = {
  finalidades: string[];
  areasSetor: string[];
};

export type TipoOpcaoImovel = "Finalidade" | "AreaSetor";

/** Item da gestão: padrão (fixo, `id` nulo) ou cadastrado pelo locador. */
export type OpcaoImovelItem = {
  id: string | null;
  tipo: TipoOpcaoImovel;
  nome: string;
  padrao: boolean;
  quantidadeImoveis: number;
};

export type OpcoesImovelGestao = {
  finalidades: OpcaoImovelItem[];
  areasSetor: OpcaoImovelItem[];
};

export type Inquilino = {
  id: string;
  tenantId: string;
  clienteId: string;
  imovelId: string | null;
  tipoPessoa: string;
  nome: string;
  documento: string;
  telefone: string | null;
  email: string | null;
  inscricaoMunicipal: string | null;
  status: string;
  endereco: Endereco;
};

export type PeriodicidadeCobranca = "Mensal" | "Semanal";
export type TipoSemanaCobranca = "SemanaUtil" | "SemanaCompleta";

export type Contrato = {
  id: string;
  tenantId: string;
  clienteId: string;
  imovelId: string;
  inquilinoId: string;
  numeroContrato: string;
  status: string;
  dataInicio: string;
  dataFimPrevista: string | null;
  diaVencimento: number;
  valorAluguel: number;
  jurosAtrasoPct: number | null;
  multaAtrasoPct: number | null;
  anexoPath: string | null;
  periodicidadeCobranca: PeriodicidadeCobranca | string;
  tipoSemanaCobranca: TipoSemanaCobranca | string | null;
  cobrancaAutomatica: boolean;
  taxaAdministrativa: number | null;
  emiteNfse: boolean;
};

export type Usuario = {
  id: string;
  tenantId: string;
  clienteId: string | null;
  nome: string;
  email: string;
  cpf: string | null;
  telefone: string | null;
  perfil: string;
  status: string;
  ultimoLogin: string | null;
};

export type AuthMe = {
  id: string | null;
  email: string | null;
  nome: string | null;
  tenantId: string | null;
  clienteId: string | null;
  roles: string[];
  clientes?: VinculoCliente[];
};

export type AuditoriaLog = {
  id: number;
  clienteId: string | null;
  usuarioId: string | null;
  usuarioNome: string | null;
  acao: string;
  tabela: string | null;
  registroId: string | null;
  resumo: string | null;
  valoresAntes: string | null;
  valoresDepois: string | null;
  dataHora: string;
  ip: string | null;
};
