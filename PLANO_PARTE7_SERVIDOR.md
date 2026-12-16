# NOVAIS boost — Plano de Ação da Parte 7: servidor próprio de auditoria

Versão 1 · 15/12/2026 · Ponto de partida: `main` em `0e35e71` (Parte 6 + envio automático do beta).

A Parte 6 manda os relatórios para uma pasta do Google Drive. Isso guarda os dados, mas não ajuda a entender o que deu
certo e o que falhou: cada execução vira um documento solto. A Parte 7 troca o destino por um **servidor próprio em Docker,
no PC do desenvolvedor**, com banco, API e painel web acessível de qualquer lugar. Todo relatório de quem roda o NOVAIS boost
vai para a API, é guardado no banco e aparece no painel já cruzado: por ajuste, por regra de diagnóstico, por hardware, por
versão do app e por PC.

## Sumário

0. Como usar este documento
1. Análise de viabilidade
2. Arquitetura escolhida
3. O que o painel precisa responder
4. Modelo de dados
5. API
6. Segurança e LGPD
7. Operação 24 × 7 no PC de casa
8. Regras de execução
9. Fases F58 a F66
10. O que depende do usuário
11. Riscos
12. Condição de pronto

---

## 0. Como usar este documento

- Leia junto com `AGENTS.md`, `PLANO_PARTE6_BETA.md` (relatório e consentimento) e `docs/PRIVACIDADE.md`.
- Status na tabela **P7.2** do `PLANO_DE_ACAO.md` e no `docs/PROGRESSO.md`. Execução contínua por `PROMPT_PARTE7.md`.
- `✅C` = pronto em código com CI verde. `✅` = funcionando no servidor real com um relatório de verdade.
- Todo código novo de servidor fica em `server/`. O app Windows continua em `src/`.

## 1. Análise de viabilidade

**Veredito: viável.** Nada no pedido depende de algo que não exista ou que o projeto não saiba fazer. Os pontos de atenção
são de operação (o PC precisa ficar ligado e acessível), não de tecnologia.

### 1.1 O que já existe e é reaproveitado

| Peça | Hoje | Na Parte 7 |
|---|---|---|
| Relatório da execução (`RunReport`, 12 seções, schema v1) | Core, testado | Mesmo modelo, compartilhado entre app e API (a API referencia `NovaisBoost.Core`) |
| Redator de privacidade | Core, testado | Roda de novo na API, como segunda barreira |
| Consentimento único, nome do PC, ID da instalação | App, testado | Sem mudança |
| Receptor embutido no exe pela CI | `AssemblyMetadata` | Mesma técnica, com o endereço do servidor próprio |
| Fila local com reenvio | 7 dias | Passa a 30 dias, porque o servidor de casa pode ficar fora do ar |
| Base coletiva (`/v1/results`, `/v1/evidence`, `/v1/summary`) | Worker Cloudflare, nunca publicado (P-07) | Migra para a mesma API e encerra o P-07 |
| Relatório de erros | POST para um endpoint configurável, sem servidor | Migra para a mesma API |
| `lab-ingest.ps1`, `audit.ps1` | Leem `lab/` | Passam a ler também a exportação do servidor |

### 1.2 Pontos de atenção

| Ponto | Situação | Solução |
|---|---|---|
| Acesso de fora de casa | Internet residencial no Brasil costuma ter IP dinâmico e muitas vezes CGNAT, que impede abrir porta no roteador | **Túnel de saída** (Cloudflare Tunnel ou Tailscale Funnel). O PC abre a conexão para fora; não precisa abrir porta nem saber o IP |
| Endereço gravado no exe | Cada exe distribuído carrega a URL do servidor. Trocar a URL obriga a mandar exe novo | Usar desde o primeiro dia um **domínio próprio** (`api.<dominio>`). Se o servidor mudar de lugar, só o DNS muda |
| PC desligado, reiniciado ou sem internet | Relatórios enviados nessa hora falhariam | O app guarda na fila e reenvia na próxima abertura (30 dias). Alerta externo avisa quando o servidor cai |
| Reinício do Windows Update | Docker Desktop só sobe depois do login | Configuração de "sempre ligado" (F64) e alerta de servidor fora |
| Custo de energia | Desktop ligado 24 h gasta perto de 40 a 90 kWh por mês, conforme o PC | Estimativa e alternativa no item 1.3 |
| Segurança | Um serviço aberto na internet a partir de casa | Só a rota de envio é pública. O painel fica atrás de login do túnel e de login do próprio app. O banco nunca sai do Docker |
| LGPD | O destino dos dados muda do Google para um servidor seu | Política de privacidade atualizada, consentimento pedido de novo, exclusão e retenção (F65) |
| Volume | Um relatório tem de 17 a 60 KB | 10 mil execuções ocupam menos de 1 GB. Não é problema |

