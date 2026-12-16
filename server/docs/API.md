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
| `GET /api/tweaks` | Cookie de sessão | `200 { items }` | Resumo por ajuste: execução, cada resultado, falhas e taxa; aceita filtros globais e `q`. |
| `GET /api/tweaks/{id}` | Cookie de sessão | `200` com detalhe | Motivos e falhas agrupadas por hardware, build do Windows e versão, mais até 20 execuções recentes. |
| `GET /api/diagnostics` | Cookie de sessão | `200 { items }` | Disparos antes/depois, resolução percentual, persistência, novos disparos e suspeitas abertas. |
| `GET /api/gain` | Cookie de sessão | `200 { runs, community, abWithoutProvenGain }` | GN-01 e IC por hardware; resultados A/B por classe, grupo e jogo, sem chamar IC cruzando zero de ganho comprovado. |
| `GET /api/errors` | Cookie de sessão | `200 { items }` | Assinaturas redigidas agrupadas por tipo, etapa, versão e contagem de instalações/ocorrências. |
| `GET /api/versions` | Cookie de sessão | `200 { versions, latestDifference }` | Compara as versões mais recentes no recorte e mostra a diferença na taxa de falha. |
| `GET /api/audit/findings` | Cookie de sessão | `200 { items }` | Achados abertos e ação sugerida; filtro opcional `severity=high|medium|low`. |
| `GET /api/audit/export` | Cookie de sessão | `200` `audit.json` schema 1 | Agrega achados ativos por tipo/gravidade. Não contém nome de PC, ID de instalação/admin ou detalhe bruto. É evidência de campo informativa, não substitui laboratório. |
| `GET /api/admin/beta-codes` | Cookie de sessão | `200 { items }` | Lista rótulo e estado dos códigos; nunca retorna hashes nem valores. |
| `POST /api/admin/beta-codes` | Cookie + CSRF | `201 { id, label, code }` | Cria código aleatório. O valor aparece nesta resposta uma única vez; somente seu hash é salvo. |
| `POST /api/admin/beta-codes/{id}/revoke` | Cookie + CSRF | `204` | Revoga o código e registra a ação administrativa. |
| `GET /api/admin/installations` | Cookie de sessão | `200 { items, page, pageSize, totalCount }` | Busca `q` por PC/hardware; página até 100. A tela limita cada página a 50. |
| `POST /api/admin/installations/{id}/revoke` | Cookie + CSRF | `204` | Revoga a instalação e registra a ação administrativa. |
| `DELETE /api/admin/installations/{id}` | Cookie + CSRF | `204` | Exclui instalação, relatórios, erros e resultados associados; mantém o evento administrativo de exclusão. |
| `GET/PUT /api/admin/retention` | Cookie; PUT + CSRF | `200 { months, minimumMonths, maximumMonths }` | Lê/altera a retenção de 1 a 120 meses; cada alteração é auditada. |
| `GET/PUT /api/admin/webhook` | Cookie; PUT + CSRF | `200 { configured, host }` | Aceita HTTPS na porta 443 e caminho exato Discord sem query, ou Telegram com somente `?chat_id=<id>` ou `?chat_id=@canal`. A API não devolve a URL; persiste o destino inteiro cifrado e exige chave local. |
| `GET /api/admin/state` | Cookie de sessão | `200 { databaseReady, sessionActive, sessionStartedAt, latestBackupOk, diskUsagePercent }` | Estado do banco e da sessão ativa; `latestBackupOk` descreve a sessão concluída mais recente, não a sessão que está rodando. Sem sessão concluída, fica `null`. |
| `GET /api/admin/audit-log` | Cookie de sessão | `200 { items, page, pageSize, totalCount }` | Lista até 100 ações administrativas recentes por página. A exportação identificável dessa lista é separada de `audit.json`. |

Os campos, tipos JSON, parâmetros, autenticação bearer/cookie e respostas descritos nos endpoints também estão no arquivo
[openapi.json](openapi.json). A especificação é consumida pelo gerador do cliente TypeScript do painel.

## CLI de sessão de teste

Execute no contêiner da API: `docker compose exec api novais-server session start [--label <rótulo>]` registra início em UTC (rótulo opcional de até 100 caracteres) e `docker compose exec api novais-server session stop --backup-ok` encerra após o backup confirmar sucesso. `session stop` sem essa opção encerra sem marcar backup concluído. O PostgreSQL permite somente uma sessão ativa; cada início e encerramento também gera uma ação genérica no log administrativo.

O comando interno `docker compose exec api novais-server health ready` consulta `http://127.0.0.1:8080/health/ready` de dentro do contêiner para que os scripts de operação esperem a prontidão antes de registrar uma sessão. Em desenvolvimento, `novais-server seed-demo --count 10000` gera até 10.000 execuções sintéticas, somente fora de Production; sem `--count`, cria uma execução.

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

Três schemas inválidos para a mesma instalação dentro de 24 horas ou um limite por instalação atingido marcam a instalação
como suspeita para revisão. A base registra apenas contagem e horários desse controle; o IP e o corpo inválido não são
retidos. A suspeita expira em sete dias. Alertas são reconciliados na inicialização, após ingestões aceitas e em intervalo de
cinco minutos; somente a abertura envia webhook, e o estado do alerta permanece salvo quando o destino falha.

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
