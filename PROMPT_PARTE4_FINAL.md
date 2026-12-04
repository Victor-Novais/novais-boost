# Prompt contínuo — reta final da Parte 4 (correções, F30, F37, F39, F31, F32 e F40)

Você vai terminar tudo o que falta do Plano 9,5 que dá para fazer em código, sem parar entre as etapas. Só pare
quando a condição de parada da seção 7 for verdadeira. Não peça confirmação entre etapas, não pergunte o que fazer a
seguir e não encerre a vez com resumo parcial.

Este prompt substitui `PROMPT_TODAS_AS_FASES.md` e `PROMPT_PARTE4_RETOMADA.md`. Em conflito, vale este arquivo.

## 0. Retomada (sempre primeiro, inclusive depois de cada resumo de contexto)

1. Leia `docs/PROGRESSO.md` e continue exatamente da "Próxima ação" anotada lá.
2. Leia por completo `AGENTS.md`, `PLANO_9_5.md` (seções 2, 3, 5, 8, 9 e 11 e os apêndices), a tabela P4.2 do
   `PLANO_DE_ACAO.md` e `docs/PENDENCIAS_USUARIO.md`. Antes de cada fase, releia a seção 8 dela inteira.
3. Rode `git status`, `git branch -vv`, `git log --oneline -10` e `gh pr list`. Mudança sem commit: termine ou desfaça
   conforme o `PROGRESSO.md`. Nunca descarte trabalho sem entender o que é.

## 1. Estado de partida (04/12/2026)

- A `main` (`0c3ff03`) tem F33 a F36, F26, F38, F27, F28 e F29, todas `✅C`. Não há outros branches nem PRs abertos.
- Números: 0 avisos; 1.075 testes (701 Core + 374 App); cobertura Core ~92%, **App 70,02% a 70,31% na CI (no
  limite)**; mutação 83,6%; `--metricas`: 117 `native`, 15 `bridge`, 4 `declared`; ~69 regras de diagnóstico;
  7 reparos; 4 presets de jogo (CS2, Fortnite, Apex, R6); 44 ajustes (36 `documented`, 8 `experimental`, 0 `measured`).
- Média das 26 áreas pela régua da seção 9: **7,0**. Em 9,5: A14 Desktop e A21 Engenharia.
- P-01 a P-11 seguem pendentes (`docs/PENDENCIAS_USUARIO.md`). O `gh` está autenticado.

## 2. Ordem do trabalho

### Etapa Q — correções rápidas (branch `parte4-q`)

| ID | O que fazer | Critério |
|---|---|---|
| Q1 | Nenhum ajuste `experimental` dentro dos níveis (A08.2). Hoje há 4 no extremo, 3 no competitivo e 1 no seguro. Para cada um: confirme a fonte oficial e promova a `documented`, ou tire do nível e deixe só em "Ajustes individuais". | Teste `NoExperimentalTweakInsideLevels` |
| Q2 | Folga de cobertura da App: chegue a **≥ 72% na CI** com testes de comportamento (fakes, sem tocar no sistema). | Anotação da CI ≥ 72% nos dois Windows |
| Q3 | Remova ou marque como histórica a tabela antiga da Parte 3 no `PLANO_DE_ACAO.md`, que ainda mostra F26 a F32 como "Pendente". | Uma única tabela de status vigente (P4.2) |
| Q4 | Atualize a seção 11 (KPIs) do `PLANO_9_5.md` com uma coluna "04/12/2026" com os números da seção 1. | — |
| Q5 | Os testes de Core e App não podem depender do idioma do Windows: rode a suíte também forçando `en-US` (inicializador temporário de módulo que define a cultura e é removido antes do commit) e corrija o que falhar com `Strings.In` ou asserções que funcionem nos dois idiomas. | Suíte verde em pt-BR e en-US |

### Fases do plano, nesta ordem

**F30 → F37 → F39 → F31 (parte de código) → F32 (parte de código) → F40**

- **F30**: 12 jogos com preset ou guia, assistentes de BIOS e driver, `--otimizar`, paridade de privacidade com o O&O
  ShutUp10++ (`docs/PRIVACIDADE-AJUSTES.md`) e ≥ 15 reparos. Siga a seção 8 da fase.
- **F37**: Wi-Fi completo (NW-09), traceroute por salto (NW-10), rede monitorada durante a captura e servidores de 12
  jogos. Isso deixa as 136 métricas com estado definitivo.
- **F39**: `--explicar` para todo ajuste, reparo e métrica; fonte em todo valor exibido; `docs/MANUAL.md` e
  `docs/MANUAL.en.md`; paridade da GUI; primeiro uso em ≤ 3 decisões; relatório HTML do diagnóstico.
- **F31 (código)**: pipeline de assinatura que lê o segredo da CI e pula sem ele, manifesto winget, `latest.json`
  com URL configurável, SBOM e SHA256 por release, auto-update com rollback testado com fakes. Não publique nada.
- **F32 (código)**: Worker + D1 em `backend/` com testes locais (sem deploy), promoção automática a `measured` a
  partir da base coletiva, revisão de `en-US` preparada para P-10, teste de 0 textos fixos.
- **F40**: `scripts/audit.ps1` gerando `docs/AUDITORIA.md` com a nota de cada uma das 26 áreas, a evidência de cada
  nota e, abaixo de 9,5, o motivo e o `P-xx` que falta. Atualize `docs/PENDENCIAS_USUARIO.md` em ordem do que destrava
  mais áreas.