### 1.3 Custos e alternativas

| Opção | Custo mensal aproximado | Disponibilidade | Observação |
|---|---|---|---|
| PC de casa 24 × 7 (pedido) | Energia: R$ 35 a R$ 80, conforme consumo e tarifa | Depende de energia, internet e reinícios | O mesmo `docker compose` roda em qualquer lugar |
| Mini PC ou notebook velho só para o servidor | Energia: R$ 5 a R$ 15 | Igual à de casa | Tira o servidor do PC de desenvolvimento |
| VPS barata | R$ 25 a R$ 60 | Alta | Migração = copiar o compose e o backup e trocar o DNS |
| Domínio `.com.br` | cerca de R$ 40 por ano | — | Necessário para a URL não mudar nunca |
| Cloudflare Tunnel, Access e WAF | R$ 0 no plano grátis | — | Exige conta Cloudflare e o domínio apontado para ela |
| Tailscale Funnel | R$ 0 no plano pessoal | — | Não exige domínio, mas a URL fica presa ao Tailscale |

Os valores de energia e hospedagem são estimativas para orientar a decisão; confira a tarifa da sua distribuidora e o consumo
real do PC com um medidor de tomada.

## 2. Arquitetura escolhida

```
App NOVAIS boost (PC do testador)
   │ HTTPS  POST /v1/reports · /v1/errors · /v1/community/results
   ▼
Cloudflare (domínio próprio, WAF, limite por IP)          você, de qualquer lugar
   │ túnel de saída (cloudflared)                          │ HTTPS painel.<dominio>
   ▼                                                       ▼ Cloudflare Access (código por e-mail)
┌──────────────────── Docker no PC de casa ─────────────────────────────────┐
│ cloudflared ─► caddy (proxy, cabeçalhos de segurança)                     │
│                  ├─► api   (ASP.NET Core .NET 10, referencia NovaisBoost.Core) │
│                  └─► web   (painel React, arquivos estáticos)              │
│                api ─► postgres (dados, rede interna, sem porta exposta)    │
│                backup (pg_dump diário, criptografado, cópia externa)       │
└───────────────────────────────────────────────────────────────────────────┘
          heartbeat a cada 5 min ─► monitor externo ─► alerta no celular
```

| Componente | Escolha | Por quê |
|---|---|---|
| API | ASP.NET Core minimal API, .NET 10 | Mesma linguagem do app; usa o `RunReport` e o redator do Core sem duplicar regras |
| Banco | PostgreSQL 17 | `jsonb` guarda o relatório bruto e permite reprocessar; tabelas normalizadas para as consultas do painel |
| Acesso a dados | EF Core + Npgsql, migrations versionadas | Migração testada na CI |
| Painel | React + Vite + TypeScript, shadcn/ui, TanStack Query e Table, gráficos com Recharts | Tabelas grandes com filtro, gráficos e páginas de detalhe; componentes acessíveis |
| Proxy | Caddy 2 | Configuração curta, cabeçalhos de segurança, um só ponto de entrada |
| Exposição | Cloudflare Tunnel com domínio próprio (recomendado) ou Tailscale Funnel (sem custo, sem domínio) | Sem porta aberta, sem IP exposto, funciona com CGNAT |
| Login no painel | Cloudflare Access (código por e-mail) **e** login do próprio painel com senha forte e TOTP | Duas camadas; o painel nunca fica aberto só com uma |
| Backup | `pg_dump` diário + `age` (criptografia) + `rclone` para a nuvem que o usuário escolher | Restauração testada na F64 |
| Monitor | Healthchecks.io (ou similar) recebendo heartbeat; Uptime Kuma opcional no próprio Docker | Avisa quando o PC ou a internet caem |

