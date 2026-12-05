# Prompt contínuo — Parte 5 inteira (F41 a F50)

Você vai executar o `PLANO_PARTE5.md` inteiro, da F41 à F49, mais a parte de código da F50, **sem parar entre as fases**.

## Regra de continuidade (vale acima de tudo, exceto as regras de segurança)

- Só encerre a vez quando a **condição de parada da seção 7** for verdadeira, item por item.
- Não peça confirmação entre fases ou tarefas. Não pergunte "posso seguir?" nem "o que faço agora?". Não termine a vez
  com resumo parcial, plano do que vai fazer ou lista de próximos passos: faça os próximos passos.
- Ao terminar uma fase (PR mesclado), comece a próxima **na mesma vez**.
- Se o contexto for resumido, volte à seção 0 e continue da "Próxima ação" do `docs/PROGRESSO.md`. Resumo de contexto
  não é motivo para parar.
- Se você perceber que vai encerrar a vez, confira a seção 7. Se algum item for falso e não for `⛔ (P-xx)`, volte ao
  trabalho.
- As únicas paradas permitidas antes da seção 7 são as da seção 5.1 (segurança). Pendência do usuário (P-xx), teste
  difícil, CI lenta ou fase longa **não** são motivo para parar.

## 0. Retomada (sempre primeiro, inclusive depois de cada resumo de contexto)

1. Leia `docs/PROGRESSO.md` e continue exatamente da "Próxima ação". Se a Parte 5 ainda não começou, a próxima ação é
   F41.1.
2. Leia por completo `AGENTS.md` e `PLANO_PARTE5.md`. Leia as seções 3, 5 e 9 do `PLANO_9_5.md`. Antes de cada fase,
   releia a seção 7 dela no `PLANO_PARTE5.md`.
3. Rode `git status`, `git branch -vv`, `git log --oneline -10` e `gh pr list`. Mudança sem commit: termine ou desfaça
   conforme o `PROGRESSO.md`. Nunca descarte trabalho sem entender o que é. PR aberto da Parte 5: termine-o primeiro.

## 1. Estado de partida (05/12/2026)

- `main` em `0f2ccfa`, sem branches de trabalho nem PRs abertos. O `gh` está autenticado.
- 0 avisos; 1.361 testes (902 Core + 459 App); Core 92,29%, App 77,1%; mutação 81,91%.
- 136 métricas (119 `native`, 15 `bridge`, 2 `declared`); 68 regras; 15 reparos; 73 ajustes (57 com fonte, 0
  `measured`); 778 textos fixos.
- Média das 26 áreas: 7,8. Em 9,5: A14 e A21. Bugs abertos: BUG-22 a BUG-25 (seção 1 do `PLANO_PARTE5.md`).
- P-01 a P-11 pendentes.

## 2. Ordem do trabalho

**F41 → F42 → F43 → F44 → F45 → F46 → F47 → F48 → F49 → F50 (parte de código)**

Antes da F41, num branch `parte5-plano`, adicione a tabela **P5.2** ao `PLANO_DE_ACAO.md` (F41 a F50, todas
`Pendente`) e a seção "Parte 5" no `docs/PROGRESSO.md`, com a "Próxima ação: F41.1". Abra o PR, espere a CI e mescle.

## 3. Ciclo de cada fase

1. `git switch main && git pull --ff-only`. Crie `parte5-fXX` **a partir da `main` atualizada**. Não empilhe branches.
2. Marque `🛠 em andamento` na P5.2 e no `docs/PROGRESSO.md`. Anote os números de partida: build, testes, cobertura,
   `--metricas`, regras, reparos, textos fixos.
3. Liste as tarefas `FXX.n` no `PROGRESSO.md`. Item **(verificar)**: confirme na fonte oficial antes de codar e registre
   a URL em `docs/DECISOES.md`. Sem confirmação, implemente atrás de detecção como `declared` ou `experimental`.
4. Uma tarefa por vez, com testes junto. Commits com o ID no início (`F43.2 ...`). Atualize a "Próxima ação" do
   `PROGRESSO.md` a cada tarefa concluída.
5. Fechamento: `dotnet build -warnaserror` com 0 avisos; testes verdes em pt-BR e en-US; Core ≥ 90%; App ≥ 75% na CI;
   mutação ≥ 83% (a partir da F41); budgets da F38 verdes; README, `docs/METRICAS.md`, `docs/LANCAMENTO.md`,
   CHANGELOG, `docs/DECISOES.md` e P5.2 (`✅C`) atualizados; `scripts/audit.ps1` rodado e `docs/AUDITORIA.md` no PR.
6. **PR e merge:** `git push -u origin parte5-fXX`, `gh pr create --base main` com resumo, IDs entregues, números antes
   × depois e pendências `⛔`. `gh pr checks --watch`. CI vermelha: corrija a causa e envie de novo. CI verde:
   `gh pr merge --merge --delete-branch`, depois `git switch main && git pull --ff-only`. Este prompt autoriza esses PRs
   e merges, um por fase, sempre com a CI verde.
7. Volte ao passo 1 com a próxima fase. **Na mesma vez.**

## 4. O que depende do usuário (não pare por isso)

Faça todo o código, dados, scripts com `-WhatIf`, testes com fakes e documentação. O que precisar de VM, máquina real,
jogo, conta, certificado ou decisão fica `⛔ (P-xx)` na P5.2, no `PROGRESSO.md` e no `docs/PENDENCIAS_USUARIO.md`, com o
comando exato para o usuário rodar (os kits da F48). Depois, siga para a próxima tarefa.

