# 14 — Relatórios (painel da carteira)

Página `/relatorios` (UC008) com dashboard e relatórios operacionais/financeiros/fiscais.

## Acesso

- Perfis: Administrador, Gestor, Analista.
- Escopo: Gestor/Analista restritos ao cliente do contexto; Admin pode filtrar por proprietário (cliente).

## API

`GET /api/relatorios/painel` — query params: `ano`, `mes`, `dataInicio`, `dataFim`, `clienteId`, `imovelId`, `diasAtrasoMinimos`.

Retorna um `RelatorioPainelDto` com seções: dashboard, rendimento, cobranças geradas×recebidas, inadimplentes, ranking de atrasos, fluxo de caixa previsto, rentabilidade por imóvel, vacância, contratos vencendo, fiscal NFS-e, proprietários, DRE, scores de inquilino e `tributos` (IBS/CBS).

`GET /api/relatorios/cobrancas` — query params: `dataInicio`, `dataFim` (início da competência), `clienteId` (só Administrador; demais perfis usam o locador da sessão), `tipo` (`Residencial`, `Comercial`, `Galpao`, `Sala`, `Outro`), `finalidade`, `areaSetor`, `status` (`Pago`, `Pendente`, `Atrasado`). Retorna as linhas, os totais e as finalidades/áreas existentes nos imóveis do escopo (para os filtros).

`GET /api/relatorios/cobrancas.xlsx` — mesmos filtros; planilha (ClosedXML) com a aba **Cobranças** (uma linha por cobrança e a linha **Total** ao final, com a soma de valor faturado, CBS, IBS e valor pago) e a aba **Filtros** (filtros aplicados e data de geração).

## Abas da UI

| Aba | Conteúdo |
|-----|----------|
| Dashboard | Cards-resumo, evolução mensal empilhada, aging, concentração top-5 |
| Financeiro | Rendimento, geradas×recebidas, fluxo previsto, DRE (com IBS/CBS gerados, recebidos e a receber), IBS/CBS gerados × recebidos, ranking proprietários |
| Imóveis | Inadimplentes, ranking atrasos, rentabilidade, vacância |
| Contratos | Vencimentos 30/60/90, score de risco do inquilino |
| Fiscal | Segregação fiscal IBS/CBS (base de cálculo, gerado e recebido por competência), NFS-e emitidas/canceladas, divergências, tabela por competência |
| Cobranças | Lista de cobranças com filtros (período, locador, tipo, finalidade, área/setor, status), linha de totais e exportação XLSX |

## IBS/CBS nos relatórios

- **Gerado**: CBS e IBS destacados nas NFS-e **emitidas** (não canceladas) cuja competência está no período.
- **Recebido**: parte do tributo de cada cobrança paga, **proporcional** ao valor pago sobre o valor faturado (pagamento integral = 100%).
- **A receber**: gerado − recebido.
- Base de cálculo: soma de `ValorBaseCbs` (aluguel após o desconto residencial).

## Status na aba Cobranças

- **Pago**: existe pagamento registrado.
- **Atrasado**: sem pagamento e vencimento anterior a hoje.
- **Pendente**: sem pagamento e vencimento hoje ou futuro.

O vencimento segue a mesma regra do painel: boleto (histórico), senão o dia de vencimento do imóvel/contrato na competência (sexta ou sábado na cobrança semanal).

## Parcelas na NFS-e

A partir desta fatia, `NotaFiscalServico` persiste `ValorAluguel`, `ValorIptu` e `ValorCondominio` (preenchidos em `GerarCobranca`) para o DRE e gráficos de sazonalidade. Registros legados sem parcelas usam aluguel = valor do serviço.

## Premium (incluído)

- Aging de recebíveis (0–30 / 31–60 / 61–90 / +90)
- Concentração dos 5 maiores contratos (% receita)
- Score de risco do inquilino (Baixo / Médio / Alto pela média de dias em atraso)

Rentabilidade % sobre valor venal fica para quando o cadastro do imóvel expuser esse campo.