## 3. O que o painel precisa responder

O objetivo do painel é responder, com números e com o caminho até a execução que gerou o número:

| Pergunta | Página | O que mostra |
|---|---|---|
| Está funcionando? | **Visão geral** | PCs ativos, execuções em 7 e 30 dias, % de ajustes aplicados e conferidos, % de falhas, nota de saúde antes × depois, mediana do GN-01, alertas abertos |
| Qual ajuste falha e onde? | **Ajustes** | Por ajuste: aplicado e conferido, aplicado sem conferência, já estava, pulado (com motivo), falhou, revertido. Taxa de falha por fabricante de CPU e GPU, versão do Windows, versão do app. Clique leva às execuções |
| Por que um ajuste não entrou? | **Ajustes → motivos** | Hardware, anti-cheat, Windows, nível, experimental, desmarcado, PC gerenciado, ilegível |
| O diagnóstico acerta? | **Diagnóstico** | Regras que mais disparam, % resolvida depois da otimização, regras que nunca resolvem, regras que disparam em PCs com nota alta do testador (suspeita de falso positivo) |
| A otimização ganha desempenho? | **Ganho** | GN-01 e IC por classe de hardware, por grupo de ajustes e por jogo; quantos A/B deram "sem ganho comprovado" |
| O que quebrou no app? | **Erros** | Exceções agrupadas por tipo, etapa e versão; primeira e última vez; quantos PCs |
| Uma versão nova piorou algo? | **Versões** | Versão N contra N−1: falhas por ajuste, erros, duração, ganho |
| O que aconteceu neste PC? | **PCs → detalhe** | Linha do tempo das execuções, hardware, evolução da nota de saúde |
| O que aconteceu nesta execução? | **Execução** | As 12 seções do relatório, ajuste por ajuste com valor antes, esperado e lido, diferença de diagnóstico antes × depois, JSON bruto |
| O que eu faço com isso? | **Auditoria** | Lista do que precisa de atenção (ajuste com falha em 2 ou mais PCs, regra suspeita, erro novo, versão com regressão), exportação para `audit.ps1` e `lab-ingest.ps1` |
| Configuração | **Administração** | Códigos do beta, revogar instalação, retenção, exclusão de dados (LGPD), estado do backup e do monitor |

Todas as tabelas têm filtro por período, versão do app, classe de hardware e Windows, e exportação CSV.

## 4. Modelo de dados

O relatório bruto é sempre guardado. As tabelas normalizadas são uma **projeção** dele: se o painel precisar de um campo
novo, um comando reprocessa tudo a partir do bruto, sem pedir nada aos testadores.

| Tabela | Conteúdo principal |
|---|---|
| `installations` | ID da instalação, nome do PC, primeira e última vez, versão do app, classe de hardware, revogada |
| `reports_raw` | ID, instalação, recebido em, SHA-256, versão do schema, `jsonb` do relatório |
| `runs` | Execução: início, duração, modo, nível, jogo, perfil, versão do app, Windows, CPU, GPU, RAM, notebook, nota de saúde antes e depois, GN-01 e IC, opinião |
| `run_tweaks` | Por ajuste: status, motivo, erro, valor antes, esperado e lido, pede reinício |
| `run_problems` | Problemas do diagnóstico antes e depois: regra, gravidade, resolvido, novo |
| `run_repairs`, `run_errors`, `run_metrics` | Reparos, erros e avisos, métricas-chave |
| `error_reports` | Relatórios de erro do app (exceções) |
| `community_results` | Resultados A/B por ajuste (substitui o D1 do Worker) |
| `alerts` | Alertas abertos e resolvidos |
| `admin_users`, `audit_log` | Login do painel e registro de toda ação administrativa |

Visões materializadas recalculadas a cada recebimento ou a cada 5 minutos: estatísticas por ajuste, por regra, por versão e
por classe de hardware.

## 5. API

