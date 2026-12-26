# 10 — Requisitos Funcionais e Telas

Detalha as telas e regras funcionais (§10–§14) e como mapeiam para endpoints/entidades.

## 1. Tela inicial — Home (§10)

**Filtros:** Competência (MM/AAAA), Imóvel, Locatário, NFS-e pendente, Pagamento pendente.

**Indicadores (cards + Recharts):** faturamento, inadimplência, quantidade de imóveis, quantidade de notas emitidas.

**Botão "Incluir imóvel"** — visível para Gestor conforme quantidade já cadastrada **e** plano contratado (`plano.max_imoveis`). Abre o formulário em `/imoveis/novo` com o **locador do contexto pré-selecionado** em um dropdown editável (é possível trocar para outro locador no qual o usuário seja Gestor) e os demais campos do cadastro (§7): nome, tipo, Nr. IPTU, Nr. Matrícula e endereço completo. Quando o tipo **não é residencial**, aparecem **Finalidade** e **Área (setor)**, ambos opcionais: lista com os tipos do locador — que começa com os valores iniciais (Finalidade: Loja, Galpão, Estoque, Loja + Estoque; Área: Térreo, Galeria, 1º andar), copiados para cada locador ao ser criado — e a opção **+ Cadastrar nova…**, que grava o novo tipo no catálogo do locador ao salvar o imóvel (`GET /api/imoveis/opcoes?clienteId=`; tabela `opcao_imovel`, único por locador/tipo/nome). Ao mudar o imóvel para residencial, os dois campos são limpos. **Gestão das listas** em `/imoveis/opcoes?clienteId=` (botão **Finalidades e áreas** na lista de imóveis e link no formulário; Administrador e Gestor do locador): todos os tipos do locador, inclusive os iniciais, com a quantidade de imóveis que os usam e as ações **Incluir**, **Editar** (renomeia e atualiza os imóveis que usavam o nome antigo) e **Remover** (sem validação de uso; o diálogo alerta que os imóveis com o valor ficarão com o campo em branco, e a remoção limpa o campo nesses imóveis na mesma transação). API: `GET /api/imoveis/opcoes/gestao`, `POST /api/imoveis/opcoes`, `PUT`/`DELETE /api/imoveis/opcoes/{id}`.

**CEP** — no formulário o campo vem **antes** do logradouro. Ao completar 8 dígitos, `GET /api/cep/{cep}` consulta a ViaCEP e preenche logradouro, bairro, cidade e UF (o usuário ainda pode editar).

**Lista e cadastro do imóvel** — cada linha (e o card na home) abre `/imoveis/{id}` com os dados do imóvel. Gestor e Administrador **editam** nome, tipo, IPTU, matrícula, status e endereço no próprio cadastro (`PUT /api/imoveis/{id}`); Analista só consulta. CEP, logradouro, número, bairro, cidade e UF são **obrigatórios** no incluir e no editar (complemento é opcional). **Locatário** e **Cobrança** (parâmetros do imóvel + contrato) ficam nesse cadastro, não na listagem nem no menu: um locatário e um contrato ativo por vez (CASO 3). Ao incluir o locatário na ficha do imóvel, o vínculo `imovelId` é gravado (`POST /api/inquilinos` com `imovelId`) e a ficha exibe o locatário mesmo antes do contrato. Ações no cadastro: incluir/editar/remover locatário; incluir/editar/renovar/encerrar contrato (renovar encerra o ativo e cria o novo). Na seção **Cobrança** (um único formulário/salvamento): bloco de **valores** (aluguel, condomínio, IPTU, taxa administrativa), **periodicidade** Mensal/Semanal (semanal com **semana útil** — vencimento sexta — ou **semana completa** — vencimento sábado; geração automática na segunda; sem campo dia de vencimento), **dia de vencimento** só no mensal, competência/propósito, **cobrança automática** e flag **emite NFS-e**. Ao marcar pagamento, gera recibo PDF; se houver NFS-e emitida, os dois PDFs ficam disponíveis para download. Incluir/renovar contrato só pede identificação (locatário, número, início); os valores vêm do formulário.

**Home de Gestor/Analista com mais de um locador:** os cards (imóveis, contratos ativos, cobranças) e a lista de imóveis somam **todos os locadores com vínculo ativo**, não só o locador da sessão; cada imóvel da lista mostra o nome do locador.

