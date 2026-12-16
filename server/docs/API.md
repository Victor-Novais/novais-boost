# API do servidor NOVAIS boost

Contrato HTTP da API beta. O [OpenAPI 3.1](openapi.json) é gerado no build a partir dos metadados dos endpoints. A CI gera
uma cópia e falha quando ela difere deste arquivo versionado. A API não publica uma rota de documentação em runtime; `/openapi/v1.json`
é mapeada somente no environment isolado `OpenApiTests` para conferir o contrato e a autenticação em testes HTTP.

Todas as rotas usam JSON UTF-8, exceto respostas `204` e `202` sem corpo. Erros usam `application/problem+json` e um campo
`type` estável em `https://novais.invalid/problems/{código}`; detalhes internos e pilhas não são retornados.

## Rotas

| Método e rota | Autenticação | Sucesso | Uso |
|---|---|---|---|
| `GET /health` | Nenhuma | `200 { status, version }` | Sondagem de processo, sem acesso ao banco. |
| `GET /health/ready` | Nenhuma | `200 { status: "ready", db: "connected" }` ou `503 { status: "not_ready", db: "unavailable" }` | Sondagem de prontidão do banco. |
| `POST /v1/installations` | Código beta no JSON | `201 { token }` na criação ou `200 { token }` ao girar o token de um ID já cadastrado | Recebe `betaCode`, `installationId`, `pcName` e `appVersion`. O token retornado só é mostrado nesta resposta. |
| `POST /v1/reports` | `Authorization: Bearer <token>` | `202 { runId, duplicate }` | Recebe um `RunReport` v1, exige consentimento e confere ID e nome do PC com a instalação. Duplicatas pelo SHA-256 do corpo mantêm o mesmo `runId`. |
| `POST /v1/errors` | `Authorization: Bearer <token>` | `202`, sem corpo | Recebe um relatório de erro e aplica novamente o redator antes de armazenar. |
| `POST /v1/community/results` | `Authorization: Bearer <token>` | `202`, sem corpo | Recebe uma lista de resultados coletivos no formato `CommunityResult`. |
| `GET /v1/community/evidence?cpu={cpu}&gpu={gpu}` | Nenhuma | `200` com lista de evidências | Consulta CPU e GPU; resposta pública armazenável em cache por 5 minutos. |
| `GET /v1/community/summary` | Nenhuma | `200` com resumo por classe de hardware | Esconde ajustes com menos de 3 resultados. A marca `proven` exige ao menos 30 amostras, limite inferior do intervalo acima de zero e nenhuma amostra `Worse`. Cache de 5 minutos. |
| `DELETE /v1/installations/me` | `Authorization: Bearer <token>` | `204`, inclusive se a exclusão já tiver ocorrido | Apaga os dados associados à instalação autenticada e registra somente um evento genérico de exclusão. |
| `POST /api/auth/login` | Nenhuma | `200 { challengeToken }` | Verifica e-mail e senha Argon2id e abre um desafio TOTP de cinco minutos. |
| `POST /api/auth/totp` | `challengeToken` no JSON | `200 { csrfToken }` e cookie de sessão | Confere TOTP, impede reutilização do mesmo período e cria sessão HttpOnly de oito horas. |
| `GET /api/me` | Cookie de sessão | `200 { email, csrfToken }` | Confere a sessão do administrador e entrega o token CSRF da sessão. |
| `POST /api/auth/logout` | Cookie de sessão + `X-CSRF-Token` | `204` | Revoga a sessão, registra `admin.logout` e apaga o cookie. |
| `GET /api/overview` | Cookie de sessão | `200 { statistics, alerts }` | Indicadores agregados e atividade diária; filtros `from`, `to`, `version`, `hw`, `windows` e `mode`. |
| `GET /api/runs` | Cookie de sessão | `200 { items, nextCursor, totalCount }` | Lista execuções por cursor; aceita filtros globais, `q`, `installationId` e `pageSize` de 1 a 100. |
| `GET /api/runs/{id}` | Cookie de sessão | `200 { run, report }` | Projeção e JSON bruto já redigido de uma execução. |
| `GET /api/runs/{id}/raw` | Cookie de sessão | `200` com JSON redigido | Retorna somente o corpo redigido armazenado para a execução. |
| `GET /api/installations` | Cookie de sessão | `200 { items, totalCount, page, pageSize }` | PCs com execuções no recorte; paginação por `page`, máximo 100 por página e busca `q`. |
| `GET /api/installations/{id}` | Cookie de sessão | `200` com a instalação | Hardware, estado, datas e execução mais recente do PC. |
| `GET /api/filter-options` | Cookie de sessão | `200 { versions, hardware, windows }` | Opções existentes nos relatórios para os filtros do painel. |

Os campos, tipos JSON, parâmetros, autenticação bearer/cookie e respostas descritos nos endpoints também estão no arquivo
[openapi.json](openapi.json). A especificação é consumida pelo gerador do cliente TypeScript do painel.

## Limites e erros

- O corpo máximo é **1.048.576 bytes (1 MiB)**. Excesso recebe `413` com o tipo `payload_too_large`.
- `POST /v1/installations`: 10 solicitações por hora por IP.
- Envio de relatório, erro ou resultado coletivo: 30 por minuto por instalação autenticada e 300 por hora por IP.
- Excesso de quota recebe `429`, tipo `rate_limited` e cabeçalho `Retry-After`.
- Erros de validação recebem `400` (`invalid_schema`, `consent_missing`, `pc_name_mismatch` ou `invalid_beta_code`); token ausente/inválido recebe `401` (`unauthorized`); instalação ou código revogado recebe `403` (`revoked`). Indisponibilidade de armazenamento recebe `503`.

O IP para quota é lido de `CF-Connecting-IP` quando a API está atrás do túnel Cloudflare; ele permanece somente na memória do
processo e nunca é gravado em tabelas, relatórios, auditoria ou logs. O token da instalação é armazenado como hash com pepper;
seu valor original não é persistido. Instalações, códigos beta, relatórios brutos já redigidos, projeções, erros, resultados
coletivos e auditoria são persistidos em PostgreSQL. A prontidão consulta o banco real e retorna indisponível quando ele não
responde.

## Segurança e privacidade

As rotas de envio exigem token individual. A API valida novamente o relatório, aplica o redator no servidor e confere os dados
de identidade com o cadastro. Resultados coletivos são associados internamente à instalação apenas para permitir a exclusão
solicitada por ela; a identificação não integra as consultas públicas. A rota de exclusão remove os dados associados ao
cadastro. Os limites de requisição são aplicados antes da leitura e da desserialização do corpo.

As rotas `/api/*` exigem sessão de administrador, exceto os dois passos de login. As rotas de leitura do painel consultam
somente a projeção e os relatórios redigidos; as respostas seguem os filtros e limites documentados no OpenAPI. O login limita tentativas por IP em memória e
bloqueia a conta por 15 minutos depois de cinco falhas de senha ou TOTP. A sessão opaca dura oito horas; somente seu hash fica
no banco. O cookie é `HttpOnly`, `Secure`, `SameSite=Strict` e `Path=/`. Solicitações que alteram estado também precisam do
`X-CSRF-Token`, derivado da sessão e comparado em tempo constante. A chave TOTP fica cifrada no banco com AES-256-GCM e uma
chave de configuração separada; tanto a senha quanto o segredo de TOTP são provisionados pela CLI, nunca por uma rota pública.