| Rota | Quem chama | O que faz |
|---|---|---|
| `POST /v1/installations` | App | Registra a instalação com o código do beta e devolve um token só dela |
| `POST /v1/reports` | App | Recebe um `RunReport`; valida schema, tamanho, consentimento e redator; idempotente pelo SHA-256 |
| `POST /v1/errors` | App | Recebe um relatório de erro |
| `POST /v1/community/results` · `GET /v1/community/evidence` · `GET /v1/community/summary` | App | Base coletiva, com as regras de hoje (N ≥ 30, IC acima de zero, nenhuma rodada pior) |
| `DELETE /v1/installations/{id}` | App | Exclusão pedida pelo testador |
| `GET /health` | App, monitor | Vida e banco |
| `GET /api/...` | Painel | Consultas do painel, só com login |

Regras: corpo máximo de 1 MB; limite por instalação e por IP; resposta sem detalhes internos; versão do schema conferida;
o app nunca envia o IP e a API não grava IP em tabela.

## 6. Segurança e LGPD

| Ameaça | Defesa |
|---|---|
| Alguém extrai o código do beta do exe e manda dados falsos | Token por instalação, revogável; limite por instalação e IP; validação de schema; código trocado a cada versão; marca de "instalação suspeita" quando o padrão foge do normal |
| Ataque ao painel | Cloudflare Access na frente, login próprio com TOTP, sessão curta, bloqueio após tentativas, cabeçalhos de segurança, CSP |
| Banco exposto | Postgres só na rede interna do Docker, sem porta publicada, senha forte em `.env` fora do Git |
| Perda de dados | Backup diário criptografado com cópia fora de casa; teste de restauração mensal |
| Vazamento de segredo | `.env` no `.gitignore`, segredos da CI, varredura de segredos na CI |
| Dados pessoais | Redator no app e na API; nenhum IP gravado; retenção configurável (padrão 12 meses); exclusão pelo app e pelo painel |

LGPD: o desenvolvedor passa a ser o controlador e o operador dos dados. O `docs/PRIVACIDADE.md` deve dizer onde ficam os
dados (servidor próprio no Brasil), por quanto tempo, como excluir e como falar com o responsável. Como o destino muda, o app
pede o consentimento de novo na primeira abertura da versão nova.

## 7. Operação 24 × 7 no PC de casa

| Item | Como |
|---|---|
| Docker sobe sozinho | Docker Desktop com "Start when you sign in" e serviços com `restart: unless-stopped` |
| PC não dorme | Plano de energia sem suspensão e sem hibernação com o servidor ligado (configurado pelo usuário, com o roteiro em `server/docs/OPERACAO.md`) |
| Reinício do Windows Update | Horário ativo configurado; alerta quando o heartbeat para; o app guarda os relatórios na fila |
| Saber que caiu | Heartbeat a cada 5 minutos para um monitor externo, com alerta no celular |
| Atualizar | `server/scripts/update.ps1`: backup, `docker compose pull`, migração, verificação de saúde, volta automática se falhar |
| Logs | Logs estruturados da API com rotação; nenhum dado pessoal em log |

## 8. Regras de execução

Valem o `AGENTS.md` e a seção 4 do `PLANO_PARTE5.md`. Além disso:

1. **Nenhuma credencial real no repositório**: `.env.example` só com exemplos; URL do servidor, códigos e senhas ficam em
   segredos da CI e no `.env` local do usuário.
2. **O agente não cria contas, não registra domínio, não muda DNS, não abre túnel e não configura energia do PC.** Deixa tudo
   pronto, com o passo a passo, e marca `⛔ (P-xx)`.
3. **O painel é interface web**: nas fases do painel, carregue as skills de front-end do `CLAUDE.md` do usuário
   (`frontend-design`, `impeccable`, `shadcn`, `web-design-guidelines` e uma de teste no navegador) antes de escrever código.
4. Testes da API com `WebApplicationFactory` e Postgres real em contêiner (Testcontainers) na CI Linux; testes do painel com
   Vitest e Playwright; `docker compose config` validado na CI.
5. O app continua sem enviar nada sem consentimento. O teste que barra rede sem consentimento continua valendo.
6. Fechamento de fase: 0 avisos, testes verdes (app em pt-BR e en-US, servidor e painel), Core ≥ 90%, App ≥ 75%, servidor
   ≥ 85%, mutação do Core ≥ 83%, PR com CI verde, merge com `--merge --delete-branch`.

## 9. Fases

