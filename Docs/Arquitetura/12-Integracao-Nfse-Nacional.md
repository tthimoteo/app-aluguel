# Integração NFS-e — API Nacional (Produção Restrita / Sandbox)

Rastreabilidade: especificação §11 (faturamento / NFS-e); sprints em `09-Plano-de-Implementacao-Sprints.md` (adapter `INfseNacionalProvider`).

## Ambientes oficiais

| Papel | Produção restrita (sandbox) | Produção |
|---|---|---|
| **SEFIN Nacional** — recepção de DPS e geração síncrona da NFS-e | https://sefin.producaorestrita.nfse.gov.br/API/SefinNacional/docs/index | Ambiente 2 (layout 1.02): https://sefin.nfse.gov.br/v2/docs/index |
| **ADN Contribuintes** — consulta/distribuição de DF-e e eventos | https://adn.producaorestrita.nfse.gov.br/contribuintes/docs/index.html | https://adn.nfse.gov.br/contribuintes/docs/index.html |
| Índice geral de APIs | https://www.gov.br/nfse/pt-br/biblioteca/documentacao-tecnica/apis-prod-restrita-e-producao | idem |

> A emissão (POST DPS → NFS-e) é feita na **SEFIN Nacional**, com certificado A1 do contribuinte (mTLS).  
> O link ADN `/contribuintes` serve para **consulta** (NSU, eventos), não para gerar a nota.

## Fluxo de emissão (implementado)

1. Prestador (cliente PJ/PF com plano NFS-e) tem certificado A1, IM, código de serviço e endereço.
2. Em `GerarCobranca` com `EmitirNfse=true`, o app carrega o PFX (`certificates` + `ISecretProtector`), monta a **DPS** (layout v1.02, Anexo I de 10/12/2026), assina com XMLDSig (RSA-SHA256), compacta (GZIP) e envia Base64 via `POST /nfse` na SEFIN (`dpsXmlGZipB64`).
3. SEFIN valida e devolve `chaveAcesso` + `nfseXmlGZipB64` (ou lista `erros`).
4. App persiste `NotaFiscalServico` (Emitida) e `DocumentoFiscal` (XML autorizado + **DANFSe PDF** via QuestPDF).

### DANFSe (PDF) — NT 008/2026

A API ADN de geração de DANFSe foi **desativada em 03/08/2026**. O app renderiza o PDF **localmente** a partir do **XML autorizado** da NFS-e (`INfsePdfGenerator` / `NfseDanfsePdfGenerator`), seguindo a **NT 008 v1.03** (02/12/2026):

- Somente dados presentes no XML (sem inventar campos)
- Locação e demais fatos sem ISSQN (`cTribNac` `99.xx.xx` ou `tribISSQN=4`): **DANFSe Especial v1.0**, cabeçalho **“Operação Não Sujeita ao ISSQN”**, blocos **FORNECEDOR** e **ADQUIRENTE**, sem inscrição municipal e sem bloco de ISSQN; o imóvel vai em bloco próprio
- Demais serviços: cabeçalho **DANFSe v2.1** + logomarca NFS-e + QR Code da consulta pública
- Em produção restrita (`tpAmb=2`): faixa **“NFS-e SEM VALIDADE JURÍDICA”**
- A chave de acesso tem 50 posições e pode conter letras (NT 009 §2.17); o parser, o cancelamento e a consulta pública preservam esses caracteres
- Supressões permitidas: destinatário = tomador/adquirente; intermediário ausente

Adapter: `INfseNacionalProvider` → `SefinNfseNacionalProvider` (ou `MockNfseNacionalProvider` quando `Nfse:Ambiente=Mock`).

## Cancelamento na remoção de cobrança (§12 / UC006)

Ao **remover uma cobrança** pendente (`DELETE /api/cobrancas/{id}`):

