# Progresso da Parte 7

Atualizado em 16/12/2026 · P7.0 mesclado na `main` `3ca1548` ([PR #45](https://github.com/Victor-Novais/novais-boost/pull/45), [CI verde, run 49708258879](https://github.com/Victor-Novais/novais-boost/actions/runs/49708258879)). F58 mesclada em `12a41c7` ([PR #46](https://github.com/Victor-Novais/novais-boost/pull/46), [CI app verde, run 49720492626, mutação 83,07%](https://github.com/Victor-Novais/novais-boost/actions/runs/49720492626), [CI Linux do servidor verde, run 49720492580](https://github.com/Victor-Novais/novais-boost/actions/runs/49720492580)). F59 mesclada em `cb4b355` ([PR #47](https://github.com/Victor-Novais/novais-boost/pull/47), [CI app verde, run 49732203919, mutação 83,07%](https://github.com/Victor-Novais/novais-boost/actions/runs/49732203919), [CI do servidor verde, run 49732203895](https://github.com/Victor-Novais/novais-boost/actions/runs/49732203895)). F60 mesclada em `9f8edbe` ([PR #48](https://github.com/Victor-Novais/novais-boost/pull/48), [CI do app verde, run 49748636865, mutação 83,07%](https://github.com/Victor-Novais/novais-boost/actions/runs/49748636865), [CI do servidor verde, run 49748636679](https://github.com/Victor-Novais/novais-boost/actions/runs/49748636679)). F64 mesclada em `971fb86` ([PR #52](https://github.com/Victor-Novais/novais-boost/pull/52)); [CI app + Stryker 83,07%, run 49863257337](https://github.com/Victor-Novais/novais-boost/actions/runs/49863257337) e [CI servidor, 45 unitários + 56 integrações PostgreSQL e cobertura ≥85%, run 49863257202](https://github.com/Victor-Novais/novais-boost/actions/runs/49863257202).

**Baseline de entrada F58:** 1.081 testes Core + 758 App na CI (Windows 2025, pt-BR); build Release com 0 avisos; cobertura Core/App local 92,72%/79,22%; mutação mais recente 83,04%; auditoria 7,9. Nenhum ajuste real foi executado.

**Baseline de entrada F59:** 27 Contracts + 1.081 Core + 760 App; Contracts 100% linhas / 97,36% branches; Core 92,44%, App 79,19%; 0 avisos; mutação 83,07%; auditoria 7,9. Solução do servidor passou no Linux, sem avisos; teste unitário passou. Nenhum contêiner foi iniciado.

**Concluída em código: F60 — banco, projeção, estatísticas, retenção, CLI e paginação.** O PR #48 foi mesclado em `9f8edbe`. Build Release do servidor com 0 avisos; 18 testes unitários e 46 integrações com PostgreSQL 17/Testcontainers passaram; cobertura combinada de linhas 87,54%; teste de 10 mil execuções e p95 <300 ms aprovado; imagens API, painel e backup construídas na CI. A CI do app passou em quatro combinações Windows/idioma, Core Linux, instalador e mutação do Core (83,07%). Localmente passaram 42 integrações sem Docker, 25 testes Node, configurações Compose e verificação de migration. Docker local segue desligado; nenhum contêiner foi iniciado. Baseline de entrada F61: Core 92,47%, App 79,26%, Contracts 100% linhas/97,36% branches, Stryker 83,07%, auditoria 7,9.

**F61 concluída em código.** Branch `parte7-f61`, mesclada em `aa2f6a2`; [PR #49](https://github.com/Victor-Novais/novais-boost/pull/49) com [CI verde, Stryker 83,07%, run 49761737928](https://github.com/Victor-Novais/novais-boost/actions/runs/49761737928). Inclui cliente de relatório com bearer DPAPI, convite `{ server, code }`, migração do Apps Script, fila versionada de 30 dias com backoff e retry pelo Guardian, `--beta-status --testar`, erros/base coletiva no servidor com consentimentos separados e paridade pt-BR/en-US. Release `-warnaserror` sem avisos; 27 Contracts + 1.083 Core + 773 App passaram em pt-BR e en-US; Core 92,47%, App 79,19%, auditoria 7,9. Sem chamadas de rede antes do consentimento específico; nenhum servidor, ajuste ou contêiner foi iniciado localmente.

**F62 concluída em código.** Branch `parte7-f62`, mesclada em `34af1e4`; [PR #50](https://github.com/Victor-Novais/novais-boost/pull/50), [CI do servidor verde](https://github.com/Victor-Novais/novais-boost/actions/runs/49797085689) e [CI do app verde, Stryker 83,07%](https://github.com/Victor-Novais/novais-boost/actions/runs/49797085788). O painel privado usa login Argon2id + TOTP, sessão, CSRF e auditoria; Visão geral, Execuções, detalhe/JSON redigido e PCs consultam a API real autenticada. Os 10 mil registros são fixtures exclusivas dos testes. Passaram 24 testes unitários do servidor, integração PostgreSQL/Testcontainers, teste OpenAPI, cobertura combinada acima de 85%, lint/typecheck/build, 6 Vitest (100% linhas, 94,64% branches), 5 cenários Playwright/axe e a matriz Windows/Linux, idiomas, instalador e arm64. LCP <2,5 s e interação <200 ms; smoke axe confirmou zero violações sérias/críticas em 1280/390 px. Compose, lockfile, `.env`, OpenAPI, migration, imagens e Gitleaks passaram na CI. Docker local permaneceu desligado; nenhum contêiner ou serviço de produção foi iniciado.

**Parte 7 — estado:** P7.0 ✅C · F58 ✅C · F59 ✅C · F60 ✅C · F61 ✅C · F62 ✅C · F63 ✅C · F64 ✅C · F65 🛠 em andamento · F66 Pendente · F67 Pendente (assistida).

**F63 concluída em código.** Branch `parte7-f63`, mesclada em `0084b74`; [PR #51](https://github.com/Victor-Novais/novais-boost/pull/51), [CI servidor verde, 24 unitários + 51 integrações PostgreSQL, cobertura ≥85% e p95 <300 ms](https://github.com/Victor-Novais/novais-boost/actions/runs/49823420293), [CI app verde nos quatro cenários Windows/idioma, Linux, instalador, arm64 e mutação 83,07%](https://github.com/Victor-Novais/novais-boost/actions/runs/49823420024). Ajustes, diagnóstico, ganho, erros, versões, auditoria e administração consultam rotas autenticadas e filtros globais. `audit.json` contém somente contagens agregadas e a ingestão grava evidência de campo separada de evidência de laboratório. Build Release do servidor `-warnaserror` sem avisos; lint/typecheck/build, 6 Vitest (100% linhas), 6 Playwright/axe em desktop e 390 px, detector visual sem achados, testes PowerShell e `scripts/audit.ps1` (nota 7,9) passaram. Docker local permaneceu desligado.

**F64 — baseline de entrada:** 24 testes unitários + 51 integrações PostgreSQL, cobertura do servidor ≥85%, teste com 10 mil resultados em p95 <300 ms; lint, typecheck, build, 6 Vitest e 6 cenários Playwright/axe; Stryker do Core 83,07%. Nenhum contêiner foi iniciado localmente.

**F64.1 concluída em código.** `AlertEvaluator` abre, atualiza e resolve as 11 regras; ingestões aceitas sinalizam uma fila coalescida, com avaliação na inicialização e a cada cinco minutos. `WebhookNotifier` envia só alertas novos a Discord ou Telegram por HTTPS, com destino AES-GCM, sem redirects, timeout de cinco segundos e logs sem URL ou mensagem de exceção. Três schemas inválidos em 24 horas ou limite por instalação marcam suspeita, armazenando apenas contagem/horários e expirando em sete dias. Build Release `-warnaserror` sem avisos; 42 unitários passaram; painel lint/typecheck/build, Vitest, smoke desktop/mobile axe e detector visual passaram. Integração PostgreSQL/Testcontainers ficará para a CI. Nenhum container local iniciado.

**F64.2 concluída em código.** Imagem não root usa `pg_dump`, `age` e `rclone`; cifra antes de gravar, mantém 30 arquivos locais/remotos, e a restauração exige confirmação, valida o archive e cria um backup do banco-alvo antes de substituir dados. `restore-test.ps1` usa Compose isolado, duas bases, recipient/identidade efêmeros, valida contagens e limpa volumes próprios. PowerShell parse/`-WhatIf`, `bash -n`, Compose config e `git diff --check` passaram; a execução completa roda na CI. Docker local permaneceu desligado.

**F64.3 implementada em código.** CLI `session start/stop`, sessão ativa única no PostgreSQL, auditoria das transições e estado administrativo distinguindo sessão ativa do último backup concluído. Build Release `-warnaserror` com zero avisos e 42 unitários aprovados; integrações PostgreSQL/Testcontainers acrescentadas para a CI. Docker local permanece desligado.

**F64.4 implementada em código.** Scripts start/stop/update/logs/backup-now/dev aceitam `-WhatIf`; start espera `/health/ready`, stop confirma backup cifrado antes de encerrar a sessão e executar `down`, update restaura banco e imagens anteriores se a API não ficar pronta, e dev abre API/painel com 10.000 execuções sintéticas. Build Release `-warnaserror` com zero avisos, 45 unitários e testes PowerShell passaram. Integrações PostgreSQL/Testcontainers ficam para a CI; Docker local permanece desligado.

**F64 concluída.** Branch `parte7-f64`, mesclada em `971fb86`; [PR #52](https://github.com/Victor-Novais/novais-boost/pull/52), [CI app + Stryker 83,07%, run 49863257337](https://github.com/Victor-Novais/novais-boost/actions/runs/49863257337) e [servidor, 45 unitários + 56 integrações PostgreSQL, cobertura ≥85%, Caddy, backup/restore e Gitleaks, run 49863257202](https://github.com/Victor-Novais/novais-boost/actions/runs/49863257202). `scripts/audit.ps1` registrou nota 7,9. Compose de teste executou só na CI; nenhum contêiner local ou sistema real foi usado.

**Baseline de entrada F65:** 45 testes unitários + 56 integrações PostgreSQL; cobertura do servidor ≥85%; painel com lint, typecheck, 6 Vitest (100% linhas / 94,64% branches) e Playwright/axe; matriz Windows/Linux, idiomas, instalador, arm64 e Stryker 83,07%. Nenhum contêiner local iniciado.

## P7.0 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| P7.0 | ✅C | Branch `parte7-p70`; [PR #45, merge `3ca1548`](https://github.com/Victor-Novais/novais-boost/pull/45), [CI verde](https://github.com/Victor-Novais/novais-boost/actions/runs/49708258879). Roadmap P7.2, AGENTS, pendências e decisão de repositório único registrados. |
| F58 | ✅C | Branch `parte7-f58`, [PR #46](https://github.com/Victor-Novais/novais-boost/pull/46), merge `12a41c7`; [CI app, Stryker 83,07%](https://github.com/Victor-Novais/novais-boost/actions/runs/49720492626) e [CI Linux do servidor](https://github.com/Victor-Novais/novais-boost/actions/runs/49720492580) verdes. |
| F59 | ✅C | Branch `parte7-f59`; [PR #47, merge `cb4b355`](https://github.com/Victor-Novais/novais-boost/pull/47); [CI do servidor verde](https://github.com/Victor-Novais/novais-boost/actions/runs/49732203895), [CI do app verde, Stryker 83,07%](https://github.com/Victor-Novais/novais-boost/actions/runs/49732203919). 1 teste unitário + 40 integração; 0 avisos. |
| F60 | ✅C | Branch `parte7-f60`; [PR #48, merge `9f8edbe`](https://github.com/Victor-Novais/novais-boost/pull/48). [CI app, Stryker 83,07%](https://github.com/Victor-Novais/novais-boost/actions/runs/49748636865); [CI servidor, 87,54% linhas, 18 unitários e 46 integrações PostgreSQL](https://github.com/Victor-Novais/novais-boost/actions/runs/49748636679). p95 <300 ms com 10 mil execuções aprovado. Nenhum contêiner iniciado localmente. |
| F61 | ✅C | Branch `parte7-f61`, merge `aa2f6a2`; [PR #49](https://github.com/Victor-Novais/novais-boost/pull/49), [CI verde, Stryker 83,07%](https://github.com/Victor-Novais/novais-boost/actions/runs/49761737928). Release `-warnaserror`, 27 Contracts + 1.083 Core + 773 App nos dois idiomas; Core 92,47%/App 79,19%, auditoria 7,9. |
| F62 | ✅C | Branch `parte7-f62`; [PR #50, merge `34af1e4`](https://github.com/Victor-Novais/novais-boost/pull/50). [Servidor, integração PostgreSQL e cobertura combinada >85%](https://github.com/Victor-Novais/novais-boost/actions/runs/49797085689); [CI app, Stryker 83,07%](https://github.com/Victor-Novais/novais-boost/actions/runs/49797085788). Rotas autenticadas usam dados reais; fixtures ficam em testes. |
| F63 | ✅C | Branch `parte7-f63`, merge `0084b74`; [PR #51](https://github.com/Victor-Novais/novais-boost/pull/51); [servidor: 24 unitários, 51 integrações PostgreSQL, cobertura ≥85% e p95 <300 ms](https://github.com/Victor-Novais/novais-boost/actions/runs/49823420293); [app: quatro cenários Windows/idioma, Linux, instalador, arm64 e mutação 83,07%](https://github.com/Victor-Novais/novais-boost/actions/runs/49823420024). Auditoria 7,9; nenhum contêiner local iniciado. |
| F64 | ✅C | Branch `parte7-f64`; [PR #52](https://github.com/Victor-Novais/novais-boost/pull/52); [CI app + Stryker 83,07%](https://github.com/Victor-Novais/novais-boost/actions/runs/49858855176); [servidor, 45 unitários + 56 integrações PostgreSQL, cobertura ≥85%, backup/restore e Caddy](https://github.com/Victor-Novais/novais-boost/actions/runs/49858855166). `scripts/audit.ps1`: nota 7,9. |
| F64 | ✅C | Branch `parte7-f64`, merge `971fb86`; [PR #52](https://github.com/Victor-Novais/novais-boost/pull/52); [CI app + Stryker 83,07%](https://github.com/Victor-Novais/novais-boost/actions/runs/49863257337); [servidor, 45 unitários + 56 integrações PostgreSQL, cobertura ≥85%, backup/restore e Caddy](https://github.com/Victor-Novais/novais-boost/actions/runs/49863257202). `scripts/audit.ps1`: nota 7,9. |
| F65 | 🛠 em andamento | Branch `parte7-f65`, base `971fb86`, PR #53; F65.1–F65.6 implementadas. Release sem avisos, 45 unitários, Playwright do painel, ASVS, política de privacidade e 56 integrações PostgreSQL passaram no run 49900262651. O build web falhou depois ao pedir token Docker Hub (401); Testcontainers e bases oficiais Node/Go/Alpine/PostgreSQL agora usam os repositórios ECR verificados com os mesmos digests fixados. Próxima ação: enviar a correção e validar builds/scans/CSP/backup/E2E, mutação do app e merge com CI verde. Baseline registrado acima. |

### F65 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F65.1 | ✅C local | `server/docs/SEGURANCA.md` documenta as ameaças da seção 10 e os 70 requisitos L1 do OWASP ASVS 5.0.0; `security-doc.tests.ps1` confere IDs e justificativas. Release `-warnaserror` sem avisos, 45 testes unitários e verificador documental passaram. Testes PostgreSQL ficam na CI; nenhum contêiner local foi iniciado. |
| F65.2 | ✅ local | `pnpm audit --audit-level high` e `dotnet list package --vulnerable --include-transitive --format json` não acharam vulnerabilidade HIGH/CRITICAL; parser NuGet aceita MODERATE e rejeita HIGH/CRITICAL em dependências transitivas. Trivy v0.77.0 está fixado para as três imagens na CI; essa varredura roda somente no runner. |
| F65.3 | ✅ local | Caddy aplica CSP estrita e cabeçalhos no painel, API e listener Tailscale; Playwright valida painel/API e bloqueio de script inline no Compose isolado da CI. O gráfico diário e as barras SVG evitam estilos inline. Lint, typecheck, build, Vitest e 6 Playwright locais passaram; 1 spec do Caddy é exclusivo da CI. |
| F65.4 | ✅ local | Política e guia descrevem API própria HTTPS, consentimento, camada de acesso, retenção, backups cifrados, fila, IP não persistido e exclusão; o guia remove a dependência obsoleta do receptor P-12. `privacy-policy.tests.ps1` passou localmente; CI aguardando PR. |
| F65.5 | ✅ local | `e2e.ps1` cria projeto `novais-test-e2e-*` somente na CI, com credenciais temporárias, inicia PostgreSQL/API/Caddy, usa `fake-client.ps1` para enviar dois relatórios e Playwright para autenticar e conferir visão geral, execução, ajuste e alerta aberto. O cleanup remove volumes; parser PowerShell, lint, typecheck e 6 Playwright locais passaram, com 2 specs exclusivos da CI pulados. |
| F65.6 | ✅ local | `privacy-db-scan.tests.ps1` roda depois do E2E no mesmo Compose, confirma dois relatórios persistidos e percorre colunas text/json/inet/arrays do PostgreSQL buscando IP, usuário, rótulos `MachineName`/`Username` e sentinelas incluídas pelo fake-client. Requer execução somente na CI. |

### F62 — tarefas

| ID | Estado local | Resultado / pendência |
|---|---|---|
| F62.1 | ✅C | React 19, Vite 8, TypeScript estrito, Base UI/shadcn, TanStack Router/Query/Table, Recharts, cliente OpenAPI gerado, temas e tokens em `server/docs/PAINEL.md`; lint, typecheck e build na CI. |
| F62.2 | ✅C | Login Argon2id + TOTP, bloqueio, sessão opaca, cookie seguro, CSRF, logout e auditoria. Integração Postgres/Testcontainers e Playwright passaram na CI. |
| F62.3 | ✅C | Filtros de período, versão, hardware, Windows e modo; estado ativo na URL e preservado na navegação. Vitest passou na CI. |
| F62.4 | ✅C | Visão geral escolhida pelo usuário: atividade de relatórios e envios atrasados, métricas, histórico diário e recebimento recente via `/api/overview`; LCP <2,5 s e interação <200 ms com 10 mil respostas sintéticas nos testes. |
| F62.5 | ✅C | Execuções por cursor (100 máx.), busca, ordenação, CSV dos resultados carregados, detalhe de 12 seções e JSON redigido; rotas autenticadas `/api/runs`, `/{id}` e `/{id}/raw`; integração Postgres passou na CI. |
| F62.6 | ✅C | PCs por páginas de 100, detalhe com hardware, atividade e linha do tempo filtrada por instalação; `/api/installations` e `/api/filter-options` consultam dados reais; integração Postgres passou na CI. |
| F62.7 | ✅C | Loading, vazio, erro, sessão expirada, logout, axe sem achado sério/crítico, 390 px sem overflow e tema claro/escuro; revisão `web-design-guidelines` e smoke Python axe passaram. |

### F63 — tarefas

| ID | Estado local | Resultado / pendência |
|---|---|---|
| F63.1 | ✅C | `/ajustes` e `/ajustes/:id` usam filtros globais e mostram execuções, resultados, falhas e detalhes por hardware, build do Windows e versão; consulta PostgreSQL e p95 <300 ms aprovados na CI. |
| F63.2 | ✅C | `/diagnostico` compara disparos/resolução antes e depois, persistência, novas regras e suspeitas abertas; integração PostgreSQL passou. |
| F63.3 | ✅C | `/ganho` separa GN-01, IC por hardware e resultados A/B; IC que cruza zero não é ganho comprovado; integração PostgreSQL passou. |
| F63.4 | ✅C | `/erros` agrupa assinaturas redigidas, etapa, versão e contagens de ocorrências/instalações; integração PostgreSQL passou. |
| F63.5 | ✅C | `/versoes` compara falhas e regressão entre versões no recorte; integração PostgreSQL passou. |
| F63.6 | ✅C | `/auditoria` lista achados e ações sugeridas; `audit.json` exporta só contagens abertas por tipo/gravidade; integração PostgreSQL passou. |
| F63.7 | ✅C | `/admin` administra códigos beta, revoga/exclui instalações, retenção e webhook; ações mutáveis são auditadas. Código beta só aparece uma vez; webhook HTTPS exato é cifrado e nunca devolvido; integração PostgreSQL passou. |
| F63.8 | ✅C | CSV e exportação agregada; `lab-ingest.ps1` guarda resumo/hash em `fieldEvidence`, sem tocar `labEvidence`, notas ou promoção. Testes de script, integração, cobertura e desempenho passaram na CI. |

### F64 — tarefas

| ID | Estado local | Resultado / próxima ação |
|---|---|---|
| F64.1 | ✅C | `AlertEvaluator` reconcilia as 11 regras e o `WebhookNotifier` envia apenas alertas novos; integração cobre abrir, atualizar, fechar, expiração e falha de entrega. Build `-warnaserror`, testes unitários e integração PostgreSQL passaram na CI. |
| F64.2 | ✅C | Imagem não root com dump cifrado, upload opcional, retenção local/remota em 30 e restore destrutivo com confirmação e backup prévio; Compose isolado comprovou contagens, preservação do arquivo e limpeza na CI. |
| F64.3 | ✅C | CLI `session start/stop`, sessão ativa única no PostgreSQL, auditoria das transições e painel separando a sessão atual do último backup concluído; integração PostgreSQL/Testcontainers passou na CI. |
| F64.4 | ✅C | Scripts start/stop/update/logs/backup-now/dev com `-WhatIf`; `start` espera `/health/ready`, `stop` confirma backup cifrado antes de fechar a sessão e chamar `down`, `update` restaura banco e imagens anteriores se a nova API não ficar pronta. Testes PowerShell validaram sintaxe, isolamento de `-WhatIf` e falha fechada do backup. |
| F64.5 | ✅C | Perfis Cloudflare e Tailscale validados; Caddy isola rotas, incluindo listener Funnel só para a API; teste HTTP em Compose isolado passou na CI. |
| F64.6 | ✅C | `server/docs/OPERACAO.md` documenta preparo, acesso, sessão, backup, restore, atualização e dev; links em README e arquitetura. |

### F58 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F58.1 | ✅C | Decisão da seção 1 do plano registrada em `docs/DECISOES.md` no P7.0; PR #45 e CI verde. |
| F58.2 | ✅C | `RunReport`, JSON e redator, `TweakOutcome*`, `TweakLevel`, `FormFactor`, `Severity`, três DTOs coletivos e `ErrorReport` movidos para Contracts, mantendo `NovaisBoost.Core`; redator recebe `replacement` e Core mantém `RunReportPrivacy` localizado. Contracts Release `-warnaserror` sem avisos com `EnableWindowsTargeting=false`; solução 0 avisos; 1.081 Core + 758 App passaram em pt-BR e en-US. |
| F58.3 | ✅C | `ContractVersion` acompanha o schema v1; validador de seções, consentimento, PC/GUID, enums, limites e datas compartilhado pelo app e API. Valida antes de gravar e ao ler a fila. `NovaisBoost.Contracts.Tests`: 27 aprovados, cobertura 100% linhas / 97,36% branches; solução Release `-warnaserror`, 0 avisos; 27 Contracts + 1.081 Core + 760 App passaram em pt-BR e en-US. |
| F58.4 | ✅C | Solução .NET 10 com API, Data, CLI, testes unitários/integração e Contracts; `Directory.Build.props` isolado com analisadores como erro. Build Release local e Linux na CI sem avisos; teste unitário passou. [Run 49718503947](https://github.com/Victor-Novais/novais-boost/actions/runs/49718503947). |
| F58.5 | ✅C | Compose com Postgres interno sem porta, API/Caddy, backup fail-closed opt-in e perfis Cloudflare/Tailscale; tags e digests externos fixos; `.env.example` sem credenciais reais. `compose.yaml` (todos os perfis) e `compose.dev.yaml` passaram em `docker compose config`; `check-no-env.ps1` passou. Nenhum container iniciado. |
| F58.6 | ✅C | `server.yml` compila/testa no Ubuntu, valida Compose sem iniciar serviços, rejeita `.env` rastreado, constrói API/web/backup e roda Gitleaks v3. `ci.yml` ignora `server/**` isolado e executa Contracts com mínimo de 95%. App: matriz Windows, Linux e mutation gate passaram, Stryker 83,07%. [CI app](https://github.com/Victor-Novais/novais-boost/actions/runs/49718503880) · [CI servidor](https://github.com/Victor-Novais/novais-boost/actions/runs/49718503947). |
| F58.7 | ✅C | `server/docs/ARQUITETURA.md` documenta topologia, rede, rotas, perfis, componentes e árvore planejada das seções 3 e 4; explicita que Access/WAF/DNS dependem da conta do usuário e que o Caddy interno roda na porta 8080 sem privilégios. |

### F59 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F59.1 | ✅C | `/health` retorna status e versão; `/health/ready` consulta a prontidão real do PostgreSQL e responde 503 quando o banco está indisponível. 2 testes de integração passaram; suíte server total: 1 unitário + 2 integração, Release `-warnaserror`, 0 avisos. |
| F59.2 | ✅C | `POST /v1/installations` consulta somente SHA-256 do código, emite token Base64URL de 32 bytes e persiste apenas HMAC-SHA-256 com pepper; repetição rotaciona token, código desconhecido/revogado falham com 400/403 e ausência de pepper/armazenamento retorna 503. PostgreSQL persiste códigos e instalações; os testes de integração exercitam criação, rotação e revogação. |
| F59.3 | ✅C | `POST /v1/reports`: bearer autenticado por HMAC, ID e `pcName` vinculados à instalação, `RunReportValidator`, consentimento, redator antes do armazenamento, SHA-256 dos bytes recebidos e `202 { runId, duplicate }`. Cobertura de integração: sucesso, repetição, schema inválido, >1 MiB, dados pessoais, consentimento ausente, token/ID divergentes, PC divergente, bearer inválido e revogado. Persistência PostgreSQL transacional mantém relatório, projeção e chave idempotente. |
| F59.4 | ✅C | `POST /v1/errors` usa token bearer ativo, valida tamanho/data/stack do DTO compartilhado, redige novamente mensagens e stack (incluindo o nome do PC associado) e grava somente JSON redigido; sucesso `202`, armazenamento indisponível `503`. 5 testes de integração cobrem sanitização, bearer ausente/revogado, schema inválido e armazenamento indisponível. Total: 1 unitário + 21 integração, Release `-warnaserror`, 0 avisos. |
| F59.5 | ✅C | `POST /v1/community/results`, `GET /v1/community/evidence` e `/v1/community/summary`; validação de campos/faixas, IDs únicos, IC normal 95%, corte N≥3, contagem `Worse`, prova N≥30/IC positivo/sem piora, classes CPU/GPU amplas e cache público de 5 min. 9 testes de integração (30 na solução), 25 testes Worker via `npm test`, 0 avisos. `.github/workflows/server.yml` inclui `backend/**` e roda a suíte Node; resultados coletivos são persistidos no PostgreSQL. |
| F59.6 | ✅C | `DELETE /v1/installations/me` exige instalação ativa, remove instalação/relatórios/erros/projeções/resultados coletivos, invalida token, registra ação genérica de auditoria sem ID e responde `204`; repetição é idempotente. 4 testes de integração cobrem exclusão completa, preservação de outra instalação, bearer ausente/revogado e store indisponível. PostgreSQL aplica a exclusão em cascata numa transação. |
| F59.7 | ✅C | Middleware rejeita corpo >1 MiB antes do bind, padroniza JSON inválido/oversized/rate limit como `problem+json`, aplica 10/h por IP em instalações, 30/min por GUID de instalação e 300/h por IP nos três envios. Usa metadata das rotas para não liberar quota por variações de URL; usa somente `CF-Connecting-IP` em RAM; inválido/ausente cai na partição compartilhada; nenhum IP é entregue aos stores. Testes de boundary (1 MiB/1 MiB+1), cadência, variantes de rota, 429/Retry-After, malformed JSON e ausência de IP nos objetos persistidos. Total: 1 unitário + 40 integração, 0 avisos. |
| F59.8 | ✅C | OpenAPI 3.1 gerado no build para `server/docs/openapi.json`; bearer e contratos de pedido/resposta anotados nas nove rotas. A CI compara o JSON versionado; `server/docs/API.md`, README, CHANGELOG e decisão F59.8 atualizados. PR #47 mesclado; CI do servidor verde no run 49732203895. |

### F60 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F60.1 | ✅C | 16 tabelas; três migrations aplicadas do zero e incrementais em PostgreSQL 17 na [CI](https://github.com/Victor-Novais/novais-boost/actions/runs/49748636679); `dotnet-ef migrations has-pending-model-changes` sem diferenças. |
| F60.2 | ✅C | `RunReportProjector` puro e persistência transacional do JSON redigido, projeção, instalação e hash idempotente; integração confere amostra, duplicata, redação e exclusão em cascata. |
| F60.3 | ✅C | Quatro MVs com índice único e refresh concorrente na inicialização e a cada 5 min; integração confere agregados conhecidos. |
| F60.4 | ✅C | `retention_months=12` por padrão, faixa 1–120; job na inicialização e a cada 24 h registra contagens genéricas sem ID da instalação. |
| F60.5 | ✅C | CLI cobre admin, TOTP, código beta, reprocessamento, retenção, auditoria e `seed-demo` bloqueado em Production; cobertura incluída nos 18 testes unitários e 46 de integração da CI. |
| F60.6 | ✅C | Cursor opaco versionado, keyset por `started_at/id`, filtros e máximo de 100 itens; teste de 10 mil execuções passou com p95 <300 ms na [CI](https://github.com/Victor-Novais/novais-boost/actions/runs/49748636679). |

### F61 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F61.1 | ✅C | `ReportServerClient` cadastra a instalação após consentimento, envia `RunReport` redigido em `POST /v1/reports` com bearer e reutiliza token DPAPI CurrentUser. Testes cobrem registro, redação, token e ausência de rede sem consentimento. |
| F61.2 | ✅C | `BuiltInBeta` lê `NovaisServerUrl`/`NovaisBetaCode`; release recebe `NOVAIS_SERVER_URL`/`NOVAIS_BETA_CODE`; convite estrito `{ "server", "code" }`. |
| F61.3 | ✅C | Remove `script.google.com`/`script.googleusercontent.com`, substitui pelo servidor embutido e invalida consentimentos antigos de beta, erros e base coletiva antes das ofertas. |
| F61.4 | ✅C | Envelope v2 com migração do schema 1, retenção de 30 dias e backoff de 1 min/10 min/1 h/6 h/24 h. Guardian agenda retry a cada minuto quando ativo; falha de conexão, 502, 503 e 530 mostra mensagem neutra de uma linha. Testes cobrem cada estado e a sequência/cap. |
| F61.5 | ✅C | `--beta-status --testar` consulta só `GET /health`; o status padrão continua sem rede. Três testes cobrem online, indisponível e padrão sem transporte. |
| F61.6 | ✅C | Erros e base coletiva derivam `Beta.Endpoint`, usam bearer e exigem seus próprios consentimentos. Redação de erros e rotas coletivas foram verificadas com handlers falsos; exclusão usa `DELETE /v1/installations/me`. |
| F61.7 | ✅C | Mensagens pt-BR/en-US atualizadas; revisão inglesa regenerada para 1.954 chaves e teste de paridade passou. README, changelog, manuais e privacidade atualizados. [PR #49](https://github.com/Victor-Novais/novais-boost/pull/49) · [CI verde](https://github.com/Victor-Novais/novais-boost/actions/runs/49761737928). |

---

# Progresso da Parte 6

Atualizado em 07/12/2026 · P6.0 mesclado na `main` `dc98099` (PR #33; CI run 47692454049 verde). F51 mesclada em `c81d5a1` (PR #34; CI run 47700917953 verde, mutação 83,02%). F52 mesclada em `f290a72` (PR #35; CI run 47713303884 verde, Stryker 83,04%). F53 mesclada em `ff6780c` (PR #36; [CI verde, Stryker 83,04%](https://github.com/Victor-Novais/novais-boost/actions/runs/47721751287)). F54 mesclada em `b90a4a3` (PR #37; [CI verde, Stryker 83,04%](https://github.com/Victor-Novais/novais-boost/actions/runs/47745254913)). F55 mesclada em `f1ac611` (PR #38; [CI verde, Stryker 83,04%](https://github.com/Victor-Novais/novais-boost/actions/runs/47760086914)). F56 mesclada em `f392726` (PR #39; [CI verde, Stryker 83,04%](https://github.com/Victor-Novais/novais-boost/actions/runs/47766496784)). F57 na PR #40; [CI verde, Stryker 83,04%](https://github.com/Victor-Novais/novais-boost/pull/40/checks). A CI pós-merge da `main` após F56 também passou ([run 47768258914](https://github.com/Victor-Novais/novais-boost/actions/runs/47768258914)).

**Baseline de entrada:** 1.712 testes; cobertura Core 92,5% / App 78,3%; mutação 83,25%; 162 métricas, 105 regras, 74 ajustes e
16 reparos. `--otimizar` já grava JSON com antes, depois e resultado por ajuste. Nenhum ajuste real foi executado nesta máquina.

P6.0 registrou F51–F57 na P6.2, incluiu P-12/P-13 e iniciou a trilha. Implantar o Apps Script, autorizar o Google, gerar
código real do beta e enviar convites são ações do usuário; o código e o kit serão preparados e testados localmente.

**Baseline F55:** 1.098 Core + 731 App; cobertura Core/App 92,72%/78,98%; mutação 83,04% (CI run 47745254913); 0 avisos; auditoria 7,9; 162 métricas, 105 regras, 74 ajustes e 16 reparos. Nenhum ajuste real foi executado nesta máquina.

**Fechamento F56:** 1.099 Core + 752 App; cobertura local Core 92,75% pt-BR / 92,66% en-US e App 79,16% em ambos; Stryker 83,04% (CI da PR #39, run 47766496784); 0 avisos; auditoria 7,9. A PR #39 e a CI pós-merge passaram. Nenhum ajuste real foi executado nesta máquina.

**Fechamento F57:** 1.071 Core + 752 App por idioma; cobertura Core 92,62% pt-BR / 92,65% en-US e App 79,16% em ambos; Release `-warnaserror` com 0 avisos; mutação 83,04%; `scripts/audit.ps1` com nota 7,9. PR #40 e todos os checks estão verdes. Nenhum ajuste real foi executado.

**Parte 6 concluída em código.** P-12 (implantar e autorizar o Apps Script) e P-13 (gerar código e enviar convites) continuam pendentes para o usuário; P-01 e demais validações externas também não foram executadas.

**Parte 6 — estado:** P6.0 ✅C · F51 ✅C · F52 ✅C · F53 ✅C · F54 ✅C · F55 ✅C · F56 ✅C · F57 ✅C. F57.1–F57.4 concluídas em código; P-12/P-13 aguardam ação do usuário.

## F51–F57 — tarefas

| Fase | Estado | Próxima ação |
|---|---|---|
| P6.0 | ✅C | PR #33 mesclado; CI run 47692454049 verde. |
| F51 | ✅C | [PR #34, merge `c81d5a1`](https://github.com/Victor-Novais/novais-boost/pull/34) · [CI verde, mutação 83,02%](https://github.com/Victor-Novais/novais-boost/actions/runs/47700917953) — 1.059 Core + 681 App; cobertura 92,53% / 78,50%; 0 avisos; auditoria 7,9. |
| F52 | ✅C | `parte6-f52`; [PR #35, merge `f290a72`](https://github.com/Victor-Novais/novais-boost/pull/35), [CI verde, Stryker 83,04%](https://github.com/Victor-Novais/novais-boost/actions/runs/47713303884). Baseline: 1.059 Core + 681 App; cobertura 92,53%/78,50%. Resultado: 1.068 Core + 689 App; 92,69%/79,02%; 0 avisos; auditoria 7,9. |
| F53 | ✅C | `parte6-f53`, base `f290a72`; F53.1 `358efab`, F53.2 `e12ff9b`, F53.3 `cf6ec09`, F53.4 `d6bd8aa`, registro `c8eae9e`. [PR #36, merge `ff6780c`](https://github.com/Victor-Novais/novais-boost/pull/36); [CI verde e Stryker 83,04%](https://github.com/Victor-Novais/novais-boost/actions/runs/47721751287). Antes: 1.068 Core + 689 App; 92,69%/79,02%. Depois: 1.098 Core + 707 App; 92,77%/78,88%; 0 avisos; auditoria 7,9. |
| F54 | ✅C | Branch `parte6-f54`, base `ff6780c`; [PR #37 mesclado em `b90a4a3`](https://github.com/Victor-Novais/novais-boost/pull/37), [CI verde e Stryker 83,04%](https://github.com/Victor-Novais/novais-boost/actions/runs/47745254913). Antes: 1.098 Core + 707 App; cobertura 92,71%/78,88%. Depois: 1.098 Core + 731 App pt-BR/en-US; cobertura 92,72%/78,98%; 0 avisos; auditoria 7,9. F54.1–F54.4 concluídas; 94 testes focados passaram. Nenhum ajuste real nesta máquina. |
| F55 | ✅C | Branch `parte6-f55`, base `main` `b90a4a3`; [PR #38, merge `f1ac611`](https://github.com/Victor-Novais/novais-boost/pull/38), [CI verde, Stryker 83,04%](https://github.com/Victor-Novais/novais-boost/actions/runs/47760086914). Antes: 1.098 Core + 731 App; cobertura 92,72%/78,98%; mutação 83,04%. Depois local: 1.099 Core + 750 App em pt-BR/en-US; cobertura 92,63%/79,16%; 0 avisos; auditoria 7,9. F55.1–F55.6 concluídas; 9 testes do receptor, 8 do cliente de relatório, 3 de exclusão, 10 da fila e 24 testes `npm test` aprovados. O Worker alternativo usa `BETA_CODE`, armazena relatórios em D1 e exclui por ID; nada foi implantado. |
| F56 | ✅C | Branch `parte6-f56`; [PR #39, merge `f392726`](https://github.com/Victor-Novais/novais-boost/pull/39), [CI verde, Stryker 83,04%](https://github.com/Victor-Novais/novais-boost/actions/runs/47766496784), CI pós-merge [run 47768258914](https://github.com/Victor-Novais/novais-boost/actions/runs/47768258914). Antes: 1.099 Core + 752 App; 92,75%/92,66% Core e 79,16% App. Depois: mesmos números; build sem avisos; auditoria 7,9. Ingestão beta parcial P-03 mantém dados minimizados e separação das evidências. |
| F57 | ✅C | [PR #40](https://github.com/Victor-Novais/novais-boost/pull/40), [CI verde, Stryker 83,04%](https://github.com/Victor-Novais/novais-boost/pull/40/checks). 1.071 Core + 752 App por idioma; cobertura 92,62%/92,65% Core e 79,16% App; 0 avisos; auditoria 7,9. “Parte 6 concluída em código”; P-12/P-13 seguem com o usuário. |

### F51 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F51.1 | ✅C | `TweakOutcomeStatus` (6 estados) e `TweakOutcomeReason` (7 motivos) em `NovaisBoost.Core`; 13 testes focados passaram. |
| F51.2 | ✅C | `ApplyWithOutcome` captura valor anterior, esperado e lido por ação; divergência fica `verified: false`, falha de leitura fica `Unreadable`. 2 testes novos; TweakEngine: 255 testes passaram. |
| F51.3 | ✅C | `TweakPlanSelector` e relatórios JSON agora guardam os ajustes excluídos com motivo tipado; inclui anti-cheat, hardware, Windows, nível, evidência, escolha do usuário e leitura. `docs/REVISAO_EN.md` regenerado. Suíte completa: 1.056 Core + 679 App passaram; Release com `-warnaserror`. |
| F51.4 | ✅C | Menu usa `TweakOutcome` nas aplicações em lote. `--otimizar` grava schema 2 com resultado tipado por ajuste; o leitor aceita JSON da Parte 5 sem versão como schema 1 e rejeita versões futuras. Testes de compatibilidade e fluxo; suíte completa: 1.056 Core + 681 App, Release sem avisos. |
| F51.5 | ✅C | `TweakOutcomeCoverage` calcula percentual por IDs únicos, trata falha como resultado conhecido e marca execução incompleta com IDs faltantes. Testes para ausência, falha e plano vazio. Suíte completa: 1.059 Core + 681 App, Release sem avisos. |

### F52 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F52.1 | ✅C | `RunReport` e DTOs tipados no Core representam as 12 seções; schema versionado, ordem serializada conferida e snapshot JSON validado. 1 teste focado passou com Release `-warnaserror`. |
| F52.2 | ✅C | `RunReportRenderer` gera Markdown e HTML dos mesmos dados, com rótulos pt-BR/en-US; HTML usa documento/estilos compartilhados de `DiagnosticHtml`, inline e sem script externo. Snapshots nos dois idiomas e teste de escape passaram; 15 testes focados (incluindo `DiagnosticHtml`) passaram em Release `-warnaserror`. |
| F52.3 | ✅C | `RunReportPrivacyRedactor` clona e percorre recursivamente todas as strings; remove caminhos de usuário, nomes de usuário/computador explícitos e informados, serial, MAC, IPv4/IPv6 e e-mail. Teste contaminado distribui identificadores pelas 12 seções. 20 testes focados (relatório, idiomas e HTML diagnóstico) passaram em Release `-warnaserror`. |
| F52.4 | ✅C | JSON/Markdown/HTML integrados a `--otimizar`, aplicação/revisão do menu (inclusive assistente), reparos e prova A/B; simulações e cancelamentos deixam resultado explícito por ajuste. Os caminhos compartilhados preservam `asInvoker` e usam `%LOCALAPPDATA%` se a ACL do ProgramData impedir a gravação. Testes com fakes cobrem os formatos, privacidade, prévia sem escrita, reparos e A/B; build Release `-warnaserror` sem avisos; 11 Core e 55 App focados aprovados. Decisão registrada em `docs/DECISOES.md`. |
| F52.5 | ✅C | Após uma aplicação concluída ou prova A/B, a opinião é opcional: nota de 1 a 5, comentário até 500 caracteres Unicode ou Enter para pular. A redação de privacidade também se aplica à opinião; cancelamentos/simulações não pedem avaliação. `--json` continua não interativo. Testes validam pulo, faixa, truncamento e persistência. Suítes completas pt-BR/en-US: 1.066 Core + 689 App aprovados em cada idioma. |
| F52.6 | ✅C | A GUI salva o relatório após aplicar, coleta opinião no diálogo e mostra botão acessível para abrir o HTML. Teste confirma nome acessível e comando de abertura. Build Release `-warnaserror`: 0 avisos; testes completos pt-BR/en-US: 1.068 Core + 689 App; auditoria 7,9, cobertura local 92,69%/79,02%. CI do PR #35 aprovada, Stryker 83,04%. |

**Baseline F52:** 1.059 Core + 681 App; cobertura 92,53% / 78,50%; mutação 83,02% (run 47700917953); 0 avisos; auditoria 7,9. Nenhum ajuste real foi executado.

### F53 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F53.1 | ✅C | Nome digitado no primeiro uso interativo do terminal e na primeira abertura da GUI; validação Unicode de 3–40 letras/números/espaços/hífens, sugestão localizada, persistência no `settings.json` quando a GUI está elevada. 1.082 Core + 696 App passaram em pt-BR; Core passou em en-US; `docs/REVISAO_EN.md` regenerado. |
| F53.2 | ✅C | `BetaInstallationIdentity` gera GUID aleatório persistido em `settings.json` para perfis independentes; CLI interativo e GUI elevada chamam o helper sem ler hardware e sem rede. 1.085 Core + 696 App passaram em pt-BR e en-US. |
| F53.3 | ✅C | Convite estrito com `endpoint` HTTPS e `code`; importação não ativa envio, consentimento mostra destino/categorias, pode ser revogado em [11] Configurações e fica ligado ao destino mostrado. Gate fail-closed com teste de zero chamadas sem consentimento; 1.098 Core + 704 App passaram em pt-BR e en-US. Atualizados manuais e privacidade. |
| F53.4 | ✅C | Configurações renomeia o PC sem trocar o ID; pedido de exclusão exige confirmação e envia somente ação/ID/código por POST ao endpoint exibido, sem seguir redirecionamentos. Handler falso comprova payload/destino e zero chamadas em recusa ou ID ausente. Suítes completas pt-BR/en-US: 1.098 Core + 707 App; build Release `-warnaserror`: 0 avisos; cobertura local 92,77%/78,88%; auditoria 7,9. |

**Baseline F53:** 1.068 Core + 689 App; cobertura 92,69%/79,02%; mutação 83,04%; 0 avisos; auditoria 7,9. Nenhum ajuste real foi executado.

**F53.1 concluída:** `PcNamePolicy` valida letras Unicode, números, espaços e hífens entre 3 e 40 caracteres; o CLI pergunta no primeiro uso interativo e grava o nome escolhido, sem consultar `MachineName`. A GUI mostra o mesmo pedido na primeira abertura; sem elevação mantém o valor na sessão de leitura e informa como persistir.

**F53.2 concluída:** `BetaInstallationIdentity` cria um GUID aleatório independente para cada `settings.json`, reutiliza o ID existente e valida o formato. O CLI interativo e a GUI elevada o criam localmente; nenhum ID é enviado.

**F53.3 concluída:** convite limitado a endpoint HTTPS e código separado; trocar o convite limpa a autorização. A tela mostra o endpoint e as categorias, e o usuário pode recusar na importação, ativar depois em Configurações ou revogar. `BetaConsentGate` não executa transporte sem autorização correspondente.

**Fechamento F53:** PR #36 mesclado na `main` em `ff6780c`; CI run 47721751287 verde e Stryker 83,04%.

### F54 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F54.1 | ✅C | `--teste-aplicacao` identifica Hyper-V/Windows Sandbox, VMware e VirtualBox pela assinatura WMI fabricante/modelo; WMI falhando recusa por segurança. A checagem acontece antes de identidade, elevação, serviços ou alterações; sem `--confirmar` fica em prévia. Testes de 5 assinaturas, 6 falsos positivos/incompletos, conflito de comando e fluxos físico/VM; build Release `-warnaserror`: 0 avisos; 14 testes focados passaram. |
| F54.2 | ✅C | `--teste-aplicacao --confirmar` passa pela elevação e executa três níveis cumulativos e cada ajuste individual. Reutiliza `TweakEngine` para backup/ponto de restauração, escrita, leitura, reversão e comparação; bloqueia um backup pré-existente e para se a comparação detectar diferença. Fakes percorrem as 74 definições dos catálogos estático, dinâmico e Radeon e validam a ordem backup → aplicação → leitura → reversão → comparação. Integração com registro falso prova que o estado inicial volta. Build Release `-warnaserror`: 0 avisos; 18 testes focados passaram. |
| F54.3 | ✅C | Cada execução grava JSON, Markdown e HTML localmente. Cada formato traz as 12 seções padrão e a tabela especial por escopo/ajuste, resultado, backup, leitura e reversão limpa, com totais. O redator de privacidade sanitiza nomes/erros e o `RunReport` incluído. Testes validam arquivos, seções, escape HTML e dados contaminados com usuário, PC, serial, MAC, IP, e-mail e caminho; build Release `-warnaserror`: 0 avisos; 20 testes focados passaram. |
| F54.4 | ✅C | `kit-vm.ps1` exige uma VM que o app também reconhece, inclui `--teste-aplicacao --confirmar --json` e arquiva os três relatórios com SHA-256. `lab-ingest.ps1` confere hashes, 12 seções e resultado/reversão por ajuste antes de contar a parte VM de A11/A13; P-01 e os três PCs físicos continuam pendentes. Auditoria e testes do fluxo `-WhatIf`; 94 testes focados passaram. Nenhuma VM real foi alterada. |

**Baseline F54:** 1.098 Core + 707 App; cobertura Core/App 92,71%/78,88%; mutação 83,04% (CI run 47721751287); build Release com 0 avisos; auditoria 7,9. Nenhum ajuste real foi executado.

**F54.1 concluída:** detector conservador usa apenas fabricante/modelo de `Win32_ComputerSystem`; HypervisorPresent sozinho não aprova uma VM. Se o WMI falhar ou não reconhecer Hyper-V/Windows Sandbox, VMware ou VirtualBox, o comando recusa sem elevação ou escrita. A prévia permanece sem alterações.

**F54.2 concluída:** após `--confirmar`, o comando eleva e testa os níveis seguro, competitivo e extremo, além de cada uma das definições individuais. Cada teste captura o estado inicial, aplica pelo `TweakEngine` (backup exportado e ponto de restauração antes da escrita), confirma por leitura, reverte o conjunto e compara o estado final. Um backup ativo prévio interrompe o teste para não reverter alterações anteriores; uma diferença após a reversão também interrompe os testes seguintes. Testes com fakes percorrem as 74 definições incluídas pelos três catálogos; uma integração com registro falso verifica que nenhuma escrita permanece.

**F54.3 concluída:** cada execução salva um único pacote JSON, Markdown e HTML autocontido com o `RunReport` de 12 seções e a tabela da aplicação completa. A tabela mostra resultado, backup, leitura verificada e reversão limpa por tentativa, com totais. O redator de privacidade cobre o `RunReport` e nomes/erros da tabela; esta execução não envia dados pela rede. Testes de formatos, escape e dados contaminados passaram.

**F54.4 concluída:** `kit-vm.ps1` executa o comando confirmado no convidado descartável, confere todas as linhas e as 12 seções e copia JSON/Markdown/HTML com hashes para `lab/vm/`. `lab-ingest.ps1` valida conteúdo e hashes e conta os resultados limpos de VM separadamente; o critério completo P-01 só aceita um resultado após as outras validações. A auditoria separa a parcela VM de A11/A13 e mantém explícitos os três PCs físicos pendentes. 94 testes de script passaram com `-WhatIf`; nenhum ajuste real foi executado.

**Validação local F54:** 1.098 Core + 731 App passaram em pt-BR e en-US; cobertura Core/App 92,72%/78,98%; `dotnet build -warnaserror` sem avisos; auditoria 7,9. Os 94 testes de `LabIngestScriptTests`/`VmKitScriptTests` passaram com fixtures e `-WhatIf`, inclusive rejeição de relatório com hash alterado. Nenhum ajuste real foi executado nesta máquina.

**Fechamento F54:** [PR #37 mesclado em `b90a4a3`](https://github.com/Victor-Novais/novais-boost/pull/37), [CI verde, Stryker 83,04%](https://github.com/Victor-Novais/novais-boost/actions/runs/47745254913). Os gates Windows 2022/2025 em pt-BR/en-US, Core Linux, backend, installer e ARM64 passaram. Nenhum teste real de aplicação foi executado em VM; P-01 continua pendente.

### F55 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F55.1 | ✅C | `beta/drive-receiver/Code.gs` valida código, até 256 KiB, esquema v1, consentimento, identificadores e cota de 20 envios por instalação/dia. Cria/reaproveita pasta, documento por PC (nome + 6 caracteres), `dados/<ID>` com JSON bruto e planilha com 23 colunas; limpa contadores de dias anteriores e evita campos de identificação proibidos. 6 testes Node com mocks Drive/Docs/Sheets passaram; `cd backend && npm test` passou (17 testes, incluindo o receptor). |
| F55.2 | ✅C | `beta/drive-receiver/README.md` tem o roteiro P-12 de propriedades, autorização via `authorizeReceiver`, implantação como app da Web e URL privada; P-13 gera código com RNG criptográfico e cria convite local com endpoint/código fictícios no exemplo. Atualizados os passos P-12/P-13 em `docs/PENDENCIAS_USUARIO.md`; nenhum endpoint ou código real foi criado. 7 testes do receptor e 18 testes `cd backend && npm test` passaram. |
| F55.3 | ✅C | `BetaReportClient` exige `BetaConsentGate`, aplica o redator de privacidade antes do POST, usa apenas nome escolhido/ID de instalação, timeout de 15 s e nenhum cabeçalho identificador. Segue só o redirect HTTPS de `script.google.com` para `script.googleusercontent.com`, sem reenviar corpo; valida link retornado de Google Docs. Logs não incluem URL, código nem relatório. 6 testes com transporte falso cobrem consentimento negado, relatório contaminado, resposta, redirect permitido/bloqueado e erro JSON. Textos pt-BR/en-US e `docs/REVISAO_EN.md` atualizados. |
| F55.4 | ✅C | Fila local em `%ProgramData%\NOVAIS boost\beta\fila`, só com relatórios redigidos e consentimento ativo. Relatórios ficam por até 7 dias; na próxima abertura interativa cada payload exato exige confirmação individual, com destino visível e envio em segundo plano. CLI e GUI usam a mesma fila; falha de rede/5xx preserva o item e sucesso o remove. 10 testes cobrem redação, integração ao salvamento, consentimento, expiração, JSON inválido, atualização da opinião, rede offline/5xx, sucesso, recusa e envio sem bloquear a tela. |
| F55.5 | ✅C | Apps Script aceita a requisição estrita `action: delete`, valida código e GUID, move `dados/<ID>` e documento do PC para a Lixeira, remove linhas desse ID no índice e limpa a cota diária; outros IDs e a planilha compartilhada permanecem. Cliente só confirma sucesso após JSON `{ok:true,deleted:true}`. 2 testes do receptor e 3 do cliente cobrem exclusão isolada, validação, consentimento do usuário e resposta de erro. |
| F55.6 | ✅C | Worker `/v1/beta-report` usa `env.BETA_CODE`, valida envelope/schema v1, consentimento, IDs, campos proibidos e corpo de até 256 KiB; D1 guarda o JSON do relatório sem convite/IP e limita a 20 envios por instalação/dia UTC. Ação `delete` remove por ID. A aplicação recebe erros conhecidos em respostas HTTP não 2xx. 4 testes novos do Worker cobrem gravação, validação, cota e exclusão. Implantação e revisão de retenção seguem P-07. |

**Fechamento F55:** PR #38 mesclado na `main` em `f1ac611`; CI run 47760086914 verde, Stryker 83,04%. Nenhum receptor foi implantado.

### F56 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F56.1 | ✅C | A planilha ganha a aba `Ajustes` com cabeçalhos fixos e uma linha por ajuste incluído, excluído ou com resultado. Valores ausentes aparecem como `unknown`, erro técnico vira apenas `error`, e a exclusão por ID limpa as duas abas. `cd backend && npm test`: 25 testes passaram, incluindo gravação, cabeçalhos e exclusão com mocks. CI #39 verde. |
| F56.2 | ✅C | `scripts/beta-analise.ps1` lê os CSVs `Execuções`/`Ajustes` ou JSONs brutos em `dados/` e gera `docs/BETA.md`: falhas, “já estava”, GN-01 descritivo por classe ampla e IDs explicitamente sinalizados como falso positivo. O relatório não inclui nome/ID do PC nem comentário. Três JSONs fictícios em `beta/samples` exercitam as classes; `scripts/tests/beta-analise.tests.ps1` passou com CSV, JSON, privacidade e `-WhatIf`. CI #39 verde. |
| F56.3 | ✅C | Falhas do mesmo tweak em ≥2 IDs de instalação geram o próximo `BUG-xx` do plano apenas em `docs/BETA.md`. O teste confere dois IDs, uma instalação repetida em duas execuções e um único PC sem BUG. Não cria issue nem altera catálogo. CI #39 verde. |

| F56.4 | ✅C | `lab-ingest.ps1 -BetaReportsRoot` aceita apenas RunReport completo em modo apply, com consentimento, IDs correspondentes, leitura verificada em cada tweak e A/B válido (≥3 rodadas, GN-01 finito e IC 95% ordenado). Registra hash e métricas resumidas em `betaP03Evidence`, sem ID de instalação, nome do PC, comentário ou pasta de origem; mantém P-03 do kit completo separado e não promove ajustes. `scripts/tests/lab-ingest-beta.tests.ps1` passou para aceitação, consentimento, simulação, rodadas, IC, leitura, campo pessoal e `-ValidateOnly`. CI #39 verde. |

**Fechamento F56:** PR #39 mesclada em `f392726`; CI da PR e CI pós-merge verdes. Nenhum receptor foi implantado e nenhum ajuste real foi executado.

### F57 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F57.1 | ✅C | `docs/BETA_TESTADOR.md` orienta distribuição privada com hash verificável, ponto de restauração, comandos somente leitura, nome escolhido, convite/consentimento, confirmação de cada JSON, local de relatórios/fila, reversão e exclusão. README e checklist de lançamento apontam para o guia. |
| F57.2 | ✅C | `docs/PRIVACIDADE.md` tem seção explícita “Programa beta” com consentimento por destino e envio, campos incluídos/excluídos, pseudonimização, HTTPS, fila de sete dias, exclusão e destino. `PrivacyPolicyTests` verifica as palavras-chave da seção; teste focado passou. |
| F57.3 | ✅C | `data/audit.json` verifica relatório de 12 seções, consentimento sem transporte, redação de relatório sujo, aplicação dos níveis/74 ajustes com fakes, recusa de host físico e palavras-chave da política. `scripts/audit.ps1` passou e gerou nota média 7,9; P-01 continua pendente nas áreas A11/A13. |
| F57.4 | ✅C | PR #40 e CI verde, Stryker 83,04%. `docs/PROGRESSO.md` declara “Parte 6 concluída em código”; `docs/PENDENCIAS_USUARIO.md` mantém P-12/P-13 com passo a passo para implantação do Apps Script, autorização, código do beta e convites privados. |

**Próxima ação:** P-12 e P-13 dependem do usuário; nenhuma implantação, autorização, credencial, publicação ou convite foi feita nesta fase.
---

# Progresso da Parte 5

Atualizado em 05/12/2026 · Branch `main` · F50 mesclada em `96f4961` (PR #29), F49 em `3e30baf` (PR #28), F48 em `1ee7d95` (PR #27), F47 em `122618e` (PR #26), F46 em `6350146` (PR #25), F45 em `4885bff` (PR #24), F44 em `4b3c504` (PR #23), F43 em `d0e4a1e` (PR #22), F42 em `6763e40` (PR #21), F41 em `3ee2866` (PR #20).

**Baseline F43 na main `d0e4a1e`:** build Release sem avisos; 1.442 testes (936 Core + 506 App), aprovados em pt-BR e en-US; cobertura local 92,67% Core / 79,43% App; mutação CI 84,09% (run 47541029398; F43 também mediu 83,50% local em 1.555 mutantes); 141 métricas (123 `native`, 15 `bridge`, 3 `declared`); 70 regras; 15 reparos; 74 ajustes (69 com fonte oficial, 0 `measured`); baseline de textos fixos vazio e 1.543 chaves iguais. A auditoria F43 marca 7,8.
Budgets lidos vs. `main` `6763e40`: doctor 1,39 s / 3 s; diagnóstico p95 6,40 s / 15 s; pacote 45,10 MiB / limite 49,60 MiB. `--monitor` por 25 s mediu 0,971% de CPU / limite 1%. O processo Guardian real não foi iniciado por poder alterar energia/prioridade se um jogo abrir; memória do Guardian e abertura do menu ficam para a VM P-01. Teste do monitor real/display em máquina de laboratório fica em P-03. A auditoria segue em 7,8; revisão humana do inglês P-10 pendente.
O Stryker da F42 mediu 84,09% no run 47541029398. O workflow atualizou a evidência, mas o GitHub bloqueou a criação automática do PR; `docs/audit-evidence.json` está incluído no PR da fase.
As pendências externas P-01 a P-11 estão em `docs/PENDENCIAS_USUARIO.md`.

**Estado em F44.5 (fechamento local):** 150 métricas (131 `native`, 15 `bridge`, 4 `declared`), 71 regras, 16 reparos, 74 ajustes, 1.586 chaves pt-BR/en-US e baseline de textos fixos vazio. F44.4 acrescenta SY-25 a SY-28 e registra uma pista de CPU/I/O por pico de frametime, limitada a coocorrência temporal. F44.5 usa a hora do arquivo de backup como aproximação, sugere apenas o grupo mais recente da mesma categoria, mostra a ressalva de causalidade e exige revisão simulada e confirmação explícita. Release build: 0 avisos; 956 Core + 522 App passaram em pt-BR e en-US; cobertura local 92,69% / 78,90%; auditoria gerada em `docs/AUDITORIA.md`, média 7,8. Stryker local: 83,72% em 1.654 mutantes (incluindo F44.4/F44.5). Nenhum ajuste/evento real foi executado. ⛔ P-03: validar fontes e associações em bancada; P-01: medir Guardian/menu em VM.

CI da F44: PR #23 mesclado em `4b3c504`. Todos os checks passaram; o Stryker hospedado mediu 83,72% em 1.654 mutantes (run 47572240049, 10m24s). O timeout do gate foi ajustado para 30 min após a primeira execução atingir o limite original de 15 min.

**Baseline F45 na `main` `4b3c504`:** Release sem avisos; 956 testes Core + 522 App aprovados em pt-BR e en-US; cobertura local 92,69% / 78,90%; Stryker 83,72%; 150 métricas (131 `native`, 15 `bridge`, 4 `declared`); 71 regras; 16 reparos; 74 ajustes (69 com fonte oficial, 0 `measured`); baseline de textos fixos vazio e 1.586 chaves iguais; auditoria 7,8. Budgets F38 após F44: doctor máximo 1,55 s / limite 3 s, diagnóstico p95 7,10 s / limite 15 s e pacote 45,14 MiB / limite 49,17 MiB. Smoke F28 aprovou 131/150 métricas nativas. P-01 e P-03 continuam sem validação de laboratório.

Budgets F38 com exe publicado isolado: `--doctor` máximo 1,55 s / limite 3 s; diagnóstico p95 7,10 s / limite 15 s; pacote 45,14 MiB / limite 49,17 MiB. Smoke F28 passou: níveis e classificação consistentes; 131/150 métricas native. Monitor e Guardian ficam sem medida neste modo; P-01 cobre a sessão e memória do Guardian.

**Fechamento F45.5:** 156 métricas (137 `native`, 15 `bridge`, 4 `declared`); 991 Core + 544 App passaram em pt-BR/en-US; build Release sem avisos; cobertura local 92,95% Core / 78,08% App. Budgets F38: doctor 1,48 s / 3 s, diagnóstico p95 6,83 s / 15 s e pacote 45,18 / 49,61 MiB. Auditoria: nota média 7,7 e 1.535 testes; A26 segue pendente até F47 (156/162 métricas e 137/140 `native`). Stryker da CI: 83,76% (run 47586107438); PR #24 mesclado em `4885bff`. EN-01 mede apenas jogo catalogado com PresentMon iniciado pelo monitor e descarga positiva da bateria; A/B exclui aquecimento e exige pelo menos duas amostras válidas. O modo CLI não mede CPU do monitor nem memória do Guardian; P-01 cobre Guardian/menu e P-03 valida em hardware real.

**Baseline F46 na `main` `4885bff`:** Release `-warnaserror` sem avisos; 991 Core + 544 App aprovados localmente em pt-BR e en-US; cobertura Core 92,95% / App 78,08%; Stryker CI 83,76%; 156 métricas (137/15/4), 76 regras, 16 reparos, 74 ajustes (69 com fonte, 0 `measured`), 1.637 chaves e zero textos fixos. Auditoria 7,7. Budgets F38: doctor 1,48 s / 3 s, diagnóstico p95 6,83 s / 15 s e pacote comprimido 45,18 MiB / 49,61 MiB. P-01 e P-03 seguem sem validação física.

**Baseline F47 na `main` `6350146`:** build Release `-warnaserror` sem avisos; 1.004 Core + 578 App = 1.582 testes aprovados em pt-BR e en-US; cobertura local 92,58% / 78,24%; Stryker 83,64% no gate final do PR #25; 159 métricas (140 `native`, 15 `bridge`, 4 `declared`), 79 regras, 16 reparos, 74 ajustes (69 com fonte oficial), zero textos fixos e 1.688 chaves. Auditoria média 7,8. ⛔ P-01, P-03 e demais pendências físicas continuam em `docs/PENDENCIAS_USUARIO.md`.

**Atualização F47.1–F47.3:** GN-01 calcula a média geométrica por rodada de FPS médio, 1% low e latência PC invertida, com bootstrap pareado de 10.000 reamostragens e IC 95%. GN-02 calcula o CV amostral dos índices; acima de 3%, orienta repetir. GN-03 consulta o resumo coletivo só após opt-in, compara a classe ampla de fabricantes e publica 1% low como `Estimated` apenas com N≥30 e limite inferior do IC positivo; não se apresenta como resultado deste PC. Testes sintéticos e de cliente falso passaram; build Release `-warnaserror` sem avisos. Catálogo: 162 métricas (143 `native`, 15 `bridge`, 4 `declared`), 1.016 Core + 580 App no estado local.

**Fechamento F47:** relatório “Problemas encontrados” compartilhado em terminal, GUI, HTML e JSON, ordenado pela penalidade diagnóstica e com ação e situação de medição. GN-01/GN-02 integram o A/B e o histórico local; percentuais e IC somem quando o índice cruza zero ou está instável. O guardião textual cobre README, manuais, GUI e as mensagens pt-BR/en-US; a alegação fixa de resultados comunitários foi substituída por regra condicionada a N≥30 e IC. Nenhuma medição real foi inventada. Release `-warnaserror` sem avisos; 1.025 Core + 581 App passaram em pt-BR e en-US; cobertura local 92,46% / 78,30%; 162 métricas (143/15/4). Auditoria 7,8; P-03 para validação GN-01 em hardware. Próxima ação: F48.1.

**Baseline F48 na `main` `122618e`:** Release `-warnaserror` sem avisos; 1.031 Core + 581 App = 1.612 testes aprovados em pt-BR e en-US; cobertura local 92,55% / 78,30%; Stryker CI 83,25% (run 47610374920); 162 métricas (143 `native`, 15 `bridge`, 4 `declared`), 79 regras, 16 reparos, 74 ajustes (69 com fonte oficial, 0 `measured`), 1.713 chaves iguais e baseline de textos fixos vazio; auditoria 7,8. Não há diretório `lab/` nem evidência P-xx no workspace.

### F48 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F48.1 | ✅C | `scripts/kit-vm.ps1` combina build reprodutível, vm-smoke, vm-test, vm-matrix e vm-damage; valida fingerprint real, snapshot, elevação e `ShouldProcess`; `-WhatIf` aceita fingerprint falso somente para testar o plano. Registra resultado preliminar e mantém os checkpoints de queda de energia como validação manual P-01. `vm-damage.ps1` agora exporta BCD, chaves, serviços e TCP antes de alterar; não desliga pagefile nem Defender. Três testes do kit passam sem executar ações reais. |
| F48.2 | ✅C | `scripts/kit-lab.ps1` verifica os 8 cenários e grupos pedidos, guarda saída `--laboratorio --json`, coleta `--monitor` antes/depois e oferece abrir LatencyMon/CapFrameX já instalados. A/B segue pelo fluxo interativo protegido do app; saída `lab/<máquina>/<data>/resultado.json` fica `pending-user-validation` até anexar N, IC e rodadas piores. `-WhatIf` cobre ferramentas ausentes e não inicia processos. |
| F48.3 | ✅C | `scripts/kit-jogos.ps1` detecta executáveis da matriz em raízes informadas, exige conta Windows de teste dedicada sem snapshot ativo, salva bytes dos arquivos, aplica só o preset daquele jogo pelo fluxo normal, mede com o jogo aberto manualmente, reverte em `finally` e compara SHA-256. O aviso “NUNCA use a conta principal” é obrigatório; falso jogo testado em `-WhatIf`. P-09 permanece pendente de autorização externa. |
| F48.4 | ✅C | `scripts/LabEvidence.psm1` e `scripts/lab-ingest.ps1` validam schema/kit/status, integridade, N≥3, IC 95%, zero rodadas piores e fonte preservada; mantêm histórico, preservam mutação e fazem backup antes de promover. Quatro testes exercitam resultado bom, ruim, JSON corrompido e histórico de duas máquinas em diretório temporário. |
| F48.5 | ✅C | `scripts/audit.ps1` lê o índice de ingestão e o JSON em `lab/`, confere caminho dentro da raiz, SHA-256 e validador comum antes de pontuar. Os critérios P-01/P-03/P-09 seguem pendentes sem resultado válido; teste injeta arquivo falso que declara `validated` e comprova rejeição. |
| F48.6 | ✅C | `docs/RELEASE_3.0.md` descreve segredo de assinatura → build/manifestos → validação winget → draft somente após decisões externas. `backend/DEPLOY.md` separa testes locais do provisionamento/deploy P-07. Wrangler 4.171.0 ficou travado com lockfile; CI roda `npm ci`, `npm test` e só confere versão, sem login, banco remoto ou deploy. |

**Fechamento F48:** `dotnet build NovaisBoost.slnx -c Release -warnaserror` passou com 0 avisos; Core 1.031/1.031 (92,55%) e App 595/595 (78,30%) passaram em pt-BR e en-US. Os 11 testes do Worker passaram; 15 testes focados de kits/ingestão/auditoria passaram. A CI Windows 2025/en-US expôs um timeout falso ao despachar a leitura SMBIOS pelo pool compartilhado; ela agora usa thread dedicada e conserva o limite de 1 s e o fallback. A suíte completa passou novamente nos dois idiomas. O branch ignora `backend/node_modules`. PR #27 foi mesclada em `1ee7d95`; [CI verde e Stryker 83,25% (run 47618559271)](https://github.com/Victor-Novais/novais-boost/actions/runs/47618559271). `lab/` não contém evidência externa; P-01/P-03/P-09 seguem `⛔`.

**F49 — tarefas**

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F49.1 | ✅C | Critérios da seção 8 incluídos; auditoria conta 105 regras, testa os IDs, 14 telas embutidas, paridade de 1.713 chaves/placeholders e 162 métricas com estado/fonte. A fixture executável atribui 4/5 casos por processo/rede (80%); SH-01 permanece `declared` até P-03. |
| F49.2 | ✅C | `docs/AUDITORIA.md` regenerado pela auditoria completa: média 7,9; cobertura local 92,46%/78,30%; 1.627 testes; dois critérios em 9,5. Apêndice B recalculado com o estado e os 18 critérios P-03/11 P-01 atuais. |
| F49.3 | ✅C | Checklist da v3.0 adicionado a `docs/LANCAMENTO.md`; todos P-xx permanecem marcados como pendentes e não houve tag, publicação ou deploy. |
| F49.4 | ✅C | `docs/PENDENCIAS_USUARIO.md` reordenado por critérios destravados e atualizado com os comandos F48. Fechamento da Parte 5 registrado após concluir o código da F50. |

Baseline de entrada F49 na `main` `1ee7d95`: Release sem avisos; 1.031 Core + 595 App; cobertura local 92,55%/78,30%; Stryker 83,25%; 162 métricas (143/15/4), 79 regras, 16 reparos, 74 ajustes (69 com fonte, 0 `measured`), 1.713 chaves e zero textos fixos. `lab/` ausente.

**Fechamento F49:** PR #28 mesclada em `3e30baf`; [CI verde, Stryker 83,25% (1.752 mutantes)](https://github.com/Victor-Novais/novais-boost/actions/runs/47622662885). Release `-warnaserror` com 0 avisos; 1.032 Core + 595 App (1.627) aprovados em pt-BR e en-US; cobertura local 92,46%/78,30%. Auditoria Quick e completa passaram; média 7,9; 105 regras, 162 métricas (143/15/4), 0 textos fixos e 1.713 chaves iguais. A CI inicial detectou uma espera curta no teste de polling OBS sob carga; a espera foi ampliada para 10 s e as matrizes completas passaram. As pendências P-xx permanecem externas; `lab/` não existe.

**F50 — tarefas**

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F50.1 | ✅C | `pwsh -NoProfile -File scripts/lab-ingest.ps1 -ValidateOnly`: 0 resultados aceitos/rejeitados; nenhum arquivo foi alterado. Não existe `lab/`; a auditoria F50 mantém P-01/P-03/P-09 como pendentes. |
| F50.2 | ✅C | Retira o ajuste dos níveis (`individualOnly=true`) quando qualquer classe válida tiver `worseRounds > 0`, mesmo que outro resultado do mesmo ajuste seja positivo; registra SHA-256 + tweak ID em `docs/DECISOES.md`, com backup e troca atômica. 88 casos de ingestão passaram, incluindo 80 variações inválidas de schema, piora em qualquer classe, deduplicação e `-WhatIf`. |
| F50.3 | ⛔ P-03 | Não há execução de laboratório para identificar falso positivo de diagnóstico e criar fixture. |
| F50.4 | ⛔ P-01 | Portão V ainda depende de VM descartável e snapshot; não promover status sem evidência. |

Fechamento local da F50: Release `-warnaserror`, 0 avisos; 1.032 Core + 679 App = 1.711 testes aprovados em pt-BR e en-US; cobertura local 92,50% / 78,30%; 162 métricas (143/15/4), 105 regras, 16 reparos, baseline de textos fixos vazio e 1.713 chaves iguais. Auditoria completa: média 7,9, duas áreas em 9,5. F50.1 e F50.2 concluídas; F50.3 permanece ⛔ P-03 e F50.4 ⛔ P-01 até haver evidência externa. Não existe `lab/`; nenhum tweak real foi executado. **Parte 5 concluída em código.**

### F41 — tarefas e baseline

Partida na `main` `1314996`: build com 0 avisos; 1.361 testes (902 Core + 459 App); Core 92,29%, App 77,1% e mutação
81,91%; 136 métricas (119 native, 15 bridge, 2 declared); 68 regras; 15 reparos; 73 ajustes (57 com fonte, 0 measured);
778 textos fixos.

| ID | Estado | Observação |
|---|---|---|
| F41.1 | ✅C | BUG-22: GUI e terminal compartilham `WindowsSupport.Level`; Aplicar e Reverter são desabilitados no Windows 10 e o motivo fica visível. 6 testes de política passaram; build Release com `-warnaserror`, 0 avisos. |
| F41.2 | ✅C | BUG-23: fakes de reboot, USB/registro e operações de arquivo; os quatro testes passaram localmente junto com 902 Core + 465 App. O job `core-linux` agora os executa no Ubuntu. |
| F41.3 | ✅C | BUG-24: `Program.Run` recebe idioma injetável, aplica durante o comando e restaura o estado do chamador. As suítes completas passaram forçando pt-BR (902 Core + 466 App) e en-US (902 + 466); inicializador temporário removido. |
| F41.4 | ✅C | BUG-25: cinco alvos F30–F32 incluídos no Stryker. Mutação hospedada de 84,28% com gate de 83%. [Execução](https://github.com/Victor-Novais/novais-boost/actions/runs/47508965219). |
| F41.5 | ✅C | A22: 11 dos 16 ajustes receberam fonte oficial; os cinco sem confirmação do valor são experimentais e `individualOnly`. `game-mode` escreve só `AutoGameModeEnabled`; `RemoteRegistry` saiu; serviços Xbox desativados voltam a `Manual`. Auditoria: 30/30 ajustes selecionáveis por nível com fonte. |
| F41.6 | ⛔ permissão do repositório | Stryker passou com 84,28% e publicou a evidência em `automation/mutation-evidence` (`e90d1c7`). A política do repositório recusou `createPullRequest` para o token do workflow. [Mutação](https://github.com/Victor-Novais/novais-boost/actions/runs/47508965219). |

No commit `51295e1`, 921 testes Core e 502 App passaram em cada idioma, sem avisos no build Release. A cobertura local
ficou em 92,34% no Core e 80,20% na App na execução final da auditoria. A CI passou nos seis jobs. A cobertura Core / App foi 92,36% / 78,02% no
Windows 2022 e 92,32% / 77,91% no Windows 2025. O Core atingiu 92,28% no Linux.
[Execução da CI](https://github.com/Victor-Novais/novais-boost/actions/runs/47510591187).

Nas cinco execuções de leitura após BUG-30, `--doctor` levou até 1,292 s (limite 3 s) e `--diagnostico` levou
até 6,066 s (p95 com cinco amostras, limite 15 s). O monitor registrou `GP-14` no CSV deste PC.
Após BUG-31, `scripts/perf-budget.ps1` confirmou os limites de leitura com os pacotes `win-x64` da fase e de `1314996`.
O máximo de `--doctor` foi 1,35 s, o p95 do diagnóstico foi 6,16 s e o executável ficou em 45,05 MiB (limite de 49,54 MiB).
O monitor consumiu 0,245% da capacidade total da CPU em uma janela de 25 s. Os limites do Guardian, a abertura do menu
e a validação em máquinas do laboratório continuam pendentes.

## Parte 5 — fases

| Fase | Estado | Branch | PR / CI | Observação |
|---|---|---|---|---|
| Plano | ✅C | `parte5-plano-doc` | [PR #18](https://github.com/Victor-Novais/novais-boost/pull/18) | Plano e prompt adicionados; CI verde, merge em `c141cc3`. |
| F41 | ✅C (evidência pendente) | `parte5-f41` | [PR #20](https://github.com/Victor-Novais/novais-boost/pull/20), merge `3ee2866` | CI verde. 921 Core + 502 App aprovados em pt-BR e en-US. Stryker 84,28%. A política do repositório bloqueia o PR automático da evidência. |
| F42 | ✅C | `parte5-f42` | [PR #21](https://github.com/Victor-Novais/novais-boost/pull/21), merge `6763e40` | CI verde. 1.426 testes; 0 textos fixos; 1.499 chaves; mutação 84,09%. P-10 continua com revisão humana; política de Actions ainda bloqueia o PR automático da evidência. |
| F43 | ✅C | `parte5-f43` | [PR #22](https://github.com/Victor-Novais/novais-boost/pull/22), CI verde | F43.1–F43.5: 141 métricas (123/15/3), 70 regras, ajuste individual `display.refresh_max`, guia VRR oficial e ordenação por penalidade. 936 Core + 506 App passaram nos dois idiomas; build sem avisos; cobertura local 92,67% / 79,43%; Stryker local 83,50%. Smoke F28 corrigido para 141 métricas. ⛔ P-01: memória do Guardian/menu em VM; P-03: display real; P-10: revisão humana. |
| F44 | ✅C | `parte5-f44` | [PR #23](https://github.com/Victor-Novais/novais-boost/pull/23), merge `4b3c504` | F44.1–F44.5 implementadas; catálogo 150 métricas, 71 regras, 16 reparos; 956 Core + 522 App nos dois idiomas, Release sem avisos, cobertura 92,69%/78,90%. Stryker local e CI 83,72% (1.654 mutantes). ⛔ P-01: budgets Guardian/menu; P-03: validar fontes e associações em bancada. Nenhum tweak real foi executado. |
| F45 | ✅C | `parte5-f45` | [PR #24](https://github.com/Victor-Novais/novais-boost/pull/24), merge `4885bff`, [CI verde](https://github.com/Victor-Novais/novais-boost/actions/runs/47586107438) | F45.1–F45.5 implementadas; 156 métricas (137/15/4), 991 Core + 544 App nos dois idiomas; build 0 avisos; cobertura 92,95%/78,08%; Stryker 83,76%; auditoria 7,7. ⛔ P-03: validar CPU, WLAN, áudio, bateria e FPS/W; P-09: validar jogos autorizados. |
| F46 | ✅C (evidência P-xx pendente) | `parte5-f46` | [PR #25, merge `6350146`](https://github.com/Victor-Novais/novais-boost/pull/25) · [CI verde, mutação 83,64%](https://github.com/Victor-Novais/novais-boost/actions/runs/47598327932) | 1.004 Core + 578 App passaram nos dois idiomas (1.582 por idioma); Release sem avisos; cobertura 92,58%/78,24%; 159 métricas (140/15/4); 79 regras; auditoria 7,8. ST-01–03, três regras específicas com testes positivos/negativos, A/B local com relatório JSON e opt-in OBS só leitura. ⛔ P-01: Guardian/menu e monitor com OBS em sessão Windows; P-03: validar encoder/OBS/A-B em bancada; congestionamento exige saída controlada/autorizada. Nenhuma transmissão foi iniciada.
| F47 | ✅C (P-03 para comprovação em hardware) | `parte5-f47` | [PR #26](https://github.com/Victor-Novais/novais-boost/pull/26), [CI verde, Stryker 83,25%](https://github.com/Victor-Novais/novais-boost/actions/runs/47610374920) | GN-01–03, relatório unificado e guardião textual concluídos. Testes adicionais cobrem fallback de classes desconhecidas, `null`, IC positivo degenerado e proveniência do GN-03. 1.031 Core + 581 App passaram nos dois idiomas; Release sem avisos; cobertura local 92,55%/78,30%; 162 métricas (143/15/4); auditoria 7,8. Próxima ação: F48.1 após merge. ⛔ P-03: validar GN-01 em hardware com latência PresentMon disponível.
| F48 | ✅C (evidência P-01/P-03/P-09 pendente) | `parte5-f48` | [PR #27, merge `1ee7d95`](https://github.com/Victor-Novais/novais-boost/pull/27) · [CI verde, Stryker 83,25%](https://github.com/Victor-Novais/novais-boost/actions/runs/47618559271) | Três kits de validação seguros, ingestão e auditoria de evidência, guias de release/deploy; 1.031 Core + 595 App, 0 avisos. P-01/P-03/P-09 e `lab/` continuam pendentes. |
| F49 | ✅C (P-xx externo pendente) | `parte5-f49` | [PR #28, merge `3e30baf`](https://github.com/Victor-Novais/novais-boost/pull/28) · [CI verde, Stryker 83,25%](https://github.com/Victor-Novais/novais-boost/actions/runs/47622662885) | Auditoria Parte 5, checklist v3.0 e pendências reordenadas; 1.627 testes, 0 avisos, cobertura local 92,46%/78,30%; nota 7,9. |
| F50 | ⛔ P-01/P-03/P-09 (código concluído) | `main` | [PR #29, merge `96f4961`](https://github.com/Victor-Novais/novais-boost/pull/29) · [CI verde da PR, Stryker 83,25% (1.752 mutantes)](https://github.com/Victor-Novais/novais-boost/actions/runs/47628589914) · [CI verde na main](https://github.com/Victor-Novais/novais-boost/actions/runs/47629379893) | F50.1/F50.2 concluídas. Ingestão valida ausência de evidência; uma piora em qualquer classe retira o ajuste dos níveis, sem promoção concorrente, com decisão idempotente, backup e escrita atômica. 88 testes focados; auditoria média 7,9. F50.3/P-03 e F50.4/P-01 aguardam validação externa. |

### F43 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F43.1 | ✅C | DS-01–DS-05; `--metricas` lista 141 métricas. `f28-smoke.ps1` atualizado e aprovado localmente com 123/141 native. VRR ativo fica declarado até haver fonte de leitura integrada. |
| F43.2 | ✅C | Taxa máxima, VRR compatível, HDMI, Composed Flip e coocorrência MPO/frametime; testes de disparo/não disparo. MPO não penaliza a nota nem afirma causa. |
| F43.3 | ✅C | `display.refresh_max` individual; backup antes da alteração, confirmação após mudar a tela e rollback automático em 15 s. Testes com fake, inclusive recusa, confirmação e reversão interrompida. |
| F43.4 | ✅C | `--explicar display.vrr` documenta passos e fontes oficiais NVIDIA/AMD/Intel em terminal e JSON; guia validado em pt-BR e en-US, sem alegar estado ativo no jogo. |
| F43.5 | ✅C | `refresh-rate` no topo quando a taxa atual fica abaixo do máximo reportado; restante ordenado por `Finding.Penalty`. Testes cobrem prioridade e ordem decrescente. A App aceita rótulos `netsh` no idioma do Windows e localiza o estado do Guardian. |

### F44 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F44.1 | ✅C | Fonte oficial verificada e registrada; SH-01 `declared`; teste com picos PresentMon impede atribuição causal sem ETW confiável. |
| F44.2 | ✅C | SH-02 informa bytes/idade no monitor; o reparo 16 move pastas convencionais para backup dentro de `LocalAppData`, com restauração testada, bloqueio de junctions e preservação de caches recriados. 24 Core + 37 App focados passaram; build 0 avisos; smoke 124/143; SH-02 `Active` em monitor real somente leitura. Nenhuma alteração nos caches reais. P-03: validar caminhos de fabricante na bancada. |
| F44.3 | ✅ código | HW-01 a HW-03 usam WHEA, Display 4101, dumps gerais e WATCHDOG em dimensões distintas; Application Error 1000 / Hang 1002 são associados a jogos por executável em 30 dias. Regras e fixtures passam; somente WATCHDOG/4101 disparam TDR. P-03: validar em logs de VM. |
| F44.4 | ✅C | SY-25–27 leem timer, suporte declarado MSI, CPMinCores AC/DC e EcoQoS consultável; SY-28 amostra CPU/I/O por processo com polling limitado a 250 ms e associa cada pico acima do limiar na janela ±0,5 s. Processo sem atividade positiva fica indisponível. Testes cobrem valores ausentes, janela, ordenação e warmup. Fonte MSI não afirma modo ativo; P-03 valida em jogos/hardware. |
| F44.5 | ✅C | `CrashAfterAdjustment` sugere apenas se há snapshot ativo completo, ID conhecido e crash de jogo posterior ao mtime do backup; escolhe a cauda contígua da categoria mais recente. CLI, JSON, menu e tela embutida mostram a ressalva; o menu simula, pede confirmação e usa `RevertLatest` com o plano revisado. Testes usam eventos/histórico falsos; P-03 valida logs históricos em VM. |

### F45 — baseline e tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| Baseline | ✅ | `main` `4b3c504`: 0 avisos; 956 Core + 522 App em pt-BR/en-US; cobertura 92,69%/78,90%; Stryker 83,72%; 150 métricas, 71 regras, 16 reparos, 74 ajustes, 1.586 chaves. |
| F45.1 | ✅ | CP-21: eventos CSwitch levam PID/nome da thread que entrou; distribuição sobre CPU Sets/topologia só é calculada para modelo X3D de CCD assimétrico ou CPU híbrida reconhecidos. Fixture AMD 2-CCD (90% no maior L3) e Intel (E/P) passa; alerta exige ≥100 trocas e >5% fora. ⛔ P-03/P-09: confirmar a associação em hardware/jogos reais. |
| F45.2 | ✅ | CP-22 soma intervalos CSwitch completos por thread de executável conhecido e divide pela duração da captura; só avisa acima de 90% de um processador lógico. Exibe a thread mais ocupada e declara que ETW não identifica a thread principal lógica. Fixtures cobrem >90%, exatamente 90%, processos desconhecidos e intervalos parciais. |
| F45.3 | ✅ | NW-11/NW-12: UPnP só consulta `StaticPortMappingCollection.Count`; STUN público exige consentimento e a telemetria omite endpoint; WLAN ETW conta somente o evento local 14041 na captura de 20 s com processo de jogo conhecido. Fixtures IPv4/IPv6 STUN, transação inválida, coocorrência, filtros e indisponibilidade passaram; fake da sessão ETW confirma provedor, máscara, evento e descarte de eventos alheios sem iniciar ETW real. Sem classificação de NAT ou alegação causal; ⛔ P-03/P-09: validar em redes, drivers e jogos reais. |
| F45.4 | ✅ | AU-01 lê `GetMixFormat` e períodos padrão/exclusivo de renderização e captura sem inicializar fluxo. Testes com fake validam ambos os endpoints e falha isolada; a regra de taxa diferente é informativa apenas com software de streaming catalogado ativo e não chama a diferença de latência. 155 métricas (136/15/4); build `-warnaserror` sem avisos. ⛔ P-03: confirmar formatos e períodos em endpoints reais. |
| F45.5 | ✅ | EN-01: o monitor inicia sessão PresentMon isolada somente para jogo catalogado e calcula FPS/W com FPS positivo e descarga de bateria; não encerra sessões de terceiros. A/B amostra a bateria durante a captura, exclui aquecimento e publica a razão apenas com duas ou mais leituras positivas e consistentes. Rede elétrica, carga, leitura ausente/ruim ou sessão sem PresentMon ficam indisponíveis. CLI, HTML e testes cobrem a coluna; 156 métricas (137/15/4). ⛔ P-03: validar descarga e FPS/W em notebook real. |

### F46 — baseline e tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| Baseline | ✅ | `main` `4885bff`: Release sem avisos; 991 Core + 544 App passaram em pt-BR e en-US; cobertura 92,95%/78,08%; mutação CI 83,76%; 156 métricas (137/15/4), 76 regras, 16 reparos, 74 ajustes, 1.637 chaves e zero textos fixos. |
| F46.1 | ✅ | ST-01 no catálogo e monitor: NVML específico, PDH VideoEncode e fakes dos adaptadores NVML/ADLX/PDH. ADLX `GPUUsage` genérico não vira uso de encoder. 157 métricas (138/15/4); build `-warnaserror` sem avisos; 3 Core + 3 App focados passaram. ⛔ P-03: validar nomes/valores dos engines em hardware. |
| F46.2 | ✅ | ST-02 usa obs-websocket v5 somente após `--monitor --obs`, conecta exclusivamente a `127.0.0.1`, solicita somente `GetStats` e guarda senha com DPAPI CurrentUser via `--obs-configurar`. O servidor falso cobre challenge, resposta, contadores e saída sem segredo; a saída OBS permanece agregada entre encoder/rede. 158 métricas (139/15/4); 3 Core + 6 App focados passaram; Release sem avisos. ⛔ P-01: medir custo OBS; P-03: confirmar contadores em gravação local. |
| F46.3 | ✅ | ST-03: `--obs-custo <game-id>` alterna a ordem de OBS parado e gravação local em cada par, descarta 10 s e analisa 30 s por captura. Usa `BenchmarkSession` para FPS, 1% low, p99 e IC 95% bootstrap; somente o custo medido do 1% low vira ST-03, com qualidade `Measured`. Salva relatório JSON e não inicia transmissão. 159 métricas (140/15/4); 3 Core + 5 App focados passaram. ⛔ P-03: repetir com gravação local em hardware. |
| F46.4 | ✅ | `encoder-saturated`: ≥95% por 3 amostras no mesmo engine; `stream-output-congestion`: aumento de quadros pulados e congestionamento ≥5% em stream ativo; `stream-shared-gpu-priority`: OBS/jogo com atividade no mesmo LUID e jogo em prioridade normal ou inferior. Testes positivos e negativos, processo só é lido. A API agregada `GetStats` não é rotulada como rede. ⛔ P-03: confirmar com OBS/encoder e saída de transmissão autorizada. |
| F46.5 | ✅ | Perfil Jogos & Streaming lista ST-01, ST-02 e ST-03, suas fontes, opt-in e limites, em pt-BR/en-US; testes de tela conferem os três textos. O relatório não promete ganho sem medição. |

### F47 — tarefas

| ID | Estado | Resultado / próxima ação |
|---|---|---|
| F47.1 | ✅ | GN-01: média geométrica por rodada de FPS médio, 1% low e latência recíproca; bootstrap 95% pareado com 10.000 reamostragens. Sete testes Core focados, 34 testes App relacionados e build Release sem avisos. |
| F47.2 | ✅ | GN-02: CV amostral dos índices de rodada; o limiar é estrito (>3%), com tolerância de ponto flutuante de 1e-9 no limite. Instabilidade orienta repetir; testes em 3% exatos, acima do limiar e publicação medida passaram. |
| F47.3 | ✅ | GN-03: resumo `/v1/summary` opt-in por classe ampla, amostra do ajuste N≥30, limite inferior do IC positivo; relatório assume `Estimated` e identifica explicitamente que não foi medido neste PC. Core com base falsa, cliente App e Worker testados. 162 métricas (143/15/4). |
| F47.4 | ✅ | `ProblemsFound` compartilhado por terminal, GUI, HTML e JSON; ordenação por custo diagnóstico, ação e ganho apenas quando medido, estável e comprovado. GN-01/GN-02 presentes no A/B terminal e HTML; relatórios escondem percentual/IC sem comprovação ou em instabilidade. |
| F47.5 | ✅ | Teste com controle positivo reprova alegação numérica não qualificada e varre README, manuais, strings pt-BR/en-US e textos literais da GUI. Resultados locais e estimativas coletivas qualificadas são permitidos. README não contém amostra comunitária fixa. |

## Parte 4 — fases concluídas em código

| Fase | Estado | Branch | Commits | CI | Pendências ⛔ |
|---|---|---|---|---|---|
| F34 | ✅C | `parte4-f34` | 13 | [47101209739](https://github.com/Victor-Novais/novais-boost/actions/runs/47101209739) | Portão V (P-01) |
| F35 | ✅C | `parte4-f35` | 14 | verde (47104738016) | Portão V (P-01), jogo real e CapFrameX (P-03) |
| F36 | ✅C | `parte4-f36` | `1bcd6db` | [CI verde](https://github.com/Victor-Novais/novais-boost/actions/runs/47179397182): App 70,06% / 70,14% | P-01..P-11; P-03 e portão V pendentes |
| F26 | ✅C | `parte4-f26` | `6e74ceb` | [CI verde](https://github.com/Victor-Novais/novais-boost/actions/runs/47179371001): App 70,10% / 70,03% | P-01/P-03/P-09 e execução A/B real pendentes |
| F38 | ✅C | `parte4-f38` | `3f694e8` | [CI verde](https://github.com/Victor-Novais/novais-boost/actions/runs/47179427371): App 70,02% / 70,18% | Medir monitor/Guardian em sessão Windows; três máquinas e CI ainda pendentes |
| F27 | ✅C | `parte4-f27` | `82e2152` | [CI verde](https://github.com/Victor-Novais/novais-boost/actions/runs/47188116428): App 70,15% / 70,31% nos dois Windows runners | P-03: dois notebooks reais e A/B de energia/preset |
| F28 | ✅C | `parte4-f28` | `99da9ae`…`6ccdd71` + BUG-20 | [47202502868](https://github.com/Victor-Novais/novais-boost/actions/runs/47202502868) verde em `6ccdd71` | P-01, P-03, P-09 |
| F29 | ✅C | `parte4-f29` | `f5fb4f3` | mesclada na `main` em 04/12 | P-01, P-03, P-08 |
| Q | ✅C | `parte4-q` | [PR #10](https://github.com/Victor-Novais/novais-boost/pull/10) | [CI verde](https://github.com/Victor-Novais/novais-boost/actions/runs/47332418547), App 72,33% / 72,38% | ⛔ P-01 |
| F30 | ✅C | `parte4-f30` | 7 | PR #11 mesclado (CI verde) | ⛔ P-01, P-03 e P-09 |
| F37 | ✅C | `parte4-f37` | 9 | PR #12 mesclado (CI verde) | ⛔ P-01 e P-03 |
| F39 | ✅C | `parte4-f39` | 8 | PR #13 mesclado (CI verde) | ⛔ P-01 (Portão V) |
| F31 | ✅C (código) | `parte4-f31` | — | — | ⛔ P-04, P-05, P-06, P-11 |
| F32 | ✅C (código, extração de textos parcial) | `parte4-f32` | — | — | ⛔ P-07, P-10 |
| F40 | ✅C | `parte4-f40` | — | — | Notas 9,5 dependem de P-01, P-03, P-05, P-09 |

## Q — correções da reta final

Partida em `0c3ff03`: build Release com 0 avisos, 701 testes Core e 374 App na CI, Core 92,03% / 92,09% e App 71,60% / 71,48% na integração. O catálogo retorna 117 `native`, 15 `bridge` e 4 `declared`. [CI da integração](https://github.com/Victor-Novais/novais-boost/actions/runs/47301432945).

| ID | Estado | Observação |
|---|---|---|
| Q1 | Código pronto | Os oito ajustes experimentais seguem em Ajustes individuais. Testes cobrem a seleção padrão e os resultados locais e coletivos. |
| Q2 | Código pronto | Testes de retomada, erro e reinício da prova A/B, leitura das pontes e consentimento da base coletiva com fakes. BUG-21 corrigido. Limite de 72% configurado nos dois Windows da CI. |
| Q3 | Pronto | P4.2 concentra o status vigente de F26–F32. |
| Q4 | Pronto | KPIs de 04/12/2026 na seção 11. |
| Q5 | Pronto | 701 testes Core e 397 App passaram em cada cultura. O inicializador temporário foi removido. |

Cobertura local da App após Q2: 77,29%. Mutação 81,91%. O Portão V tem roteiro em `docs/LANCAMENTO.md` (P-01). [CI da mutação](https://github.com/Victor-Novais/novais-boost/actions/runs/47332134280).

## F30 — tarefas

Partida em `0e5f24b` com 0 avisos, 1.098 testes (701 Core + 397 App), App 72,33% / 72,38% na CI, 117 métricas `native`, 15 `bridge` e 4 `declared`.

| ID | Estado | Evidência e pendências |
|---|---|---|
| F30.1 / F30.2 / F30.10 / F30.11 | Código pronto | 12 guias com fonte oficial. Seleção de presets exige versão validada. Jogo real ⛔ P-03 / P-09. |
| F30.4 / F30.12 | Código pronto | Exemplos para quatro fabricantes e quatro plataformas com fonte e identificação pela placa. |
| F30.5 / F30.13 / F26.8 | Código pronto | Assistente de driver, dicas DPC/ISR por módulo e comparador LatencyMon. Registros reais ⛔ P-01 / P-03. |
| F30.6 / F30.14 | Código pronto | Simulação padrão, aplicação confirmada, backup, verificação por releitura e relatório. Prova de desempenho real ⛔ P-03. |
| F30.7 | Programada | Wi-Fi na F37.1. |
| F30.8 / F30.15 | Código pronto | 29 políticas individuais com documentação e reversão simulada. Matriz de equivalências registra o alcance de cada categoria. Validação ⛔ P-01. |
| F30.9 | Código anterior | PresentMon coleta click-to-photon quando a captura tem marcadores (F35). Validação ⛔ P-03. |
| F30.16 | Código pronto | 15 reparos (8 novos: integridade e limites de boot, DEP, SmartScreen, UAC, firewall, Segurança do Windows, manutenção agendada), todos `documented` com fonte. `BcdAction.Accept` evita agir em valores válidos. Neste PC o `--reparar` achou 2 dos novos (ScheduledDefrag desativada e SmartScreen em 0). Validação ⛔ P-01. |
| F30.3 / F30.17 | Código pronto | A limpeza espera enquanto um jogo conhecido estiver aberto e só grava o driver novo depois de limpar. `ShaderCacheWaitsForTheGameToCloseAndIsCleanedOnlyOnce`. |

## F34 — tarefas

| ID | Estado | Commit | Observação |
|---|---|---|---|
| F34.1 | ok | `b606130` | 136 entradas bilíngues. Build com 0 avisos e 560 / 232 testes aprovados. |
| F34.2 | ok | `ce7bec6` | Validação dos IDs, ring buffer, percentis, origem e qualidade, dimensões e CSV. Build com 0 avisos e 567 / 232 testes aprovados. |
| F34.3 | ok | `cee60eb` | Isolamento de falhas, custo previsto de CPU e tempo, medição do tempo por amostra e relógio monotônico. Build com 0 avisos e 567 / 236 testes aprovados. |
| F34.4 | ok | `F34.4 Ler os contadores de desempenho por PDH` | Migração do diagnóstico de latência e do teste de CPU. 4 métricas native. Build com 0 avisos e 567 / 239 testes aprovados. |
| F34.5 | ok | `F34.5 F34.8` | Hardware, PresentMon, ETW, Guardian, rede, DNS, servidores, polling, teste rápido, inicialização e Defender publicam `MetricSample`. Ausência vira `Unavailable`, nunca zero. |
| F34.6 | ok | `F34.6` | `--metricas` com tabela por área e JSON (estado, coletor, fonte, motivo). Neste PC: 59 native, 0 bridge, 77 declared (43,4%). |
| F34.7 | ok | `F34.7` | `--monitor` ao vivo (PDH, memória, NVML), `--segundos`, `--csv` com cada leitura; 600 s simulados sem crescimento das séries. Corrigido: `Console.KeyAvailable` com entrada redirecionada. |
| F34.8 | ok | `F34.5 F34.8` | `MetricCollectors` + `MetricCatalogIsComplete`: 59 `native`, cada uma com coletor registrado; paridade do PDH na App. 573 / 240 testes. |
| F34.9 | ok | `F34.9` | Seção `telemetry` no JSON do diagnóstico (CLI e arquivo salvo) e tabela "Telemetria" no HTML do benchmark, com a fonte de cada valor. O diagnóstico não tem HTML: fica para a F39. |

## F34 concluída (código)

| Medida | Antes | Depois |
|---|---:|---:|
| Testes Core / App | 555 / 232 | 575 / 265 |
| Cobertura Core / App local | 92,48% / 75,24% | 93,06% / 76,65% |
| Cobertura App na CI (windows-2022) | 70,35% | 71,81% (antes dos testes extras) |
| Métricas native | 53 (inventário) | 59 (catálogo, verificado por teste) |
| Avisos | 0 | 0 |

Portão V da F34: roteiro em `docs/LANCAMENTO.md` (precisa de P-01). Teste de 10 min do `--monitor` real neste PC: 1ª rodada achou o BUG-15 (PDH parou aos 97 s); depois da correção, pdh/memory/nvml ativos até o fim (~570 leituras cada) e memória privada estável em 55,2 MB de 300 s a 590 s.

## F35 — tarefas

| ID | Estado | Commit | Observação |
|---|---|---|---|
| BUG-14 | ok | `4e05b59` | `--track_pc_latency` e `--track_frame_type` não eram passados ao PresentMon 2.6 |
| F35.1 | ok | `4e05b59` | Colunas do PresentMon 2.6 (nomes confirmados no `CsvOutput.cpp` da v2.6.0) |
| F35.2 | ok | `0500018` `cd5ecad` | Desvio padrão, CV, histograma e curva de percentis |
| F35.3 | ok | `cd5ecad` | Frame pacing |
| F35.4 | ok | `cd5ecad` | Quadros perdidos e gerados |
| F35.5 | ok | `cd5ecad` | Fila de render |
| F35.6 | ok | `cd5ecad` (barra no HTML fica na F35.11) | Decomposição da latência |
| F35.7 | ok | `F35.7` | Polling do teclado por bInterval |
| F35.8 | ok | `7f8dedb` | Latência de agendamento e migração |
| F35.9 | ok | `7f8dedb` (por driver; controlador individual não separável) | Latência de interrupção USB |
| F35.10 | ok (comparação real ⛔ P-03) | `F35.10` | Comparação com CapFrameX |
| F35.11 | ok | `F35.11` | Relatório v2 |

## F35 concluída (código)

| Medida | Antes | Depois |
|---|---:|---:|
| Testes Core / App | 575 / 265 | 598 / 270 |
| Cobertura Core / App local | 93,06% / 76,65% | 93,47% / 77,16% |
| Métricas native | 59 | 73 (Frames 13/13, Latência 12/12) |
| Regras novas | — | render-queue-deep, frames-dropped, frame-pacing-uneven |
| Bugs | — | BUG-14 (opções do PresentMon), BUG-15 (telemetria desligada por amostra lenta), CSS com vírgula no HTML v2 |

Pendências ⛔: portão V (P-01); captura com Reflex, frame generation e comparação com CapFrameX em jogo real (P-03).

## F36 — tarefas concluídas (código)

| ID | Estado | Commit | Observação |
|---|---|---|---|
| F36.1 / F36.3 | ok | `da3da00` | PDH por núcleo, P×E, clocks, limite, C-states e contadores do sistema |
| F36.2 | ok | `01c6ba8` | Threads do processo em primeiro plano por tempo de CPU |
| F36.4 | ok (declared) | `01c6ba8` | PMC não é ativado sem perfil seguro por CPU/VBS; CP-19/20 têm motivo bilíngue |
| F36.5 | ok | `01c6ba8` | Energy/Power Meter PDH opcional; ausência vira indisponível |
| F36.6 / F36.11 / F36.13 / F36.17 | ok (bridge) | `01c6ba8` | HWiNFO Shared Memory e LHM WMI somente leitura, com fallback declarado |
| F36.7 / F36.9 / F36.10 | ok | `c16d5d3`, `01c6ba8` | NVML completo; fronteiras/fakes ADLX e IGCL sem DLL/driver empacotado |
| F36.8 | ok | `01c6ba8` | DXGI `QueryVideoMemoryInfo` e PDH GPU Engine |
| F36.12 / BUG-16 | ok | `e7a19b0`, `01c6ba8` | Commit, compressão, rank, CL nominal, page faults e paginação |
| F36.14 | ok | `01c6ba8` | Teste sequencial/4K temporário, PCIe NVMe e driver do controlador |
| F36.15 | ok | `01c6ba8` | Boot, serviços × padrão, tarefas de terceiros, VBS, Hyper-V, firewall, updates, reinício e dispositivos |
| F36.16 | ok | `01c6ba8` | 15 regras novas com teste de disparo/não disparo |
| BUG-17 | ok | `9d9780b` | Presets com `/` e `\\`, App portátil fora do Windows e ajuda com markup seguro |

Métricas: **117 native, 15 bridge e 4 declared** de 136. CP-19/20 ficam declaradas por segurança; NW-09/10 pertencem à F37.

## F36 — fechamento

| ID | Estado | Commit | Observação |
|---|---|---|---|
| F36.15 | ok | `01c6ba8` | Boot, serviços, tarefas, VBS, Hyper-V, firewall, updates, reinício e dispositivos |
| F36.14 | ok | `01c6ba8` | Teste rápido completo, PCIe de NVMe e driver do controlador |
| F36.8 | ok | `01c6ba8` | Orçamento de VRAM por DXGI |
| F36.2 | ok | `01c6ba8` | Threads do jogo |
| F36.5 | ok | `01c6ba8` | Energy Meter/Power Meter |
| F36.17 / F36.6 / F36.11 / F36.13 | ok | `01c6ba8` | Pontes HWiNFO/LHM, limites e sensores avançados |
| F36.4 | declarado | `01c6ba8` | PMC por ETW sem perfil seguro validado; CP-19/CP-20 continuam `declared` |
| F36.9 | estrutura | `01c6ba8` | Fronteira e fakes ADLX; leitura real depende de P-03 |
| F36.10 | estrutura | `01c6ba8` | Fronteira e fakes IGCL; leitura real depende de P-03 |
| F36.16 | ok | `01c6ba8` | 15 regras novas com disparo e não disparo cobertos |

## F29 — tarefas

| ID | Estado | Commit | Observação |
|---|---|---|---|
| F29.1 | ok (código) / ⛔ P-08 | — | Windows 10 22H2 (19045) e LTSC/IoT 2021 (19044) rodam doctor, diagnóstico, métricas, monitor, simulação, reparo em leitura e CSV com aviso de fim de suporte; menu, `--aplicar` e laboratório exigem Windows 11. Builds menores: só o doctor. Decisão de suporte pleno ⛔ P-08 |
| F29.2 / F29.8 | ok (código) / ⛔ P-03 | — | Job `publish-arm64` na CI (terminal e GUI); `dotnet publish -r win-arm64` local gerou exe de 46 MB sem avisos. NVML só em x64; NVAPI/ADLX/IGCL já falhavam fechado. `--doctor` marca ARM64 em amarelo. PresentMon sem build ARM64 oficial: benchmark indisponível. Snapdragon real ⛔ P-03 |
| F29.3 / F29.9 | ok | — | `ManagedPc` (domínio via `NetGetJoinInformation`, Entra via `CloudDomainJoin\JoinInfo`, MDM ativo via `Enrollments`) bloqueia todo ajuste antes de backup/escrita e aparece no menu. Falha de leitura é logada e não bloqueia |
| F29.4 | ok | — | Regra `third-party-antivirus` (Info, categoria Software) com o produto do Security Center, sem o Defender; nunca sugere desligar |
| F29.5 / F29.7 | ok (código) / ⛔ P-01 | — | `scripts/vm-matrix.ps1` (trava de VM, `-WhatIf`, roteiro por build, JSON por célula) e `docs/MATRIZ_WINDOWS.md` (10/11 × Home/Pro/Education/LTSC/IoT + ARM64). Execução ⛔ P-01 |
| F29.6 | ok | — | `compat.os` obrigatório no schema; 51 ajustes/reparos preenchidos; 5 exclusivos do Windows 11 (`recall-off` ≥ 26100). Checagem de SO antes do hardware; build desconhecida bloqueia; motor sem verificador bloqueia ajustes restritos |

## F29 concluída (código)

| Medida | Antes (F28) | Depois |
|---|---:|---:|
| Testes Core / App (Linux; App com 11 pulados) | 675 / 350 | 701 / 363 |
| Cobertura Core local | 91,89% | 91,97% (arquivos novos 100%) |
| Ajustes/reparos com `compat.os` | 0 | 51 |
| Regras de diagnóstico novas | — | `third-party-antivirus` |
| Avisos | 0 | 0 |

Testes executados em `pt_BR.UTF-8` e `en_US.UTF-8`. Cobertura da App e testes `[WindowsFact]` dependem da CI Windows depois do push.
Pendências ⛔: P-08 (suporte ao Windows 10), P-01 (matriz de VMs), P-03 (Snapdragon X).

## F28 — tarefas

| ID | Estado | Commit | Observação |
|---|---|---|---|
| F28.1 | ok | `99da9ae` | CPU Sets preservados; núcleos/SMT e L3 mapeados por afinidade e grupo; X3D não depende do nome; desconhecido bloqueia ajustes dependentes de L3 |
| F28.2 | ok | `e8833cd` | Perfis Zen 1–3, Intel Core 6ª–11ª, mobile/APUs, Ryzen AI 300, Core Ultra 100/200 mobile e Snapdragon X; textos pt-BR/en-US via `Strings.T`; 638 / 314 testes |
| F28.3 | ok | `1508a43` | Terminal e GUI limitam recomendações, simulação indica nível efetivo e o motor bloqueia escrita acima do nível 1. |
| F28.4 | ok | `d936eb8` | WMI extrai fabricante/dispositivo PCI. Integradas, dedicadas e desconhecidas são distintas e o PCIe só é lido nas dedicadas reconhecidas. |
| F28.5 | ok (código) | `7b2df14` | ADLX 2.0 e IGCL 1.1 leem APIs oficiais dos drivers. As chamadas e liberação do SDK passam com fakes. Validação física ⛔ P-03. |
| F28.6 / F28.10 | ok (código) | `188d8e2` | 19 registros por título/edição, avisos de conflito, fontes oficiais e revisão mensal em workflow. Validação com jogo real ⛔ P-09. |
| F28.7 | ok | `c5fa3de` | 633 modelos distintos: 510 Intel, 104 AMD, 19 Qualcomm. Todos passam com nomes no formato do Windows. Fonte e família registradas no diagnóstico; topologia nominal separada da leitura do Windows. |
| F28.8 | ok | `d936eb8` | 550 pares PCI AMD, NVIDIA e Intel testados. HAGS, ReBAR e AV1 têm estados publicados ou indisponíveis. |
| F28.9 | ok (código) | `7b2df14` | Quatro ações declaradas, aplicação/reversão com fakes, IGCL somente leitura. Escrita real ⛔ P-03. Controle agregado HYPR-RX permanece orientação por falta de API oficial. BUG-19 corrigido. |
| F28.11 | ok | `1508a43` | Diagnóstico informa a cobertura; doctor inclui modelos e pares PCI; testes das rotas conhecidas e desconhecidas. |
| BUG-20 | ok (sem commit) | — | Teste de hardware desconhecido falhava em pt-BR pela quebra de linha a 140 colunas; tela do teste com 240 colunas |
| Portão C | ok | — | Testes extras de falha ADLX (7 casos) e IGCL (sensores inválidos, contadores com erro). Core 91,89% local; App acima do mínimo de 70% da CI no `6ccdd71`; valor exato da CI não foi lido (log exige autenticação) |

## F28 concluída (código)

| Medida | Antes (F27) | Depois |
|---|---:|---:|
| Testes Core / App (Linux; App com 11 pulados) | 631 / 277 | 675 / 350 |
| Cobertura Core local | não medida | 91,89% |
| Modelos de CPU / pares PCI de GPU | — | 633 / 550 |
| Anti-cheat por edição | — | 19 registros |
| Avisos | 0 | 0 |

Pendências ⛔: escrita ADLX e leitura IGCL em placas reais (P-03), matriz de anti-cheat com jogos (P-09), portão V (P-01).
Mutação não foi rodada nesta sessão (Stryker roda no workflow `mutation.yml`).

## F27 — fechamento do código

| ID | Estado | Commit | Observação |
|---|---|---|---|
| F27.1–F27.9 | ok | histórico da `parte4-f27` | Fonte de energia, regras de notebook, iGPU/dGPU/MUX, térmica, fabricante e relatório de bateria já estavam implementados |
| F27.10 | ok | `fb230a3` | `--monitor` lê fonte, carga, descarga em watts, autonomia, status, desgaste e ciclos; o painel e o CSV identificam a fonte. A leitura nativa + `Win32_Battery` não grava relatório nem altera energia |
| F27.11 | ok | `fb230a3` | Guardian troca AC/bateria, reverte o plano salvo, aplica EcoQoS pelo estado atual e não ativa plano de jogo quando a fonte é desconhecida |
| F27.12 | ok | histórico + `fb230a3` | Recomendação de modo do fabricante é somente leitura, com API de escrita explicitamente indisponível |
| F27.13 | ⛔ P-03 | — | Faltam dois notebooks reais (dGPU/MUX e iGPU) e A/B de energia/preset |

## F37 — tarefas

| ID | Estado | Commit | Observação |
|---|---|---|---|
| F37.1 | ok | `48824f1` | Wi-Fi: padrão, banda, canal, sinal, vizinhas e 3 alertas; NW-09 native. PC de desenvolvimento sem Wi-Fi: leitura real indisponível. |
| F37.2 | ok | `e86db6d` | Traceroute ICMP com o trecho (rede, provedor, servidor); NW-10 native. Leitura real a 1.1.1.1: 8 saltos. |
| F37.3 | ok | `9aaee1e` | Bufferbloat por download e upload; nota geral = pior. |
| F37.4 | ok | `1616024` | 12 jogos em `servers.json`; fonte oficial em 4 (Valorant, LoL, Rocket League, Overwatch). Sem endereço público para os demais: aproximação por região de nuvem, dita na nota. |
| F37.5 | ok | `b1179e5` | Ping, jitter e perda durante a captura, alinhados com as travadas. |
| F37.6 | ok | `327c6b2` | `--entrada`: polling, controladores USB e aceleração. |

Números: 861 testes Core + 428 App (1.289), 0 avisos, 119 native / 15 bridge / 2 declared. Cobertura medida pela CI no PR.

## F32 — tarefas

| ID | Estado | Observação |
|---|---|---|
| F32.1 | ⛔ P-07 | Worker e testes locais prontos; falta conta Cloudflare, `database_id` e `DefaultEndpoint`. |
| F32.5 | parcial | Ratchet de textos fixos (778 literais em 57 arquivos); extração em andamento. Paridade pt/en testada: 650 chaves. |
| F32.6 | ⛔ P-10 | `docs/REVISAO_EN.md` pronto para a pessoa que revisa. |
| F32.7 | código pronto | `/v1/summary` e `backend/public/index.html`. Publicação ⛔ P-07. |
| F32.8 | código pronto | N ≥ 30, IC > 0 e sem `Worse` no Core e no Worker. Dados reais ⛔ P-07. |

## F31 — tarefas

| ID | Estado | Observação |
|---|---|---|
| F31.1 | código pronto | `build.ps1 -PfxBase64Variable`; sem o segredo, sem assinatura e com aviso. ⛔ P-05 |
| F31.2/F31.7 | código pronto | `reputation.ps1` (VirusTotal); WDSI é envio manual. ⛔ P-05 |
| F31.3 | código pronto | `latest.json` e `latest-gui.json`; `updates.manifestUrl` configurável. ⛔ P-06 |
| F31.4/F31.8 | código pronto | Manifestos winget e Scoop gerados e testados. Envio dos PRs ⛔ P-04/P-06 |
| F31.5/F31.9 | pronto | `bootstrap.ps1` instala a release assinada quando confere. |
| F31.6 | pronto | Build determinístico, SHA256 e SBOM CycloneDX reproduzível. |

## F39 — tarefas

| ID | Estado | Commit | Observação |
|---|---|---|---|
| F39.1 | ok | `F39.1` | Assistente do terminal (3 decisões, `--assistente`) e botão "Começar guiado" na janela. |
| F39.2 | ok | `F39.2` | `--explicar` para 251 ids; 28 ajustes com fonte oficial verificada; 16 sem fonte, limitados por teste. |
| F39.3 | ok | `F39.3` | 14 telas no catálogo `GuiScreens`: 6 embutidas na janela, 8 abrem o terminal. |
| F39.4 | ok | `F39.4` | `Accessibility.Mark` em diagnóstico, DPC/ISR e antes × depois; nomes de automação na janela. Narrador/NVDA ⛔ P-01. |
| F39.5 | ok | `F39.5` | `MANUAL.md` e `MANUAL.en.md`; teste exige cada comando e cada tela. |
| F39.6 | ok | `F39.6` | Cartão-resumo, link público, `--diagnostico --html`. |

Números: 885 testes Core + 443 App (1.328), 0 avisos, em pt-BR e em en-US (as falhas do varredor en-US vêm de testes que chamam `Program.Run`, que restaura o idioma do Windows).

## Números

| Data | Fase | Avisos | Testes Core/App | Cobertura Core/App (local/CI) | Mutação | Métricas native | `--doctor` |
|---|---|---:|---|---|---:|---:|---:|
| 03/12/2026 | F36 código | 0 | 624 / 270 | 93,47% / 77,16% (última medida registrada) | 83,57% | 117 / 136 | 1,422 s (F33) |
| 03/12/2026 | Início F28 | 0 | 631 / 277 (App: 9 pulados fora do Windows) | 91,79% / 52,58% (Linux local, antes dos novos testes; App Windows depende dos runners) | — | 117 / 136 (15 bridge, 4 declared) | — |
| 03/12/2026 | BUG-18 / F27 | 0 | 631 / 307 (App: 11 pulados fora do Windows) | Linux local: 91,79% / 54,17%; CI Windows App: 70,15% / 70,31% | — | 117 / 136 (15 bridge, 4 declared) | — |
| 03/12/2026 | F28.1 | 0 | 628 / 314 (App: 11 pulados fora do Windows) | Linux local: 92,16% / 54,53%; CI pendente | — | 117 / 136 (15 bridge, 4 declared) | — |
| 03/12/2026 | F28.2 | 0 | 638 / 314 (App: 11 pulados fora do Windows) | última medição local anterior: 92,16% / 54,53% (F28.1); cobertura desta tarefa pendente do fechamento F28 | — | 117 / 136 (15 bridge, 4 declared) | — |
| 03/12/2026 | F28.7 | 0 | 655 / 314 (App: 11 pulados fora do Windows) | Medir no fechamento F28 | — | 117 / 136 (15 bridge, 4 declared) | — |
| 03/12/2026 | F28.4/F28.8 | 0 | 671 / 315 (App: 11 pulados fora do Windows) | Medir no fechamento F28 | — | 117 / 136 (15 bridge, 4 declared) | — |
| 03/12/2026 | F28.3/F28.11 | 0 | 671 / 317 (App: 11 pulados fora do Windows) | Medir no fechamento F28 | — | 117 / 136 (15 bridge, 4 declared) | — |
| 03/12/2026 | F28.5/F28.9 | 0 | 671 / 340 (App: 11 pulados fora do Windows) | Medir no fechamento F28 | — | 117 / 136 (15 bridge, 4 declared) | — |
| 03/12/2026 | F29 fechada (sem commit) | 0 | 701 / 363 (App: 11 pulados fora do Windows; pt-BR e en-US) | Core 91,97% local; App: CI pendente | — | 117 / 136 (15 bridge, 4 declared) | — |
| 03/12/2026 | F28 fechada | 0 | 675 / 350 (App: 11 pulados fora do Windows; pt-BR e en-US) | Core 91,89% local; App ≥ 70% na CI | — | 117 / 136 (15 bridge, 4 declared) | — |
| 03/12/2026 | F28.6/F28.10 | 0 | 675 / 341 (App: 11 pulados fora do Windows) | Portão C em medição | — | 117 / 136 (15 bridge, 4 declared) | — |
| 03/12/2026 | F27 | 0 | 631 / 277 | não medido nesta sessão | — | 117 / 136 (15 bridge, 4 declared) | — |
| 03/12/2026 | Partida F36 | 0 | 617 / 197* | 93,47% / 77,16% (última medida registrada) | 83,57% | 99 / 136 | 1,422 s (F33) |

\* No ambiente Linux desta retomada, os testes de App que usam WinRT/PackageManager e a fixture legada continuam dependentes da CI Windows; a confirmação final é feita em Windows.

Build validado em Release com `-warnaserror`. O próximo trabalho é F27.10–F27.12 no branch já criado; F27.13 permanece ⛔ P-03.