| Ordem | Fase | Tema | Duração estimada |
|---:|---|---|---|
| 1 | F58 | Base do servidor: `server/`, Docker Compose, CI | 1 semana |
| 2 | F59 | API de ingestão e segurança de entrada | 1,5 semana |
| 3 | F60 | Banco, projeção e reprocessamento | 1 semana |
| 4 | F61 | App: envio para o servidor próprio | 1 semana |
| 5 | F62 | Painel: visão geral, execuções e PCs | 2 semanas |
| 6 | F63 | Painel: ajustes, diagnóstico, ganho, erros, versões e auditoria | 2 semanas |
| 7 | F64 | Operação: túnel, backup, monitor, atualização | 1 semana |
| 8 | F65 | Segurança e LGPD | 1 semana |
| 9 | F66 | Entrada em produção e desligamento do Drive | 0,5 semana |

### F58 — Base do servidor (1 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F58.1 | Pastas `server/api`, `server/web`, `server/deploy`, `server/docs`, `server/scripts`. Projeto `NovaisBoost.Server` (.NET 10) referenciando `NovaisBoost.Core`, fora da solução do app Windows ou em solução própria | `dotnet build` do servidor em Linux |
| F58.2 | `server/deploy/compose.yaml`: `postgres`, `api`, `web` (Caddy servindo o painel), `cloudflared` e `tailscale` como perfis opcionais, `backup`. Volumes nomeados, `restart: unless-stopped`, healthchecks, rede interna para o banco | `docker compose config` sem erro; `docker compose up` local responde `/health` |
| F58.3 | `.env.example` com todas as variáveis e comentário de cada uma; `.env` no `.gitignore` | Teste que falha se `.env` real for versionado |
| F58.4 | Job `server` na CI Ubuntu: build, testes, `docker compose config`, build das imagens, varredura de segredos | CI verde |
| F58.5 | `server/docs/ARQUITETURA.md` com o desenho da seção 2 e as decisões em `docs/DECISOES.md` | — |

### F59 — API de ingestão (1,5 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F59.1 | `POST /v1/installations`: código do beta → token aleatório da instalação (guardado só como hash) | Testes de código errado, instalação revogada, repetição |
| F59.2 | `POST /v1/reports`: valida com as mesmas opções estritas do Core, consentimento, tamanho e redator; grava o bruto; idempotente por SHA-256; responde com o ID da execução e o link do painel | Testes com relatório válido, inválido, duplicado, grande demais e "sujo" |
| F59.3 | `POST /v1/errors` e as três rotas da base coletiva, com as regras de promoção de hoje (portadas do `backend/src/logic.js`, com os mesmos casos de teste) | Paridade com os testes do Worker |
| F59.4 | `DELETE /v1/installations/{id}` e `GET /health` | Testes |
| F59.5 | Limite de taxa por instalação e por IP (cabeçalho do túnel), corpo máximo, respostas de erro sem detalhes internos, nenhum IP gravado | Testes de limite; teste que procura IP no banco |
| F59.6 | Contrato OpenAPI gerado e versionado em `server/docs/openapi.json` | Teste que compara o contrato com o código |

### F60 — Banco e projeção (1 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F60.1 | Migrations EF Core das tabelas da seção 4 | Migração aplicada do zero e sobre a anterior na CI |
| F60.2 | Projetor bruto → tabelas normalizadas, executado no recebimento e em lote | Teste com as amostras de `beta/samples/` e relatórios gerados pelos testes do app |
| F60.3 | Comando `reprocess`: refaz todas as projeções a partir do bruto | Teste: apagar projeções, reprocessar, mesmo resultado |
| F60.4 | Visões de estatística (por ajuste, regra, versão, classe de hardware) e atualização | Testes de agregação com dados conhecidos |
| F60.5 | Retenção: apaga brutos e projeções mais velhos que o configurado | Teste |
| F60.6 | Script de dados de demonstração (marcados como exemplo) para desenvolver o painel sem dados reais | Nunca roda em produção (teste) |