**Filtro de status (home, listagem de imóveis e de usuários):** por padrão só aparecem locadores e imóveis **ativos**; um seletor **Status** (`?status=`) permite consultar Inativos, Bloqueados (só locadores) ou Todos. Na home do Administrador o filtro vale para a lista e o contador de locadores (o card de imóveis mostra os ativos); para Gestor/Analista vale para a lista e o contador de imóveis. Nas telas de Imóveis e de Usuários, o filtro atua na escolha do locador (Administrador) e na lista do locador escolhido — em Usuários, pelo status do vínculo do usuário com o locador (Ativo, Inativo, Bloqueado).

**Administrador:** a lista da home é de **locadores** (nome/razão social, CPF ou CNPJ, plano, status), não de imóveis. Os cards de indicadores exibem quantidade de **locadores** e imóveis (sem card de planos). **Gestor e Analista** compartilham a mesma visão da home: lista de imóveis e cards de **imóveis** e **contratos ativos** (sem cards de locatários nem planos). Na ficha do imóvel, o Analista **consulta** locatário, contrato e históricos (incluindo download de anexo); não edita nem remove.

**Lista de imóveis** (Gestor/Analista), por linha:
- Situação de NFS-e e pagamento: `Dentro do prazo` · `NFS-e pendente` · `Inadimplente`;
- Próxima data de vencimento do aluguel **ou** última data de vencimento sem emissão de NFS-e;
- Nome do locatário;
- Botão **Emitir NFS-e** (só se plano permite e assinatura ativa);
- Botão **Registrar pagamento**;
- Botão **"..."** (menu por perfil): editar imóvel, editar locatário, consultar histórico, registrar pagamento IPTU, registrar outras despesas.

**Endpoint:** `GET /home?competencia=&imovelId=&inquilinoId=&nfsePendente=&pagamentoPendente=` → indicadores + lista paginada.

### Regra de situação (derivação)

```text
se existe NFS-e (status Emitida) na competência e pagamento registrado  -> Dentro do prazo
se não existe NFS-e na competência (e há aluguel devido)                -> NFS-e pendente
se vencimento passou sem pagamento                                      -> Inadimplente
```

## 2. Emitir NFS-e (§11)

Tela de emissão permite: **valor de descontos**, edição de **multas** e **juros**. Ao **Emitir**, integra a **API Nacional da NFS-e**.

**Pré-condições:** plano permite NFS-e (**CASO 4**); assinatura `Ativa` (**CASO 5**); não há faturamento na competência com status ≠ `Cancelada` (**CASO 8**); certificado A1 válido.

**Fluxo (§11):** solicita → valida competência → gera faturamento → integra API Nacional → recebe retorno → armazena XML → armazena PDF → registra chave → registra número → atualiza histórico (usuário emissor + data/hora).

**Endpoint:** `POST /nfse` `{ imovelId, competencia, desconto, multa, juros }` → cria faturamento e enfileira emissão.

**Persistência:** `nota_fiscal_servico` + `documento_fiscal` (XML/PDF) — doc 03.

## 3. Registrar pagamento / IPTU / despesas (§12)

Pop-up simples: **competência** e **data de pagamento** (aluguel). IPTU e "outras despesas" seguem o mesmo modelo + **descrição**.

**Regra:** um pagamento já feito **não** pode ser repetido para a mesma competência (**CASO 6**).

**Endpoints:**
- `POST /pagamentos` `{ imovelId, competencia, dataPagamento, valorPago, nfseId? }`
- `POST /despesas` `{ imovelId, tipo: IPTU|Outra, descricao?, competencia, valor, fornecedor?, categoria? }`

## 4. Histórico e cancelamento de NFS-e (§12)

Tela mostra, **mês a mês**, o histórico de faturamento (XML e PDF para baixar) com histórico de pagamento. Ao selecionar um faturamento: **cancelar NFS-e** e **editar pagamento**.

**Fluxo de cancelamento:** solicitar → evento à API da NFS-e → registrar protocolo → registrar XML do evento → atualizar status. Armazena: motivo, protocolo, XML do evento. Todas as modificações ficam em **log do próprio registro**.