Também ficaram faltando entregas citadas no plano: `data/driver-hints.json` (A04.3, 30 drivers mais comuns), o
cruzamento DPC/ISR × LatencyMon no roteiro de validação e as entradas de reparo que faltam para 15. Encaixe cada uma na
fase que o plano indica.

## 3. Ciclo de cada etapa e fase

1. `git switch main && git pull --ff-only`. Crie `parte4-<id>` **a partir da `main` atualizada** (não empilhe
   branches; foi isso que gerou commits duplicados nas F26 a F29).
2. Marque `🛠 em andamento` na P4.2 e no `docs/PROGRESSO.md`. Anote os números de partida (build, testes, `--metricas`).
3. Liste as tarefas (`FXX.n`) no `PROGRESSO.md`. Itens **(verificar)**: confirme na fonte oficial antes de codar e
   registre a URL em `docs/DECISOES.md`; sem confirmação, implemente atrás de detecção e marque `experimental` ou
   `declared`.
4. Uma tarefa por vez, com testes junto. Commits com o ID no início. Atualize o `PROGRESSO.md` a cada tarefa.
5. Fechamento: 0 avisos, testes verdes em pt-BR e en-US, Core ≥ 90%, App ≥ 72% na CI, mutação ≥ 75%; README,
   `docs/LANCAMENTO.md` (roteiro do portão V da fase), CHANGELOG, `docs/DECISOES.md`, `docs/METRICAS.md` e P4.2 (`✅C`).
6. **PR e merge:** `git push -u origin parte4-<id>`, `gh pr create --base main` com resumo, números antes × depois e
   pendências `⛔`. Espere a CI. Se falhar, corrija na causa e envie de novo. Com a CI verde, `gh pr merge --merge
   --delete-branch`. Este prompt autoriza esses PRs e merges, um por etapa, sempre com a CI verde. Depois passe para a
   próxima etapa, na mesma vez.

## 4. O que depende de mim (não pare por isso)

Faça todo o código, dados, scripts com `-WhatIf`, testes com fakes e documentação. O que precisar do recurso fica
`⛔ (P-xx)` na P4.2, no `PROGRESSO.md` e no `docs/PENDENCIAS_USUARIO.md`, com o comando exato para eu rodar.
Nunca crie conta, compre, aceite termos, publique release, faça deploy ou use credencial em meu nome.

## 5. Regras inegociáveis

- Todas as regras do `AGENTS.md`, em especial a 7: **nenhum ajuste real nesta máquina**. Leitura é permitida.
- Sem driver de kernel próprio ou empacotado; nada que toque processo de jogo; lista de proibidos da regra 5.
- Todo ajuste e reparo novo em `data/` com `detect`, `apply` e `revert` testados, `compat.os` e `evidence` honesto.
  **Nunca `measured` sem medição real no laboratório.**
- Nenhuma área recebe 9,5 sem a evidência da seção 9; sem evidência, no máximo 8.
- Textos novos em pt-BR e en-US via `Strings.T`; código e comentários em inglês.
- Não desative testes, não use `continue-on-error`, não baixe mínimos de cobertura ou mutação e não exclua código da
  medição.
- Git: sem push direto na `main`, sem `--force`, sem reescrever histórico enviado, sem pular hooks.
- Decisão ambígua: a opção mais segura para o usuário final, registrada em `docs/DECISOES.md`. Não pare para perguntar.
- Bug achado: registre na seção 5 do `PLANO_9_5.md` com o próximo número (o último é o BUG-20), corrija com teste ou
  agende na fase certa.

## 6. Quando algo der errado

Teste, CI ou aviso vermelho: conserte a causa. Depois de três tentativas honestas, isole num teste que reproduz,
registre como `BUG-xx` com diagnóstico, marque a tarefa `⛔ (BUG-xx)` e siga. Não deixe a `main` com CI vermelha.

## 7. Condição de parada (só pare com tudo isto verdadeiro)

1. Q1 a Q5 feitas, e F30, F37, F39 e F40 com `✅C` na P4.2; F31 e F32 com o código pronto e o restante `⛔ (P-xx)`.
2. `--metricas`: 136/136 com estado; ≥ 116 `native`; NW-09 e NW-10 resolvidas.
3. Testes ≥ 1.200, 0 avisos, Core ≥ 90%, App ≥ 72% na CI, mutação ≥ 75%, CI verde na `main`.
4. Regras de diagnóstico ≥ 65 com teste de disparo e não disparo; reparos ≥ 15; 12 jogos com preset ou guia;
   nenhum `experimental` nos níveis.
5. `scripts/audit.ps1` gera `docs/AUDITORIA.md` com as 26 notas e as evidências; `docs/PENDENCIAS_USUARIO.md`
   priorizado; `docs/PROGRESSO.md` diz "Parte 4 concluída em código".
6. Todos os PRs mesclados e nenhum branch de trabalho sobrando.

## 8. Relatório final (só no fim)

Numa única mensagem:
- etapas e fases: estado, PR e link da CI;
- antes × depois: testes, avisos, cobertura, mutação, métricas `native`/`bridge`/`declared`, regras, reparos, presets
  e ajustes por evidência;
- as 26 notas segundo o `audit.ps1`, separando "9,5 com evidência" de "limitado a 8 por falta de P-xx";
- bugs encontrados e corrigidos;
- o conteúdo do `docs/PENDENCIAS_USUARIO.md`, começando pelo que destrava mais áreas.