### F61 — App: envio para o servidor próprio (1 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F61.1 | Cliente genérico de relatórios (`ReportServerClient`) com registro da instalação e token guardado com DPAPI do usuário; substitui o cliente do Apps Script | Testes com servidor falso |
| F61.2 | Receptor embutido passa a ser `NOVAIS_SERVER_URL` + `NOVAIS_BETA_CODE` (segredos da CI); `--beta-convite` continua aceitando um arquivo com os dois valores | Testes do `BuiltInBeta` |
| F61.3 | Fila de 30 dias com espera crescente entre tentativas; reenvio também quando o Guardian estiver rodando | Testes de fila |
| F61.4 | Base coletiva e relatório de erros apontando para o mesmo servidor, com o consentimento de cada um | Testes; o teste de "nenhuma rede sem consentimento" continua verde |
| F61.5 | `--beta-status --testar`: chama `GET /health` e diz se o servidor está no ar | Teste com servidor falso |
| F61.6 | Consentimento pedido de novo na versão que muda o destino; texto novo em pt-BR e en-US | Teste |
| F61.7 | O receptor do Drive (`beta/drive-receiver`) fica como legado documentado até a F66 | — |

### F62 — Painel: visão geral, execuções e PCs (2 semanas)

Carregue antes: `frontend-design`, `impeccable`, `shadcn`; ao fechar, `web-design-guidelines` e `webapp-testing`.

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F62.1 | Projeto `server/web` (React, Vite, TypeScript, shadcn/ui, TanStack Query e Table, Recharts), identidade NOVAIS (roxo, fonte grossa), tema claro e escuro, pt-BR | Build e lint verdes |
| F62.2 | Login do painel (senha + TOTP) na API, sessão em cookie `HttpOnly`, bloqueio por tentativas | Testes da API e do fluxo no navegador |
| F62.3 | Visão geral (seção 3) com filtros globais e alertas | Teste visual com dados de demonstração |
| F62.4 | Lista de execuções com filtro, busca e exportação CSV; página da execução com as 12 seções, ajuste por ajuste, antes × depois e JSON bruto | Testes de componente e de ponta a ponta |
| F62.5 | Lista de PCs e detalhe com linha do tempo | Testes |
| F62.6 | Acessibilidade (teclado, contraste, leitores de tela) e uso no celular | Revisão `web-design-guidelines` sem pendência; Playwright em 390 px e 1280 px |

### F63 — Painel: análise e auditoria (2 semanas)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F63.1 | Página **Ajustes**: resultados, motivos, taxa de falha por hardware, Windows e versão, com drill-down | Testes com dados conhecidos |
| F63.2 | Página **Diagnóstico**: frequência, resolução, regras suspeitas | Testes |
| F63.3 | Página **Ganho**: GN-01 e IC por classe, grupo e jogo | Testes |
| F63.4 | Página **Erros**: agrupamento por assinatura (tipo + etapa + versão) | Testes |
| F63.5 | Página **Versões**: comparação N × N−1 | Testes |
| F63.6 | Página **Auditoria** e alertas: ajuste com falha em ≥ 2 PCs, regra suspeita, erro novo, regressão de versão; alerta opcional por webhook (Discord ou Telegram, configurado pelo usuário) | Testes de cada alerta |
| F63.7 | Exportação para `audit.ps1` e `lab-ingest.ps1` (evidência de campo, separada da evidência de laboratório) | Testes dos scripts com a exportação |

### F64 — Operação (1 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F64.1 | Configuração do túnel (Cloudflare e, como alternativa, Tailscale Funnel) por variáveis do `.env`; só `/v1/*` e `/health` públicos, painel atrás do Access | Teste do Caddy que nega `/api` sem login |
| F64.2 | Backup diário (`pg_dump` + `age` + `rclone`), com retenção de 30 dias e 12 meses | `server/scripts/restore-test.ps1` restaura num banco temporário e confere contagens |
| F64.3 | Heartbeat para o monitor externo e página de estado na Administração | Teste do agendador |
| F64.4 | `server/scripts/start.ps1`, `update.ps1` (com volta automática), `logs.ps1` | Testes com `-WhatIf` |
| F64.5 | `server/docs/OPERACAO.md`: deixar o PC sempre ligado, Docker no login, o que fazer quando cair, como migrar para uma VPS | Revisão |