1. Se não houver NFS-e emitida (sem chave): exclui a cobrança e os documentos. Se houver boleto histórico vinculado, ele também é apagado.
2. Se a NFS-e foi **emitida há menos de 24h**: envia evento **e101101** à SEFIN (`POST /nfse/{chave}/eventos`, XML `pedRegEvento` assinado + GZIP/Base64), persiste XML do evento (`XMLCancelamento`) e marca `Status=Cancelada` (motivo + protocolo).
3. Se a emissão tem **24h ou mais**: cancela a cobrança **só no sistema** (`Status=Cancelada`) e devolve mensagem pedindo cancelamento **manual no portal nacional da NFS-e**. A cobrança não é apagada do histórico fiscal.

Resposta JSON: `{ removida, cancelamentoNfse, mensagem }` onde `cancelamentoNfse` ∈ `SemNfseEmitida` | `CanceladaAutomaticamente` | `RequerCancelamentoManual`.

### Configuração (`Nfse`)

| Chave | Descrição |
|---|---|
| `Ambiente` | `Mock` \| `ProducaoRestrita` \| `Producao` |
| `VerAplic` | Identificador no XML (máx. 20) |
| `SeriePadrao` | Série da DPS |
| `CodigoMunicipioIbgePadrao` | IBGE fallback (São Paulo = `3550308`) |
| `CodigoTributacaoNacionalPadrao` | `cTribNac` Lucrare = **`990301`** |
| `CodigoIndicadorOperacaoIbsCbs` | `cIndOp` Lucrare = **`020101`** (operação com bem imóvel; Anexo VII v1.03 e Anexo VIII v1.02). Cadastro antigo com `020201` é emitido como `020101` quando `cTribNac` é `99.03` |
| `ClassificacaoTributariaIbsCbs` | `cClassTrib` Lucrare = **`200027`** |
| `CstIbsCbs` | CST IBS/CBS = **`200`** (3 primeiros dígitos de `cClassTrib`) |
| `PercentualTotTribSn` | `pTotTribSN` para optantes do Simples |
| `FinNfse` | Finalidade (`0` = regular); obrigatório em `infDPS` (NT 009) |
| `IncluirIbsCbs` | `true` (grupo `IBSCBS` com cIndOp/cClassTrib) |
| `EnviarImPrestador` | Envia `prest/IM` (E0120 se CNC municipal incompleto) |
| `CodigoNbsPadrao` | cNBS Lucrare residencial = **`110021000`** (comercial = `110022000` via tipo do imóvel) |
| `CbsResidencial:DescontoTarifaSocial` | Desconto na base (R$) — padrão **651** |
| `CbsResidencial:AliquotaTarifaSocialPercentual` | Alíquota CBS original (%) — padrão **10,4** |
| `CbsResidencial:AliquotaIbsTarifaSocialPercentual` | Alíquota IBS original (%) — padrão **0,1** |
| `CbsResidencial:PercentualReducaoAliquota` | Redução (%) sobre CBS e IBS quando o contrato tem **≥ 90 dias** — padrão **70** |
| `CbsResidencial:PercentualReducaoAliquotaCurtoPrazo` | Redução (%) quando o período do contrato (fim − início) é **&lt; 90 dias** — padrão **40** |
| `CbsResidencial:DiasLimiteCurtoPrazo` | Limite em dias para a redução de curto prazo — padrão **90** |

### CBS residencial (regra única)

Para locação residencial, a NFS-e aplica **uma única regra**, sem escolha do operador:

1. Desconto de **R$ 651** na base de cálculo (aluguel).
2. Alíquotas originais **CBS 10,4%** e **IBS 0,1%**, com redução conforme o **período do contrato** (`DataFimPrevista − DataInicio`):
   - **≥ 90 dias** (ou sem data fim): redução de **70%** (efetivas **3,12%** e **0,03%**).
   - **&lt; 90 dias**: redução de **40%** (efetivas **6,24%** e **0,06%**).