**Endpoints:**
- `GET /imoveis/{id}/historico?competencia=`
- `POST /nfse/{id}/cancelamento` `{ motivo }`
- `GET /nfse/{id}/xml` · `GET /nfse/{id}/pdf` (signed URL)

## 5. Menu (§13)

| Item | Visibilidade | Função |
|---|---|---|
| **Usuários** | Administrador e Gestor (escolhem o locador) | Abre a lista dos locadores aos quais o usuário tem acesso (Gestor: vinculações com perfil Gestor). Ao selecionar um locador, lista e gerencia os usuários daquele cadastro. Em **Incluir usuário**, as abas **Novo usuário** e **Já cadastrado** permitem criar identidade ou vincular por CPF alguém que já existe em outro locador (perfil próprio por vínculo; sem nova senha). Não pode repetir o CPF no mesmo locador. O **Administrador** pode **redefinir a senha** de um usuário (`POST /api/usuarios/{id}/senha`); a senha é da identidade e vale para todos os locadores vinculados. |
| **Imóveis** | Todos | Se o usuário tem **mais de um** locador, abre a lista para selecionar; com **um** locador, vai direto à lista de imóveis. Clique no imóvel abre o cadastro (`/imoveis/{id}`) com locatário e contrato. Locatários e contratos não aparecem na listagem nem no menu. |
| **Minha Conta** | Gestor | Editar dados cadastrais do locador (endereço/contato); visualizar plano vigente; ao clicar em outro plano, modal com serviços + **Pagar com PIX** (Banco Inter → QR dinâmico); se o plano vigente permite NFS-e, informar **CNAE**, **código de serviço**, **regime tributário** e **upload do certificado A1** (PFX/P12 + senha, senha só no backend). |
| **Cobrança** | Administrador; Gestor/Analista (somente se o plano permitir NFS-e) | Histórico de cobranças por competência mensal (`MM/AAAA`) ou semanal (`Sww/AAAA`); filtros por locador (quando o usuário tem mais de um), situação de pagamento, imóvel com digitação e período de cobrança em um único campo de/até. O botão **Extrair listagem** gera um PDF com as cobranças da tela, respeitando os filtros aplicados. O botão **Gerar todas cobranças pendentes** gera somente a competência da data corrente: o mês atual na cobrança mensal e a semana ISO atual na semanal, para os imóveis dos locadores acessíveis, com os valores cadastrados e a NFS-e prevista no contrato. A lista destaca imóvel e locatário e oferece **Recebimento** nas cobranças pendentes. Detalhe com download de NFS-e (XML/PDF) e do recibo quando o pagamento foi registrado. Gestor e Analista (e Admin) podem **gerar** cobrança, **marcar pagamento** e **remover** cobrança ainda não paga. Cobrança removida **sai da tela de Cobrança, do detalhe, da listagem em PDF, dos indicadores do início e dos relatórios** e não aceita recebimento; quando já tinha NFS-e emitida, o registro é mantido como **Cancelado** só para fins fiscais (contado apenas em "NFS-e canceladas" na aba Fiscal) e a mesma competência pode ser gerada de novo. Ao registrar o pagamento, o sistema gera o recibo e disponibiliza os PDFs do recibo e da NFS-e (se emitida). O job diário gera cobranças automáticas conforme a periodicidade do contrato; a locação residencial usa regra única de IBS/CBS (desconto de R$ 651 na base e redução de 70% (contrato ≥ 90 dias) ou 40% (contrato com menos de 90 dias) sobre CBS 10,4% e IBS 0,1%, discriminadas no XML/PDF); IBS e CBS são informados na NFS-e, mas só compõem o total cobrado a partir da competência 03/2027 (até 02/2027 o total é o líquido; `vTotOper` permanece igual a `vServ` por exigência da SEFIN E0433). A taxa administrativa integra o valor do serviço. O valor faturado é o total da NFS-e conforme essa regra. Os tributos residenciais incidem apenas sobre o aluguel. |
| **Relatório** | Administrador/Gestor/Analista | Extrair histórico de faturamentos, pagamentos, IPTU e demais despesas. Abas Financeiro e Fiscal mostram IBS/CBS gerados (destacados nas NFS-e emitidas) e recebidos (proporcionais ao valor pago), na DRE e na segregação fiscal por competência. Aba **Cobranças**: lista filtrável por período (início da competência), locador (Administrador), tipo do imóvel, finalidade, área (setor) e status (pago, pendente, atrasado), com totais e exportação **XLSX** com a linha de soma ao final. |
| **Dados para Contabilidade** | Gestor | Exportar Contas a Receber e Contas a Pagar em XLSX/CSV. |
| **Auditoria** | Todos (Administrador, Gestor, Analista) | Consultar logs de cadastro/alteração (imóvel, locatário, contrato, cobrança, pagamento, usuário, locador). Admin pode filtrar por locador; demais perfis veem o locador do contexto. |
| **Tema** | Todos | Claro/escuro. |
| **Sair** | Todos | Logout (revoga refresh token). |