### F65 — Segurança e LGPD (1 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F65.1 | Modelo de ameaças da seção 6 em `server/docs/SEGURANCA.md`, com o teste de cada defesa | Checklist OWASP ASVS nível 1 marcado |
| F65.2 | Varredura de dependências e de imagens na CI (`dotnet list package --vulnerable`, `npm audit`, varredura das imagens) | CI falha com vulnerabilidade alta |
| F65.3 | `docs/PRIVACIDADE.md` e `docs/BETA_TESTADOR.md` com o destino novo, retenção, exclusão e contato | Teste de texto da política |
| F65.4 | `audit_log` de toda ação do painel (login, exclusão, revogação, exportação) | Testes |

### F66 — Entrada em produção (0,5 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F66.1 | `server/docs/GO-LIVE.md`: domínio, túnel, `.env`, primeiro admin, segredos da CI `NOVAIS_SERVER_URL` e `NOVAIS_BETA_CODE`, build do exe | Roteiro revisado |
| F66.2 | Teste de ponta a ponta com o servidor local (Docker na CI): app falso envia, API grava, painel mostra | Playwright verde na CI |
| F66.3 | Desligar o receptor do Drive: remover o cliente do Apps Script do app e marcar `beta/drive-receiver` como arquivado | Testes; nenhum código morto |
| F66.4 | `docs/PROGRESSO.md` com "Parte 7 concluída em código" e `docs/PENDENCIAS_USUARIO.md` com P-14 a P-18 | — |

## 10. O que depende do usuário

| ID | O que fazer | Tempo | Destrava |
|---|---|---|---|
| P-14 | Registrar um domínio (por exemplo no registro.br) e criar uma conta Cloudflare, apontando o domínio para ela. Alternativa sem custo: conta Tailscale | 30 min a 1 dia (propagação de DNS) | URL fixa no exe, túnel, Access |
| P-15 | Docker Desktop iniciando no login e PC sem suspensão (roteiro em `OPERACAO.md`) | 20 min | Servidor 24 × 7 |
| P-16 | Conta no monitor externo e canal de alerta (e-mail, Telegram ou Discord) | 15 min | Saber quando o servidor cai |
| P-17 | Destino do backup externo (Google Drive, OneDrive ou outro) autorizado no `rclone` | 15 min | Backup fora de casa |
| P-18 | Criar o primeiro administrador do painel e guardar o TOTP | 5 min | Login no painel |
| P-13 | Código novo do beta nos segredos da CI | 5 min | Exe oficial enviando ao servidor |

O agente não registra domínio, não cria contas, não muda DNS, não instala serviços no Windows e não muda a energia do PC.

## 11. Riscos

| Risco | Efeito | Mitigação |
|---|---|---|
| PC de casa fora do ar | Relatórios atrasam | Fila de 30 dias no app; alerta; migração simples para VPS |
| URL do servidor muda | Exes antigos param de enviar | Domínio próprio desde o primeiro exe |
| Dados falsos de quem extraiu o código | Estatísticas poluídas | Token por instalação, revogação, limites, marcação de suspeitos |
| Disco do PC enche | Servidor para | Retenção, alerta de disco, volume de dados pequeno |
| Atualização quebra o banco | Perda de dados | Backup antes de toda atualização e volta automática |
| Painel exposto | Vazamento | Access + login próprio + TOTP + auditoria |

## 12. Condição de pronto

1. F58 a F66 com `✅C` na P7.2.
2. `docker compose up` sobe banco, API, painel e backup; `/health` verde; testes do servidor com Postgres real na CI.
3. Um relatório enviado pelo app (servidor falso nos testes e Docker local no teste de ponta a ponta) aparece no painel com as
   12 seções e entra nas estatísticas de ajuste, diagnóstico, ganho e erro.
4. Nenhuma credencial no repositório; segredos só em `.env` local e na CI; varredura de segredos verde.
5. Painel com login em duas camadas, acessível, responsivo, revisado com `web-design-guidelines` e testado com Playwright.
6. Backup com restauração testada; alerta de servidor fora configurável.
7. Base coletiva e relatório de erros servidos pela mesma API; P-07 encerrado.
8. Receptor do Drive desligado no app.
9. Testes verdes, 0 avisos, mínimos de cobertura e mutação, CI verde, PRs mesclados, nenhum branch de trabalho sobrando.