3. No XML e no DANFSe constam a alíquota original, a redução e a alíquota efetiva de CBS e de IBS.
4. **Composição do total** (referência: início da competência, `dCompet`):
   - **Competência até 02/2027** (antes de 01/03/2027): IBS e CBS são **apenas informados** (destacados no XML e no DANFSe) e **não compõem** o valor total da NFS-e nem o valor faturado da cobrança. O DANFSe exibe **Valor Total da NFS-e** = valor líquido, com a nota "IBS/CBS apenas informativos".
   - **Competência a partir de 03/2027**: o total volta a ser **valor líquido + IBS + CBS** (DANFSe **Valor Líquido + IBS/CBS**).
   - Regra única em `ComposicaoTotalIbsCbs` (domínio), usada no valor faturado, na sincronização com o XML autorizado, no DANFSe, no Mock e na simulação da tela de cobrança.
5. O campo `vTotOper` de `gLocacao` permanece igual a `vServ` quando a copropriedade é 100% — a SEFIN rejeita com **E0433** se forem diferentes.

Os percentuais ficam em `Nfse:CbsResidencial` para manutenção quando a legislação mudar. Endpoint de leitura: `GET /api/cobrancas/parametros-cbs-residencial`.

O **valor faturado da cobrança** é o total da NFS-e: valor líquido, menos desconto, mais multa e juros — somando CBS e IBS **somente a partir da competência 03/2027**. Na inicialização da API, a sincronização com os XMLs autorizados reaplica essa regra às cobranças já emitidas. CBS e IBS incidem **somente sobre o aluguel** (após o desconto de R$ 651). Depois da emissão, a cobrança usa os valores de CBS e IBS do XML autorizado, e não o cálculo local, quando a SEFIN devolve alíquotas efetivas diferentes. O `vServ` enviado à SEFIN permanece a base do serviço (aluguel + repasses + taxa) e, na locação `99.03` com 100% de copropriedade, deve coincidir com `vTotOper` (E0433). No ambiente Mock, o XML autorizado discrimina `vBC`, alíquotas originais, redução, alíquotas efetivas, `vCBS` e `vIBS` nos campos `IBSCBS` para o DANFSe refletir esses valores.

Cadastro do cliente (Minha Conta / Admin): `codigoServico` = cTribNac, `codigoIndicadorOperacao` = cIndOp, `classificacaoTributaria` = cClassTrib — cada um com **6 dígitos** (FluentValidation).

### Prestador pessoa física

Na emissão, o prestador PF é identificado por **CPF** e **sem inscrição municipal** (equivalente lógico a `{ "prestador": { "cpf": "...", "inscricaoMunicipal": null } }` no XML da DPS). PJ continua exigindo IM quando `EnviarImPrestador=true`. Erros da SEFIN/API Nacional são devolvidos como `{ "erro": "..." }` e exibidos no diálogo Gerar cobrança.

Em **Development**, o padrão é `ProducaoRestrita`. Em outros ambientes, `Mock` (CI sem mTLS).

### Layout DPS (Anexo I v1.02 de 10/12/2026)

A documentação técnica de homologação foi atualizada em **10/12/2026 14h32** (horário de Brasília) e a de produção em **10/12/2026 14h43**. O leiaute vigente é o **Anexo I v1.02** (`anexo_i-sefin_adn-dps_nfse-snnfse_prodrest-v1-02-20261210.xlsx`), com XSD de produção restrita **20261208**. A DPS e o pedido de evento usam o atributo `versao="1.02"`.