Quem tiver vinculação em mais de um locador escolhe o locador nas telas de **Imóveis** e **Usuários** (lista para selecionar). O menu do usuário mostra identidade e **Sair**, sem troca de contexto — isso evitava conflito com o seletor da tela. O JWT da sessão permanece o da vinculação do login (`POST /api/auth/contexto` segue na API). Por isso, abrir, alterar ou remover um registro (imóvel, locatário, contrato, cobrança) de **outro locador vinculado** é validado pelo vínculo ativo do usuário com esse locador (`EscopoVinculo.PodeAcessarAsync`), e não só pelo locador do JWT; as alterações de cadastro exigem perfil **Gestor** nesse vínculo, e as operações de cobrança aceitam Gestor ou Analista. Em **Relatórios** (painel e aba Cobranças) e **Auditoria**, quem tem mais de um locador escolhe um deles num seletor (sem a opção "Todos", exclusiva do Administrador); a API aceita qualquer locador com vínculo ativo e recusa os demais.

### Dados para Contabilidade (§13)

| Exportação | Base | Campos | Formatos |
|---|---|---|---|
| **Contas a Receber** | NFS-e emitidas | competência, valor, locador, número NFS-e | XLSX, CSV |
| **Contas a Pagar** | IPTU e despesas | competência, fornecedor, valor, categoria | XLSX, CSV |

Geração via **ClosedXML** (XLSX/CSV) e **QuestPDF** (PDF); arquivos no bucket `reports`.

## 6. Auditoria (§13)

Toda alteração gera log (`audit_log`): usuário, data, hora, ação, IP, valores antes, valores depois, resumo e locador. Eventos consultáveis na UI: **cadastro/alteração** de imóvel, locatário, contrato, dados de cobrança, pagamento da cobrança, usuário e locador; também **remoção** de cobrança. Outros eventos previstos (login, emissão, cancelamento, despesas) usam as mesmas ações/tabelas quando instrumentados.

## 7. Requisitos não funcionais (§14)

| Categoria | Requisito | Como atendido |
|---|---|---|
| Segurança | HTTPS obrigatório | TLS em todos os ambientes |
| Segurança | Criptografia de senhas | ASP.NET Identity (PBKDF2) |
| Segurança | MFA opcional | TOTP (Identity) |
| Segurança | Segregação total entre tenants | `tenant_id` + RLS (doc 06) |
| Segurança | LGPD | soft delete, auditoria, mínimo de dados |
| Performance | Tela < 2s | índices, cache Redis, projeções |
| Performance | Paginação em listas | *cursor/offset* + limites |
| Backup | Diário, retenção ≥ 90 dias | PITR Supabase + export fiscal |

## 8. Regras de negócio consolidadas

- Remoção de cadastro só se **não houver dependentes** (§4).
- Locador PF: primeiro usuário = locador, perfil **Gestor** (§6).
- CPF do usuário é a chave da pessoa: único no tenant; único por locador na vinculação (CASO 1); o mesmo CPF pode atuar em vários locadores com perfil por vinculação (CASO 1b).
- Imóvel tem **1 locatário por vez** (1 contrato ativo) — §8/§9, CASO 3.
- Emissão de NFS-e só com plano compatível e assinatura ativa — CASO 4/5.
- 1 faturamento não-cancelado por competência — CASO 6/7/8.

Próximo: [11 — Casos de Uso e Critérios de Aceite](11-Casos-de-Uso-e-Criterios-de-Aceite.md).
