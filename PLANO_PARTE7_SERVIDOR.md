# NOVAIS boost — Plano de Ação da Parte 7: servidor próprio de auditoria

Versão 2.1 · 15/12/2026 · Substitui a versão 1 (PR #43). Ponto de partida: `main` com a Parte 6 e o envio automático do beta.

**Modo de operação: sob demanda.** O servidor roda no PC e no Docker do desenvolvedor só quando ele chamar alguém para testar.
Fora dessas sessões o Docker fica desligado. O app guarda os relatórios e envia quando o servidor voltar.

A Parte 6 manda os relatórios para uma pasta do Google Drive, onde cada execução vira um documento solto. A Parte 7 troca o
destino por um **servidor próprio em Docker, no PC do desenvolvedor**, com banco, API e painel web acessível de qualquer lugar.
Durante uma sessão de testes, todo relatório de quem roda o NOVAIS boost vai para a API, é guardado no banco e aparece no painel já cruzado por ajuste, por
regra de diagnóstico, por hardware, por versão do app e por PC, com a lista do que precisa de atenção.

Este documento é a especificação completa: estrutura do repositório, contratos, banco, rotas, telas, alertas, testes, CI,
operação e entrada em produção. Um agente deve conseguir implementar tudo a partir dele sem decidir arquitetura de novo.

## Sumário

0. Como usar este documento
1. Decisão: um repositório, não três
2. Análise de viabilidade
3. Arquitetura
4. Estrutura do repositório
5. Contrato compartilhado (`NovaisBoost.Contracts`)
6. Banco de dados
7. API
8. Painel
9. Alertas e achados de auditoria
10. Segurança e LGPD
11. Operação sob demanda
12. Desenvolvimento local
13. Testes e CI
14. Regras de execução
15. Fases F58 a F67
16. O que depende do usuário
17. Riscos
18. Condição de pronto

---

## 0. Como usar este documento

- Leia junto com `AGENTS.md`, `PLANO_PARTE6_BETA.md` (relatório e consentimento) e `docs/PRIVACIDADE.md`.
- Status na tabela **P7.2** do `PLANO_DE_ACAO.md` e no `docs/PROGRESSO.md`. Execução contínua por `PROMPT_PARTE7.md`.
- `✅C` = pronto em código com CI verde. `✅` = funcionando no servidor real com um relatório de verdade (F67).
- Onde este plano fixa um nome, uma rota, uma coluna ou um limite, use exatamente esse valor. Onde deixa uma escolha, decida
  pela opção mais segura e registre em `docs/DECISOES.md`.

## 1. Decisão: um repositório, não três

A ideia de três repositórios seria: app Windows, API e painel. Comparação:

| Critério | Três repositórios | Um repositório com `server/` |
|---|---|---|
| Contrato do relatório (app ↔ API) | Precisa virar pacote NuGet publicado e versionado; toda mudança exige PR em dois repositórios e publicação no meio | Projeto `NovaisBoost.Contracts` referenciado pelos dois; mudança e teste no mesmo PR |
| Tipos do painel (API ↔ web) | Cópia ou pacote npm do contrato OpenAPI | Gerados do `openapi.json` do mesmo commit |
| Teste de ponta a ponta (app envia → API grava → painel mostra) | Precisa juntar três checkouts na CI | Um job, um commit |
| CI | Três pipelines, segredos e regras de branch repetidos | Um pipeline com filtros por pasta: mudança só no painel não roda os testes do Windows |
| Permissões e privacidade | Permite um repositório privado para o servidor | O repositório é público; o código do servidor não tem segredos, então ser público não muda a segurança (credenciais ficam no `.env` e nos segredos da CI) |
| Ritmo de entrega | Versões independentes | Versões independentes também: tags `v*` para o app e `server-v*` para o servidor |
| Custo para um desenvolvedor solo | Alto | Baixo |

**Decisão: um repositório.** A separação certa é por projeto e por pasta, não por repositório. O ganho real que se buscaria
com três repositórios (servidor não carregar o app inteiro) vem da extração do `NovaisBoost.Contracts` (seção 5).

Quando dividir no futuro: se o servidor passar a ter outras pessoas trabalhando sem acesso ao app, se o repositório do app
precisar ficar privado, ou se o servidor virar produto separado. Nesse dia, `server/` sai com `git subtree split` e o
`NovaisBoost.Contracts` vira pacote NuGet. Registre esta decisão em `docs/DECISOES.md` (F58).

## 2. Análise de viabilidade

**Veredito: viável, com duas condições:** túnel de saída (a internet de casa não precisa abrir porta) e domínio próprio (a URL
gravada no exe nunca muda).

### 2.1 O que já existe e é reaproveitado

| Peça | Hoje | Na Parte 7 |
|---|---|---|
| `RunReport` (12 seções, schema v1) | Core, testado | Vai para `NovaisBoost.Contracts`, usado pelo app e pela API |
| Redator de privacidade | Core, testado | Vai para `NovaisBoost.Contracts`; roda no app e de novo na API |
| Consentimento único, nome do PC, ID da instalação, `--beta-status` | App, testado | Mantidos; o destino muda |
| Receptor embutido pela CI (`AssemblyMetadata`) | `NOVAIS_BETA_ENDPOINT`, `NOVAIS_BETA_CODE` | `NOVAIS_SERVER_URL`, `NOVAIS_BETA_CODE` |
| Fila local com reenvio | 7 dias | 30 dias, com espera crescente |
| Base coletiva | Worker Cloudflare nunca publicado (P-07) | Migra para a API; os testes do Worker viram a referência; P-07 encerrado |
| Relatório de erros | POST para endpoint configurável, sem servidor | Migra para a API |
| `audit.ps1`, `lab-ingest.ps1` | Leem `lab/` | Leem também a exportação do servidor (evidência de campo, separada da de laboratório) |

### 2.2 Pontos de atenção

| Ponto | Situação | Solução |
|---|---|---|
| Acesso de fora de casa | IP dinâmico e, muitas vezes, CGNAT | Cloudflare Tunnel (recomendado) ou Tailscale Funnel |
| URL gravada no exe | Trocar a URL obriga a mandar exe novo | Domínio próprio desde o primeiro exe |
| Servidor desligado fora das sessões | Quem rodar o app nessa hora não envia na hora | O app guarda na fila por 30 dias, avisa o testador em uma linha e envia na próxima abertura com o servidor ligado |
| Sessão de teste | O desenvolvedor precisa lembrar de ligar e desligar | `start.ps1` liga tudo e mostra as URLs; `stop.ps1` faz backup e desliga |
| Energia | Só gasta durante as sessões | Sem custo fixo |
| Exposição | Serviço aberto a partir de casa | Só `/v1/*` e `/health` públicos; painel atrás de Access + login com TOTP; banco interno |
| Dados falsos | Quem extrair o código do beta do exe pode enviar lixo | Token por instalação, revogação, limites, validação estrita |
| LGPD | Destino muda do Google para o desenvolvedor | Política nova, consentimento pedido de novo, retenção, exclusão |
| Volume | 17 a 60 KB por relatório | 10 mil execuções ocupam menos de 1 GB |

### 2.3 Custos (estimativa)

| Opção | Custo mensal | Observação |
|---|---|---|
| PC de casa, só nas sessões (escolhido) | Energia das horas de sessão | Sem custo fixo |
| Mini PC ou VPS, se um dia precisar de 24 h | R$ 5 a R$ 60 | Mesmo compose; migração = backup + DNS |
| VPS | R$ 25 a R$ 60 | Migração = backup + DNS |
| Domínio `.com.br` | cerca de R$ 40 por ano | Necessário para URL fixa |
| Cloudflare (Tunnel, Access, WAF) ou Tailscale | R$ 0 nos planos grátis | Exige conta |

## 3. Arquitetura

```
App NOVAIS boost ── HTTPS POST /v1/* ──► Cloudflare (api.<dominio>, WAF, limite por IP)
                                              │ túnel de saída
Você ── HTTPS painel.<dominio> ──► Cloudflare Access (código por e-mail)
                                              │
┌──────────────── Docker (projeto "novais") ──┼──────────────────────────────┐
│  cloudflared ──► caddy :80                                                  │
│                    ├─ api.<dominio>/v1/*, /health ──► api :8080             │
│                    ├─ painel.<dominio>/api/*       ──► api :8080 (cookie)   │
│                    └─ painel.<dominio>/*           ──► arquivos do painel   │
│  api ──► postgres :5432 (rede "data", sem porta publicada)                  │
│  backup: pg_dump diário → age → rclone → nuvem do usuário                   │
│  ligado só nas sessões: start.ps1 ... stop.ps1 (backup ao desligar)         │
└─────────────────────────────────────────────────────────────────────────────┘
```

| Componente | Versão | Imagem / pacote |
|---|---|---|
| API | .NET 10, ASP.NET Core minimal API | imagem própria `ghcr.io/victor-novais/novais-server-api` (base `mcr.microsoft.com/dotnet/aspnet:10.0`, usuário não root) |
| Painel | React 19, Vite, TypeScript estrito, shadcn/ui, TanStack Router, Query e Table, Recharts | servido pelo Caddy a partir da imagem `novais-server-web` |
| Banco | PostgreSQL 17 | `postgres:17-alpine` com versão fixa |
| Proxy | Caddy 2 | `caddy:2-alpine` com versão fixa |
| Túnel | cloudflared ou tailscale | perfis `cloudflare` e `tailscale` do compose |
| Backup | pg_dump + age + rclone | imagem própria `novais-server-backup` |
| ORM | EF Core 10 + Npgsql | migrations no projeto `Data` |
| Logs | Serilog JSON no stdout, rotação pelo Docker | — |

Todas as imagens com tag e digest fixos no compose. Nada de `latest`.

## 4. Estrutura do repositório

```
src/
  NovaisBoost.Contracts/          (novo) modelos do relatório, JSON, redator, DTOs de erro e base coletiva
  NovaisBoost.Core/               referencia Contracts
  NovaisBoost.App/ · NovaisBoost.Gui/
tests/
  NovaisBoost.Contracts.Tests/    (novo)
server/
  NovaisBoost.Server.sln
  Directory.Build.props           analisadores como erro, nullable, versão do servidor
  src/
    NovaisBoost.Server.Api/       rotas, autenticação, limites, serviços em segundo plano
    NovaisBoost.Server.Data/      DbContext, entidades, migrations, projeção, consultas
    NovaisBoost.Server.Cli/       comandos de administração (admin, reprocess, retention, export)
  tests/
    NovaisBoost.Server.Tests/             unidade
    NovaisBoost.Server.IntegrationTests/  WebApplicationFactory + Postgres em contêiner
  web/                            painel (pnpm)
    src/routes · src/components · src/api (gerado do OpenAPI) · e2e/ (Playwright)
  deploy/
    compose.yaml · compose.dev.yaml · Caddyfile · .env.example
    cloudflared/config.example.yml · backup/Dockerfile · backup/backup.sh · backup/restore.sh
  scripts/
    start.ps1 · stop.ps1 · update.ps1 · logs.ps1 · backup-now.ps1 · restore-test.ps1 · dev.ps1
    fake-client.ps1               envia relatórios de exemplo para um servidor de teste
  docs/
    ARQUITETURA.md · API.md · openapi.json · OPERACAO.md · SEGURANCA.md · GO-LIVE.md · PAINEL.md
.github/workflows/
  ci.yml                          (atual, app) ganha filtros de pasta e o Contracts
  server.yml                      (novo) API, painel, compose, ponta a ponta, segurança
  server-release.yml              (novo) imagens no GHCR com tag server-v*
```

## 5. Contrato compartilhado (`NovaisBoost.Contracts`)

- Projeto `net10.0`, sem dependência de Windows, sem dados embutidos, sem `Strings`.
- Move do Core para cá, mantendo o namespace `NovaisBoost.Core` para não mexer nos usos: `RunReport` e todos os seus records,
  `RunReportJson`, `RunReportPrivacyRedactor`, `TweakOutcome*`, `TweakLevel`, os records da base coletiva
  (`CommunityResult`, `CommunityEvidence`, `CommunityClassSummary`) e o DTO do relatório de erro.
- O redator recebe o texto de substituição como parâmetro (`replacement`); o Core mantém o atalho que lê `Strings`.
- Novo `RunReportValidator.Validate(RunReport) → IReadOnlyList<ContractError>`: schema v1, seções obrigatórias, consentimento,
  nome do PC (3 a 40 caracteres, `[\p{L}\p{N} -]`), ID GUID, tamanhos máximos por campo, datas plausíveis. App e API usam o
  mesmo validador.
- `ContractVersion.Current = 1`. Mudança incompatível exige `2` e conversor de 1 para 2 na API.
- Testes próprios (`NovaisBoost.Contracts.Tests`) e cobertura ≥ 95%.

## 6. Banco de dados

Nomes em `snake_case`. Todas as datas `timestamptz` em UTC. Chaves `uuid` geradas na API.

| Tabela | Colunas principais | Índices |
|---|---|---|
| `installations` | `id` (= ID da instalação do app), `pc_name`, `token_hash`, `first_seen`, `last_seen`, `app_version`, `hw_class`, `windows_build`, `revoked_at`, `suspect` | `last_seen`, `hw_class` |
| `beta_codes` | `id`, `code_hash`, `label`, `created_at`, `revoked_at` | — |
| `reports_raw` | `id`, `installation_id`, `received_at`, `sha256` (único), `schema_version`, `body jsonb`, `projected_at`, `projection_error` | `installation_id, received_at` |
| `runs` | `id`, `report_id`, `installation_id`, `started_at`, `duration_ms`, `mode`, `level`, `game`, `profile`, `app_version`, `windows_version`, `windows_build`, `windows_edition`, `cpu`, `cpu_vendor`, `gpu`, `gpu_vendor`, `ram_gb`, `ram_mts`, `is_notebook`, `on_battery`, `health_before`, `health_after`, `gain_index`, `gain_ci_low`, `gain_ci_high`, `gain_cv`, `opinion_rating`, `opinion_comment`, `restore_point_created`, `backup_id`, `complete` | `started_at`, `app_version`, `(cpu_vendor, gpu_vendor)`, `installation_id` |
| `run_tweaks` | `run_id`, `tweak_id`, `name`, `planned`, `status`, `reason`, `reason_detail`, `error`, `requires_reboot`, `values jsonb` | `(tweak_id, status)`, `run_id` |
| `run_problems` | `run_id`, `phase` (`before`/`after`), `rule_id`, `severity`, `title`, `state` (`continuing`/`resolved`/`new`) | `(rule_id, phase)` |
| `run_repairs` | `run_id`, `repair_id`, `status`, `error` | `repair_id` |
| `run_errors` | `run_id`, `stage`, `type`, `message`, `signature` | `signature` |
| `run_metrics` | `run_id`, `phase`, `key`, `value`, `unit` | `(key, phase)` |
| `error_reports` | `id`, `installation_id`, `received_at`, `app_version`, `windows_build`, `type`, `message`, `stack_signature`, `body jsonb` | `stack_signature` |
| `community_results` | campos do `CommunityResult` + `installation_id`, `received_at` | `(tweak, hw_class)` |
| `alerts` | `id`, `kind`, `key`, `severity`, `opened_at`, `last_seen_at`, `resolved_at`, `details jsonb` | `(kind, key)` único enquanto aberto |
| `server_sessions` | `id`, `started_at`, `stopped_at`, `label`, `backup_ok` | `started_at` |
| `admin_users` | `id`, `email`, `password_hash` (Argon2id), `totp_secret_enc`, `failed_attempts`, `locked_until`, `created_at` | `email` único |
| `audit_log` | `id`, `at`, `admin_id`, `action`, `target`, `details jsonb` | `at` |
| `settings` | `key`, `value jsonb` (retenção, alertas, webhook) | — |

**Projeção.** `RunReportProjector.Project(reportRaw) → entidades`: função pura testada com as amostras de `beta/samples/` e com
relatórios gerados pelos testes do app. Roda no recebimento (na mesma transação) e no comando `reprocess`.

**Estatísticas.** Visões materializadas `mv_tweak_stats`, `mv_rule_stats`, `mv_version_stats`, `mv_hw_stats`, atualizadas
por um serviço em segundo plano a cada 5 minutos (`REFRESH MATERIALIZED VIEW CONCURRENTLY`).

**Retenção.** Padrão 12 meses, configurável em `settings`. Serviço diário apaga brutos e projeções mais antigos e registra no
`audit_log`.

**Classe de hardware.** `hw_class = "<cpu_vendor>/<gpu_vendor>"` (`amd`, `intel`, `nvidia`, `qualcomm`, `other`), a mesma
regra grossa da base coletiva atual.

## 7. API

Erros no formato `application/problem+json` com `type` estável (`invalid_schema`, `consent_missing`, `pc_name_mismatch`,
`payload_too_large`, `unauthorized`, `revoked`, `rate_limited`, `duplicate`), sem pilha nem detalhes internos.

### 7.1 Rotas públicas do app (`api.<dominio>`)

| Rota | Corpo | Resposta | Regras |
|---|---|---|---|
| `POST /v1/installations` | `{ betaCode, installationId, pcName, appVersion }` | `201 { token }` ou `200 { token }` (repetição) | Código válido e não revogado; token aleatório de 32 bytes em base64url, guardado só o hash SHA-256 com pepper do `.env`; repetição com o mesmo ID gira o token |
| `POST /v1/reports` | `RunReport` v1 | `202 { runId, duplicate }` | `Authorization: Bearer <token>`; validador do Contracts; redator de novo; `pcName` igual ao da instalação; idempotente por SHA-256 do corpo |
| `POST /v1/errors` | relatório de erro | `202` | Token; redator |
| `POST /v1/community/results` | lista de `CommunityResult` | `202` | Token; mesmas validações do Worker |
| `GET /v1/community/evidence?cpu=&gpu=` | — | lista de `CommunityEvidence` | Sem token; cache 5 min |
| `GET /v1/community/summary` | — | lista de `CommunityClassSummary` | Sem token; esconde ajuste com menos de 3 resultados |
| `DELETE /v1/installations/me` | — | `204` | Token; apaga tudo da instalação e registra no `audit_log` |
| `GET /health` | — | `{ status, version }` | Sem token |
| `GET /health/ready` | — | `{ status, db }` | Só rede interna |

Limites: corpo de 1 MB; `POST /v1/installations` 10 por hora por IP; envios 30 por minuto por instalação e 300 por hora por
IP. O IP vem do cabeçalho do túnel (`CF-Connecting-IP`), só confiável quando a requisição chega do `cloudflared`; ele é usado
em memória para o limite e nunca é gravado.

### 7.2 Rotas do painel (`painel.<dominio>/api`, cookie de sessão)

| Grupo | Rotas |
|---|---|
| Sessão | `POST /api/auth/login` (e-mail + senha) → `POST /api/auth/totp` → cookie `HttpOnly`, `Secure`, `SameSite=Strict`, 8 h; `POST /api/auth/logout`; `GET /api/me`. Proteção CSRF por cabeçalho e token |
| Visão geral | `GET /api/overview?from&to&version&hw&windows` |
| Execuções | `GET /api/runs` (paginação por cursor, filtros, busca por PC), `GET /api/runs/{id}`, `GET /api/runs/{id}/raw` |
| PCs | `GET /api/installations`, `GET /api/installations/{id}` |
| Ajustes | `GET /api/tweaks`, `GET /api/tweaks/{tweakId}` (por status, motivo, hardware, Windows, versão) |
| Diagnóstico | `GET /api/rules`, `GET /api/rules/{ruleId}` |
| Ganho | `GET /api/gain?groupBy=hw|tweak|game` |
| Erros | `GET /api/errors`, `GET /api/errors/{signature}` |
| Versões | `GET /api/versions`, `GET /api/versions/compare?a&b` |
| Auditoria | `GET /api/audit/findings`, `GET /api/alerts`, `POST /api/alerts/{id}/resolve` |
| Administração | `GET/POST /api/admin/beta-codes`, `POST /api/admin/beta-codes/{id}/revoke`, `POST /api/admin/installations/{id}/revoke`, `DELETE /api/admin/installations/{id}`, `GET/PUT /api/admin/settings`, `GET /api/admin/audit-log`, `GET /api/admin/health` (backup, disco, sessão ativa) |
| Exportação | `GET /api/export/runs.csv`, `GET /api/export/audit.json` (para `audit.ps1` e `lab-ingest.ps1`, também por chave de API de leitura definida no `.env`) |

O contrato OpenAPI é gerado no build, salvo em `server/docs/openapi.json` e comparado na CI. O cliente TypeScript do painel é
gerado desse arquivo (`openapi-typescript`).

### 7.3 Serviços em segundo plano (dentro da API)

| Serviço | Frequência | Faz |
|---|---|---|
| `StatsRefresher` | 5 min | Atualiza as visões materializadas |
| `AlertEvaluator` | 5 min e após cada relatório | Abre, atualiza e fecha alertas (seção 9) |
| `RetentionJob` | ao iniciar e a cada 24 h ligado | Apaga dados vencidos |
| `WebhookNotifier` | ao abrir alerta | Discord ou Telegram, se configurado |

### 7.4 CLI de administração (`novais-server`)

`admin create --email`, `admin reset-totp --email`, `beta-code create --label`, `reprocess [--since]`, `retention run`,
`export audit`, `seed-demo` (recusa rodar se `ASPNETCORE_ENVIRONMENT=Production`). Roda com
`docker compose exec api novais-server ...`.

## 8. Painel

Modo de uso: ferramenta de trabalho (Operate). Precisão, leitura rápida e consistência valem mais que efeito. Identidade
NOVAIS: roxo da marca como acento, tipografia forte nos títulos, tema claro e escuro, pt-BR.

### 8.1 Elementos comuns

- Barra de filtros global, mantida na URL: período (7 d, 30 d, 90 d, personalizado), versão do app, classe de hardware,
  Windows, modo (simulação ou aplicação).
- Toda tabela: ordenação, busca, paginação, colunas fixas no celular por lista empilhada, exportação CSV.
- Todo número leva às execuções que o formam.
- Estados de carregando, vazio (com o que fazer), erro (com o que fazer) e sem permissão em todas as telas.
- Acessibilidade: teclado em tudo, foco visível, contraste AA, gráficos com tabela equivalente, `prefers-reduced-motion`.
- Desempenho: LCP < 2,5 s e INP < 200 ms com 10 mil execuções de demonstração.

### 8.2 Telas

| Tela | Rota | Conteúdo |
|---|---|---|
| Entrar | `/entrar` | E-mail, senha, código TOTP; mensagens de bloqueio |
| Visão geral | `/` | Conclusão em uma frase (ex.: "3 ajustes falharam em mais de um PC nesta semana"); números: PCs ativos, execuções 7 e 30 d, % de ajustes aplicados e conferidos, % de falhas, saúde antes × depois, mediana do GN-01; gráfico de execuções por dia; alertas abertos |
| Execuções | `/execucoes` | Tabela: data, PC, versão, modo, nível, aplicados, falhas, saúde antes → depois, GN-01 |
| Execução | `/execucoes/:id` | As 12 seções; ajustes com valor antes, esperado e lido; diagnóstico antes × depois lado a lado; erros; opinião; JSON bruto com botão Copiar |
| PCs | `/pcs` | Tabela: nome, hardware, última execução, execuções, saúde atual, revogado |
| PC | `/pcs/:id` | Linha do tempo de execuções, evolução da saúde, hardware |
| Ajustes | `/ajustes` | Por ajuste: execuções, aplicado e conferido, aplicado sem conferência, já estava, pulado, falhou, taxa de falha; barras empilhadas |
| Ajuste | `/ajustes/:id` | Motivos de pulo, falhas por hardware, Windows e versão, erros mais comuns, execuções |
| Diagnóstico | `/diagnostico` | Regras: disparos, % resolvida depois, persistentes, suspeitas |
| Ganho | `/ganho` | GN-01 e IC por classe de hardware, grupo de ajustes e jogo; quantos A/B sem ganho comprovado |
| Erros | `/erros` | Assinaturas: tipo, etapa, versões, PCs, primeira e última vez |
| Versões | `/versoes` | Comparação N × N−1 com diferenças destacadas |
| Auditoria | `/auditoria` | Achados abertos (seção 9) com a ação sugerida e o link para a evidência |
| Administração | `/admin` | Códigos do beta, instalações (revogar, excluir), retenção, webhook, estado do backup e do disco, sessões de teste, registro de auditoria |

## 9. Alertas e achados de auditoria

| Tipo | Regra | Gravidade |
|---|---|---|
| `tweak_failure_multi_pc` | Mesmo ajuste com `failed` em ≥ 2 instalações diferentes nos últimos 7 dias | alta |
| `tweak_unverified` | Ajuste com `appliedUnverified` em ≥ 30% de ≥ 10 execuções | média |
| `version_regression` | Taxa de falha de um ajuste na versão N maior que na N−1 em ≥ 10 pontos, com ≥ 10 execuções em cada | alta |
| `new_error_signature` | Assinatura de erro vista pela primeira vez nas últimas 24 h | média |
| `error_spike` | Assinatura com ≥ 3× a média diária dos 7 dias anteriores | alta |
| `rule_persistent` | Regra que continua depois da otimização em ≥ 80% de ≥ 10 execuções | média |
| `rule_suspect` | Regra que dispara em ≥ 5 execuções com opinião 5 e nenhuma ação associada aplicada | baixa |
| `gain_negative` | GN-01 com IC inteiro abaixo de zero numa classe de hardware com ≥ 5 A/B | alta |
| `installation_suspect` | Instalação com envios fora do padrão (limite atingido, schema inválido repetido) | média |
| `server_backup_stale` | Mais de 7 dias de sessões sem backup concluído | alta |
| `server_disk` | Disco do volume acima de 85% | alta |

Alerta abre uma vez por chave, atualiza enquanto a condição continua e fecha sozinho quando ela some. Cada um aparece na
Auditoria com a evidência e a ação sugerida (ex.: "Rodar `kit-vm.ps1` com o ajuste X", "Abrir BUG").

## 10. Segurança e LGPD

| Ameaça | Defesa | Teste |
|---|---|---|
| Código do beta extraído do exe | Token por instalação, revogação, limites, `installation_suspect`, código trocado a cada versão | Integração |
| Envio forjado em nome de outra instalação | Token obrigatório; `pcName` e `installationId` conferidos com o token | Integração |
| Ataque ao login | Access na frente, Argon2id, TOTP, bloqueio após 5 erros por 15 min, sessão de 8 h | Integração |
| CSRF e XSS no painel | `SameSite=Strict`, token CSRF, CSP sem `unsafe-inline`, todo dado do relatório renderizado como texto | Playwright + teste de CSP |
| Banco exposto | Só na rede `data`; sem porta publicada | Teste do compose |
| Painel sem Access por engano | A API exige sessão mesmo sem Access; Caddy nega `/api` vindo de `api.<dominio>` | Integração + teste do Caddyfile |
| Segredo no Git | `.env` ignorado; gitleaks na CI | CI |
| Dependência vulnerável | `dotnet list package --vulnerable`, `pnpm audit`, Trivy nas imagens | CI falha com alta |
| Perda de dados | Backup diário cifrado com `age`, cópia externa, restauração testada | `restore-test.ps1` |
| Dado pessoal | Redator no app e na API; nenhum IP gravado; retenção; exclusão pelo app e pelo painel | Teste que procura IP e nome de usuário no banco |

LGPD: `docs/PRIVACIDADE.md` passa a dizer que os dados ficam num servidor do desenvolvedor no Brasil, por quanto tempo, como
excluir pelo app ([11] Configurações) e como falar com o responsável. Como o destino muda, o app pede o consentimento de novo.

## 11. Operação sob demanda

O servidor só fica ligado durante uma **sessão de teste**: o desenvolvedor liga, avisa os testadores, acompanha no painel e
desliga. Roteiro completo em `server/docs/OPERACAO.md`.

| Momento | Como |
|---|---|
| Ligar uma sessão | `server/scripts/start.ps1 [-Label "beta com João"]`: abre o Docker Desktop se estiver fechado, confere o `.env`, `docker compose --profile cloudflare up -d`, aplica migrations, espera `/health/ready`, registra a sessão (`server_sessions`) e mostra as URLs do painel e da API |
| Durante a sessão | O painel mostra "sessão ativa desde ..." e os relatórios chegando; o testador vê o link do documento no fim de cada execução |
| Desligar | `stop.ps1`: backup agora (pg_dump + age, cópia externa se configurada), fecha a sessão em `server_sessions`, `docker compose down` (os volumes ficam) |
| Fora das sessões | Docker desligado. O túnel não responde e o app guarda o relatório na fila por 30 dias, com a mensagem: "O servidor de testes está desligado agora. O relatório ficou guardado e será enviado na próxima vez que você abrir o NOVAIS boost." |
| Relatórios atrasados | Chegam quando o testador abre o app com o servidor ligado; o painel marca a execução com "recebida com atraso" (diferença entre `started_at` e `received_at`) |
| Atualizar | `update.ps1`: backup → `docker compose pull` → migrations → `/health/ready` → se falhar, volta para as imagens anteriores e restaura o backup |
| Backup | Ao desligar cada sessão e por `backup-now.ps1`; retenção dos 30 últimos; restauração testada por `restore-test.ps1` |
| Logs | `logs.ps1 [serviço]`; nenhum dado pessoal em log |
| Se um dia precisar de 24 h | Mesmo compose numa VPS ou num mini PC: copiar `server/deploy`, `.env` e o último backup, `restore.sh`, trocar o destino do túnel |

Não há Docker no login, PC sempre ligado nem monitor externo: o servidor estar desligado é o estado normal.

## 12. Desenvolvimento local

- `server/scripts/dev.ps1`: sobe só o Postgres (`compose.dev.yaml`, porta 5433 local), roda `dotnet watch` na API e
  `pnpm dev` no painel com proxy para a API, e `novais-server seed-demo` com 10 mil execuções de demonstração.
- Projeto Compose de testes sempre com nome próprio (`novais-test-<id>`), derrubado ao fim.
- Nenhum teste toca o Docker de produção do usuário (projeto `novais`).

## 13. Testes e CI

| Camada | Ferramenta | Mínimo |
|---|---|---|
| Contracts | xUnit | cobertura ≥ 95% |
| API e Data (unidade) | xUnit | — |
| API e Data (integração) | `WebApplicationFactory` + Testcontainers PostgreSQL 17 | cobertura do servidor ≥ 85% |
| Projeção | Amostras `beta/samples/` + relatórios gerados pelo app | todas as seções conferidas |
| Desempenho | 10 mil execuções semeadas; `GET /api/runs` e `/api/tweaks` p95 < 300 ms no runner | teste de integração |
| Painel | Vitest + Testing Library; ESLint; `tsc --noEmit` | cobertura ≥ 80% |
| Ponta a ponta | Compose de teste + `fake-client.ps1` (relatórios reais de exemplo) + Playwright (login, visão geral, execução, ajuste, alerta) | verde |
| Acessibilidade | `@axe-core/playwright` nas telas principais | 0 violação séria |
| App | testes atuais em pt-BR e en-US | mínimos atuais |
| Segurança | gitleaks, `dotnet list package --vulnerable`, `pnpm audit`, Trivy | 0 alta |

`server.yml` roda só com mudanças em `server/**`, `src/NovaisBoost.Contracts/**` ou no próprio workflow. `ci.yml` (app) ganha
o mesmo filtro inverso, mas sempre roda quando `src/NovaisBoost.Contracts/**` muda. `server-release.yml` publica as imagens no
GHCR com a tag `server-vX.Y.Z` (as imagens não contêm segredos).

## 14. Regras de execução

Valem o `AGENTS.md` e a seção 4 do `PLANO_PARTE5.md`. Além disso:

1. Nenhuma credencial real no repositório: `.env.example` só com exemplos (`example.invalid`, `troque-isto`).
2. O agente não cria contas, não registra domínio, não muda DNS, não abre o túnel de produção, não instala serviços no
   Windows, não muda energia do PC e não sobe o projeto Compose `novais` de produção. A F67 é feita com o usuário presente.
3. Nas fases do painel, carregue as skills de front-end exigidas pelo `CLAUDE.md` do usuário antes de escrever código
   (`frontend-design`, `impeccable`, `shadcn`) e antes de fechar (`web-design-guidelines`, `webapp-testing`).
4. O app continua sem nenhuma chamada de rede sem consentimento; o redator roda no app e na API; a API não grava IP.
5. Fechamento de fase: 0 avisos; testes verdes (app em pt-BR e en-US, Contracts, servidor, painel, ponta a ponta quando
   existir); mínimos da seção 13; Core ≥ 90%; App ≥ 75%; mutação do Core ≥ 83%; PR com CI verde; merge com
   `--merge --delete-branch`.

## 15. Fases

| Ordem | Fase | Tema | Estimativa |
|---:|---|---|---|
| 1 | F58 | Fundação: decisão, `NovaisBoost.Contracts`, `server/`, Compose, CI | 1,5 semana |
| 2 | F59 | API de ingestão e segurança de entrada | 1,5 semana |
| 3 | F60 | Banco, projeção, estatísticas, retenção, CLI | 1,5 semana |
| 4 | F61 | App enviando ao servidor | 1 semana |
| 5 | F62 | Painel: base, login, visão geral, execuções, PCs | 2 semanas |
| 6 | F63 | Painel: ajustes, diagnóstico, ganho, erros, versões, auditoria, administração | 2 semanas |
| 7 | F64 | Alertas, sessões de teste, backup, túnel | 1 semana |
| 8 | F65 | Segurança, LGPD e ponta a ponta | 1 semana |
| 9 | F66 | Prontidão: documentação, imagens, desligamento do Drive | 0,5 semana |
| 10 | F67 | Entrada em produção assistida (com o usuário) | 1 dia |

### F58 — Fundação

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F58.1 | Registrar a decisão da seção 1 em `docs/DECISOES.md` | — |
| F58.2 | Criar `src/NovaisBoost.Contracts` e mover os tipos da seção 5, mantendo o namespace; redator com `replacement` por parâmetro; Core referencia Contracts | App inteiro verde sem mudar comportamento; `NovaisBoost.Contracts` compila em Linux sem `EnableWindowsTargeting` |
| F58.3 | `RunReportValidator` e `ContractVersion`, com testes; o app passa a validar antes de enfileirar | Cobertura do Contracts ≥ 95% |
| F58.4 | Estrutura `server/` da seção 4, solução, `Directory.Build.props` com analisadores como erro | `dotnet build server/NovaisBoost.Server.sln` sem avisos em Linux |
| F58.5 | `compose.yaml` (postgres, api, web, backup; perfis `cloudflare` e `tailscale`), `compose.dev.yaml`, `Caddyfile`, `.env.example` comentado | `docker compose config` sem erro; teste que falha se `.env` real for versionado |
| F58.6 | `server.yml` com filtros de pasta, build, testes, `compose config`, build das imagens, gitleaks; filtros no `ci.yml` | CI verde |
| F58.7 | `server/docs/ARQUITETURA.md` com as seções 3 e 4 | — |

### F59 — API de ingestão

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F59.1 | `GET /health` e `/health/ready` | Integração |
| F59.2 | `POST /v1/installations` e `beta_codes` (hash), token por instalação | Testes: código errado, revogado, repetição gira o token |
| F59.3 | `POST /v1/reports`: token, validador, redator, `pcName`, SHA-256, `202` | Testes: válido, inválido, duplicado, grande, sujo, sem consentimento, token de outra instalação |
| F59.4 | `POST /v1/errors` | Testes |
| F59.5 | Base coletiva: as três rotas com as regras do `backend/src/logic.js` portadas; os casos de `backend/test/worker.test.js` reescritos em C# | Paridade de resultados |
| F59.6 | `DELETE /v1/installations/me` | Teste: nada da instalação sobra |
| F59.7 | Limites, corpo máximo, `problem+json`, IP só em memória | Testes de limite; teste que procura IP no banco |
| F59.8 | OpenAPI gerado e comparado na CI; `server/docs/API.md` | CI |

### F60 — Banco e projeção

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F60.1 | Entidades e migrations da seção 6 | Migração do zero e incremental na CI |
| F60.2 | `RunReportProjector` puro + gravação na mesma transação do recebimento | Testes com `beta/samples/` e relatórios gerados pelo app |
| F60.3 | Visões materializadas e `StatsRefresher` | Testes de agregação com dados conhecidos |
| F60.4 | `RetentionJob` e `settings` | Teste |
| F60.5 | CLI `novais-server` (seção 7.4) | Testes; `seed-demo` recusa produção |
| F60.6 | Consultas do painel com paginação por cursor e o teste de desempenho com 10 mil execuções | p95 < 300 ms |

### F61 — App enviando ao servidor

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F61.1 | `ReportServerClient`: registra a instalação, guarda o token com DPAPI do usuário, envia relatório, erro e base coletiva | Testes com servidor falso |
| F61.2 | `BuiltInBeta` lê `NovaisServerUrl` e `NovaisBetaCode` (segredos `NOVAIS_SERVER_URL`, `NOVAIS_BETA_CODE`); `--beta-convite` aceita `{ "server", "code" }` | Testes |
| F61.3 | Migração das configurações: receptor do Apps Script descartado; consentimento pedido de novo para o servidor novo | Teste |
| F61.4 | Fila de 30 dias com espera crescente (1 min, 10 min, 1 h, 6 h, 24 h) e reenvio pelo Guardian quando ativo. Falha de conexão, 502, 503 ou 530 do túnel = "servidor desligado": mensagem de uma linha ao testador (seção 11), sem tom de erro | Testes de cada código |
| F61.5 | `--beta-status --testar`: `GET /health` e diz se o servidor responde | Teste |
| F61.6 | Relatório de erro e base coletiva derivam a URL do servidor; cada um com seu consentimento | Teste de "nenhuma rede sem consentimento" verde |
| F61.7 | Textos novos em pt-BR e en-US | Paridade de i18n |

### F62 — Painel: base e telas principais

Carregar antes: `frontend-design`, `impeccable`, `shadcn`. Fechar com `web-design-guidelines` e `webapp-testing`.

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F62.1 | Projeto `server/web` (React 19, Vite, TS estrito, shadcn/ui, TanStack Router, Query e Table, Recharts), cliente gerado do OpenAPI, tema claro e escuro, `server/docs/PAINEL.md` com tokens e componentes | Lint, typecheck e build verdes |
| F62.2 | Login (senha + TOTP) na API: Argon2id, bloqueio, sessão, CSRF; tela `/entrar` | Integração + Playwright |
| F62.3 | Barra de filtros global na URL | Vitest |
| F62.4 | Visão geral | Playwright com dados de demonstração |
| F62.5 | Execuções e Execução | Vitest + Playwright |
| F62.6 | PCs e PC | Vitest + Playwright |
| F62.7 | Estados de carregando, vazio e erro; acessibilidade; celular 390 px e desktop 1280 px | axe sem violação séria; revisão `web-design-guidelines` sem pendência |

### F63 — Painel: análise e administração

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F63.1 | Ajustes e Ajuste | Testes com dados conhecidos |
| F63.2 | Diagnóstico | Testes |
| F63.3 | Ganho | Testes |
| F63.4 | Erros | Testes |
| F63.5 | Versões | Testes |
| F63.6 | Auditoria (lista de achados com ação sugerida) | Testes |
| F63.7 | Administração (códigos do beta, revogar e excluir instalação, retenção, webhook, estado, registro de auditoria) | Testes; toda ação gera `audit_log` |
| F63.8 | Exportação CSV e `audit.json`; `audit.ps1` e `lab-ingest.ps1` lendo a exportação como evidência de campo | Testes dos scripts |

### F64 — Alertas e operação

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F64.1 | `AlertEvaluator` com as regras da seção 9 e `WebhookNotifier` | Teste de cada regra (abre, atualiza, fecha) |
| F64.2 | Imagem `backup` (pg_dump + age + rclone), chamada pelo `stop.ps1` e pelo `backup-now.ps1`; retenção dos 30 últimos | `restore-test.ps1` restaura e confere contagens no Compose de teste |
| F64.3 | Sessões de teste (`server_sessions`, CLI `session start/stop`) e tela de estado com a sessão ativa | Teste |
| F64.4 | Scripts `start` (abre o Docker Desktop se preciso, sobe, registra a sessão, mostra URLs), `stop` (backup, fecha a sessão, `down`), `update` (com volta automática), `logs`, `backup-now`, `dev`, todos com `-WhatIf` | Testes em PowerShell |
| F64.5 | Configuração do túnel por `.env` (Cloudflare e Tailscale) e regras do Caddy por host | Teste do Caddyfile: `/api` negado em `api.<dominio>`, `/v1` negado em `painel.<dominio>` |
| F64.6 | `server/docs/OPERACAO.md` | Revisão |

### F65 — Segurança, LGPD e ponta a ponta

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F65.1 | `server/docs/SEGURANCA.md` com a tabela da seção 10 e o checklist OWASP ASVS nível 1 | Todos os itens com teste ou justificativa |
| F65.2 | Trivy, `pnpm audit`, `dotnet list package --vulnerable` na CI | CI falha com alta |
| F65.3 | CSP e cabeçalhos de segurança no Caddy; teste de CSP | Playwright |
| F65.4 | `docs/PRIVACIDADE.md` e `docs/BETA_TESTADOR.md` com o destino novo | Teste de texto da política |
| F65.5 | Teste de ponta a ponta na CI: Compose de teste, `fake-client.ps1` envia as amostras, Playwright confere login, visão geral, execução, ajuste e um alerta aberto | Verde |
| F65.6 | Teste que procura IP, nome de usuário e `MachineName` no banco depois do ponta a ponta | Verde |

### F66 — Prontidão

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F66.1 | `server-release.yml` publica as imagens no GHCR com `server-v*` | Workflow validado com tag de teste em branch (sem publicar `latest`) |
| F66.2 | `server/docs/GO-LIVE.md` com o roteiro da F67, comando por comando | Revisão |
| F66.3 | Remover do app o cliente do Apps Script e arquivar `beta/drive-receiver` (README dizendo que foi substituído) | Testes; nenhum código morto |
| F66.4 | `docs/PROGRESSO.md` com "Parte 7 concluída em código"; `docs/PENDENCIAS_USUARIO.md` com P-13 a P-18 | — |

### F67 — Entrada em produção assistida (só com o usuário presente)

Não faz parte da execução autônoma. Roteiro em `server/docs/GO-LIVE.md`:

1. P-14 pronto: domínio na Cloudflare.
2. Cloudflare Zero Trust: criar o túnel `novais`, copiar o token para `CLOUDFLARE_TUNNEL_TOKEN` no `.env`; hostnames
   `api.<dominio>` e `painel.<dominio>` apontando para `http://caddy:80`; aplicação do Access para `painel.<dominio>` liberando
   só o e-mail do usuário.
3. `cd server/deploy`, `copy .env.example .env`, preencher; `pwsh ../scripts/start.ps1`.
4. `docker compose exec api novais-server admin create --email <seu e-mail>`; cadastrar o TOTP no celular.
5. `docker compose exec api novais-server beta-code create --label beta-1`.
6. Conferir `https://api.<dominio>/health` e entrar em `https://painel.<dominio>`.
7. `gh secret set NOVAIS_SERVER_URL --body "https://api.<dominio>"` e `gh secret set NOVAIS_BETA_CODE`.
8. Gerar o exe (`build.ps1` com as variáveis ou tag de release), `--beta-status --testar`, rodar uma simulação e ver a
   execução no painel.
9. Configurar o backup externo (`rclone config`) e rodar `restore-test.ps1`.
10. `stop.ps1`, rodar uma simulação no exe com o servidor desligado (deve aparecer a mensagem de servidor desligado), `start.ps1`,
    abrir o exe de novo e conferir no painel a execução marcada "recebida com atraso".

## 16. O que depende do usuário

| ID | O que fazer | Tempo | Destrava |
|---|---|---|---|
| P-14 | Registrar domínio e criar conta Cloudflare (ou conta Tailscale, sem custo) | 30 min a 1 dia | URL fixa, túnel, Access |
| P-16 | Opcional: webhook de alerta (Discord ou Telegram) para saber de achados sem abrir o painel | 10 min | Avisos no celular |
| P-17 | Destino do backup externo no `rclone` | 15 min | Backup fora de casa |
| P-18 | Primeiro administrador e TOTP | 5 min | Login no painel |
| P-13 | Segredos `NOVAIS_SERVER_URL` e `NOVAIS_BETA_CODE` | 5 min | Exe oficial enviando |

## 17. Riscos

| Risco | Efeito | Mitigação |
|---|---|---|
| Testador roda o app com o servidor desligado | Relatório atrasa | Fila de 30 dias, mensagem clara, marcação "recebida com atraso"; combinar as sessões com os testadores |
| Testador nunca mais abre o app | Relatório daquela execução não chega | Pedir que o teste seja feito durante a sessão; o painel mostra o que chegou |
| URL muda | Exes antigos param | Domínio próprio desde o primeiro exe |
| Dados falsos | Estatísticas poluídas | Token por instalação, revogação, limites, suspeitos |
| Atualização quebra o banco | Perda | Backup antes e volta automática |
| Mudança no relatório quebra o servidor | Envios recusados | Contracts compartilhado, `ContractVersion`, conversor, teste de ponta a ponta |
| Painel exposto | Vazamento | Access + login + TOTP + CSP + auditoria |
| Escopo do painel cresce | Atraso | Telas e regras fixadas nas seções 8 e 9; novidades entram como pendência |

## 18. Condição de pronto

1. F58 a F66 com `✅C` na P7.2; F67 roteirizada em `GO-LIVE.md`.
2. `NovaisBoost.Contracts` compartilhado pelo app e pela API, com validador e cobertura ≥ 95%.
3. `docker compose` com Postgres, API, painel e backup; `/health/ready` verde no teste de ponta a ponta.
4. API com todas as rotas da seção 7, limites, `problem+json` e OpenAPI versionado, testada com Postgres real.
5. Banco da seção 6 com projeção, reprocessamento, estatísticas e retenção.
6. App enviando relatório, erro e base coletiva ao servidor, com token por instalação, fila de 30 dias e
   `--beta-status --testar`; receptor do Drive removido.
7. Painel com as 14 telas da seção 8, login em duas camadas, acessível, responsivo e com Playwright verde.
8. Alertas da seção 9 testados; backup com restauração testada; scripts de operação.
9. Segurança e LGPD da seção 10 com testes; varreduras na CI sem achado alto.
10. Testes verdes, 0 avisos, mínimos de cobertura e mutação, CI verde, PRs mesclados, nenhum branch de trabalho sobrando;
    `docs/PROGRESSO.md` diz "Parte 7 concluída em código".