- O emitente é sempre o cliente. `cLocEmi` usa o município IBGE do CNPJ do emitente, mesmo quando o imóvel fica em outra cidade. O município do imóvel permanece em `IBSCBS/imovel/cMun`. Sem essa igualdade a SEFIN responde **E0041** para MEI ou ME/EPP.
- `finNFSe` fica em `infDPS` (antes de `cLocEmi`); `indDest` é obrigatório na raiz de `infDPS` após `toma` e antes de `serv` (0 = destinatário = tomador). Sem `indDest` a SEFIN responde **E1235**.
- `IBSCBS` inclui `indFinal` (0 = não é uso/consumo pessoal; 1 = uso ou consumo pessoal). Locação para tomador PF envia `1`; tomador PJ envia `0`.
- `gUnidImob` aceita `inscImobFisc` (IPTU) e exige `cCIB` ou o endereço do imóvel. O complemento entra em `xCpl` quando existe.
- `gAjusteBCLocImoveis` (até 10 ocorrências) declara as parcelas fora da base: `01` IPTU, `03` condomínio, `04` redutor social (somente NBS `110021000`) e `99` taxa administrativa. `vServ` da locação `99.03` permanece igual a `vTotOper` quando a copropriedade é 100%.
- `emitRepres`/`indRepres` não entram na DPS. A SEFIN grava esse grupo na NFS-e autorizada somente quando a emissão é feita por representante ou procurador. A emissão deste app usa o certificado A1 do próprio locador (`tpEmit=1`).
- Em produção, a emissão do layout 1.02 usa `https://sefin.nfse.gov.br/v2/`. O endpoint `SefinNacional` permanece no período de transição só para o layout 1.01. A produção restrita continua em `https://sefin.producaorestrita.nfse.gov.br/SefinNacional/`.
- Os campos do Simples (`regApIBSCBSSN`, `cAtvSN`, `gTribSN`) constam da NT 009, mas o XSD publicado em 08/12/2026 ainda não os aceita. O emissor não os envia até um schema posterior incluí-los.

### Homologação — rejeições típicas (pipeline ok)

| Código | Significado | Ação |
|---|---|---|
| E0015 | Competência futura vs `dhEmi` | Emitir só no mês da competência (ou anterior) |
| E0120 | IM sem CNC complementar | `EnviarImPrestador=false` até cadastrar no CNC |
| E0312 | `cTribNac` não administrado pelo município | Ajustar código nacional conveniado em SP / município |
| E0207 | CPF do tomador inexistente na RFB | Usar documento real do inquilino |
| E0322 | IBS/CBS sem NBS | Informar `cNBS` (locação: `110021000` / `110022000`) |
| E0932 | cIndOp de imóvel sem grupo `imovel` | Enviar `IBSCBS/imovel/gLocacao` |
| E0959 | CST ≠ 3 primeiros dígitos de `cClassTrib` | CST `200` com `cClassTrib` `200027` |
| E0121 / E0128 | `prest/xNome` ou endereço com `tpEmit=1` | Enviar só CNPJ/CPF (+ regTrib); cadastro vem do CNC |
| E0532 | `tribISSQN` ≠ 4 em serviço `99.XX.XX` | Usar `tribISSQN=4` (não incidência) para `990301` |
| E1235 | Filho inválido em `infDPS` (ex.: `serv` sem `indDest`) | Incluir `indDest` (0) após `toma` e antes de `serv` |

O adapter autentica (mTLS A1), assina a DPS e fala com a SEFIN; autorização plena depende do CNC, lista de serviços do município e documentos do tomador.

## Cliente Demo (sandbox)

Para testes locais/homologação, o seed Development garante o emitente:

| Campo | Valor |
|---|---|
| Id | `e6c2a056-b096-4b51-852c-278a460bea4b` |
| Tipo | PJ |
| CNPJ | `15.809.930/0001-68` (`15809930000168`) |
| Razão social | `T THIMOTEO CONSULTORIA E SERVICOS DE ENGENHARIA LTDA` |
| Nome fantasia | `Cliente Demo` |

Pré-requisitos cadastrais (já preenchíveis pela UI): inscrição municipal, endereço completo, código de serviço, regime tributário e certificado A1 ativo.
