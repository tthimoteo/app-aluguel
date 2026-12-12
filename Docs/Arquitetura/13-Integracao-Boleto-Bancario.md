# 13 — Boleto bancário (removido)

A emissão de boleto bancário de aluguel **não faz mais parte do produto**. A geração de cobrança grava a NFS-e e os documentos fiscais sem chamar integração bancária e sem exigir cadastro de credenciais do banco.

A interface não oferece:

- cadastro de integração bancária em Minha Conta ou na edição do cliente;
- download de boleto na cobrança;
- rotas `GET /api/boleto-provedores`, `GET/PUT /api/clientes/{id}/integracao-boleto` e `GET /api/cobrancas/{id}/boleto.pdf`.

As tabelas `boleto` e `integracao_boleto_cliente` permanecem no banco para não apagar histórico já gravado. A remoção de uma cobrança antiga ainda apaga o boleto vinculado, se existir. Relatórios usam o vencimento do boleto histórico quando ele existe; nas cobranças novas, o vencimento é recalculado pela competência, pelo dia de cobrança do imóvel e pelo tipo de semana do contrato.