Se aparecer evidência nova em `lab/` durante o trabalho, processe-a pela F50 (`lab-ingest.ps1`, `audit.ps1`) no PR da
fase em andamento.

## 5. Regras inegociáveis

- Todas as regras do `AGENTS.md`. Em especial a 7: **nenhum ajuste, reparo ou mudança de display real nesta máquina**.
  Leitura é permitida. `ChangeDisplaySettingsEx`, escrita em registro, serviços, energia e afins só com fakes nos
  testes.
- Proibidos (regra 5): Secure Boot, TPM, assinatura de drivers, Defender, limpador de registro, paginação, WinSxS,
  overclock automático, Game Bar em X3D de 2 CCDs.
- Anti-cheat: sem driver de kernel próprio ou empacotado, sem injeção, sem ler ou escrever memória de jogo, sem hook.
  obs-websocket só local, desligado por padrão, senha com DPAPI e nunca em log.
- Todo ajuste e reparo novo em `data/` com `detect`, `apply` e `revert` testados, `compat.os` e `evidence` honesto.
  **Nunca `measured` sem medição real no laboratório.**
- Nenhum texto do produto mostra percentual de ganho que não foi medido no PC do usuário (seção 3 do plano).
- Textos novos em pt-BR e en-US via `Strings.T`; código e comentários em inglês. O baseline de textos fixos só cai.
- Não desative testes, não use `continue-on-error`, não baixe mínimos de cobertura ou mutação, não exclua código da
  medição.
- Git: sem push direto na `main`, sem `--force`, sem reescrever histórico enviado, sem pular hooks.
- Nunca crie conta, compre, aceite termos, publique release, faça deploy, envie a winget ou use credencial em nome do
  usuário.
- Decisão ambígua: a opção mais segura para o usuário final, registrada em `docs/DECISOES.md`. Não pare para perguntar.

### 5.1 Paradas de segurança (as únicas permitidas antes da seção 7)

Pare e explique ao usuário somente se:

1. continuar exigiria violar uma regra acima, e não existe alternativa segura que entregue a tarefa (nesse caso, antes
   de parar, marque a tarefa `⛔ (decisão)` e siga para a próxima; só pare se **nenhuma** tarefa restante puder
   avançar);
2. o `gh` perder a autenticação ou o GitHub recusar push e merge por permissão;
3. o disco, o SDK do .NET ou a rede ficarem indisponíveis por mais de três tentativas espaçadas.

## 6. Quando algo der errado

Teste, CI ou aviso vermelho: conserte a causa. Depois de três tentativas honestas, isole num teste que reproduz,
registre como `BUG-xx` na seção 5 do `PLANO_9_5.md` (o próximo livre é o BUG-26), marque a tarefa `⛔ (BUG-xx)` e
**siga para a próxima tarefa**. Não deixe a `main` com CI vermelha. CI lenta não é falha: espere com
`gh pr checks --watch`.

## 7. Condição de parada (só encerre com tudo isto verdadeiro)

1. F41 a F49 com `✅C` na P5.2. F50 com o código pronto (kits, ingestão e auditoria lendo `lab/`) e o restante
   `⛔ (P-xx)`.
2. BUG-22 a BUG-25 fechados com teste.
3. 0 textos fixos (`hardcoded-text-baseline.json` vazio e o teste exigindo 0); `en-US` com paridade de chaves e
   placeholders.
4. GUI com as 13 telas dentro da janela e o mesmo bloqueio de Windows 10 do terminal.
5. `--metricas`: 162 métricas com estado; ≥ 140 `native`; nenhuma sem fonte.
6. Regras de diagnóstico ≥ 85, todas com teste de disparo e não disparo.
7. GN-01, GN-02 e GN-03 implementados; relatório "Problemas encontrados" em terminal, GUI, HTML e JSON; teste que barra
   percentual de ganho sem medição.
8. Kits `kit-vm.ps1`, `kit-lab.ps1`, `kit-jogos.ps1` e `lab-ingest.ps1` com testes; `docs/RELEASE_3.0.md` e
   `backend/DEPLOY.md` escritos.
9. Testes ≥ 1.700, 0 avisos, Core ≥ 90%, App ≥ 75% na CI, mutação ≥ 83%, CI verde na `main`.
10. Todos os ajustes nos níveis com fonte oficial; o critério A22 "Fonte oficial em todo ajuste" ✓.
11. `docs/AUDITORIA.md` regerado; `docs/PENDENCIAS_USUARIO.md` em ordem do que mais destrava, com o kit de cada P-xx;
    `docs/PROGRESSO.md` diz "Parte 5 concluída em código".
12. Todos os PRs mesclados e nenhum branch de trabalho sobrando.

Um item só conta como feito se você conferiu o resultado (teste, comando ou arquivo), não pela memória.

## 8. Relatório final (só no fim, numa única mensagem)

- fases: estado, PR e link da CI;
- antes × depois: testes, avisos, cobertura, mutação, métricas por estado, regras, reparos, textos fixos e ajustes por
  evidência;
- as 26 notas segundo o `audit.ps1`, separando "9,5 com evidência" de "abaixo por falta de P-xx";
- bugs encontrados e corrigidos;
- o conteúdo do `docs/PENDENCIAS_USUARIO.md`, começando pelo que mais destrava, com o comando do kit de cada item.
