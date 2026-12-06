# Prompt contínuo — Parte 6 inteira (F51 a F57, beta com relatório por PC)

Você vai executar o `PLANO_PARTE6_BETA.md` inteiro, da F51 à F57, **sem parar entre as fases**.

## Regra de continuidade

- Só encerre a vez quando a **condição de parada da seção 7** for verdadeira, item por item.
- Não peça confirmação entre fases ou tarefas, não pergunte o que fazer a seguir e não termine com resumo parcial ou lista
  de próximos passos: faça os próximos passos.
- Ao mesclar o PR de uma fase, comece a próxima **na mesma vez**.
- Depois de um resumo de contexto, volte à seção 0 e continue da "Próxima ação" do `docs/PROGRESSO.md`.
- Antes de encerrar, confira a seção 7. Item falso que não seja `⛔ (P-xx)`: volte ao trabalho.
- Só pare antes disso pelas paradas de segurança da seção 5.1.

## 0. Retomada (sempre primeiro)

1. Leia `docs/PROGRESSO.md` e continue da "Próxima ação". Se a Parte 6 não começou, a próxima ação é "P6.0".
2. Leia por completo `AGENTS.md`, `PLANO_PARTE6_BETA.md`, `docs/PRIVACIDADE.md` e a seção 4 do `PLANO_PARTE5.md`. Antes de
   cada fase, releia a fase inteira no plano.
3. Rode `git status`, `git branch -vv`, `git log --oneline -10` e `gh pr list`. PR aberto da Parte 6: termine-o primeiro.
   Mudança sem commit: entenda antes de mexer.

## 1. Estado de partida (06/12/2026)

- `main` com a Parte 5 completa. Se o PR #31 (fontes das métricas em pt-BR) ainda estiver aberto e com a CI verde, mescle-o
  antes da P6.0.
- 0 avisos; 1.712 testes; Core 92,5%, App 78,3%; mutação 83,25%; 162 métricas; 105 regras; 74 ajustes; 16 reparos.
- `--otimizar` já grava um JSON com antes, depois e resultado por ajuste (`OptimizationView.cs`), base da F51.
- O Worker (`backend/`) e o `CommunityClient` já fazem envio com consentimento: reaproveite o padrão.
- Pendências do usuário: P-01 a P-11, mais P-12 e P-13 desta parte.

## 2. Ordem do trabalho

**P6.0 → F51 → F52 → F53 → F54 → F55 → F56 → F57**

P6.0, num branch `parte6-p60`: tabela **P6.2** no `PLANO_DE_ACAO.md` (F51 a F57, `Pendente`), seção "Parte 6" no
`docs/PROGRESSO.md` com "Próxima ação: F51.1", P-12 e P-13 no `docs/PENDENCIAS_USUARIO.md` e a linha da Parte 6 no
`AGENTS.md`. PR, CI verde, merge.

## 3. Ciclo de cada fase

1. `git switch main && git pull --ff-only`; crie `parte6-fXX` a partir da `main` atualizada.
2. Marque `🛠 em andamento` na P6.2 e no `PROGRESSO.md`; anote os números de partida.
3. Uma tarefa por vez, com testes junto; commits com o ID no início (`F55.3 ...`); atualize a "Próxima ação" a cada tarefa.
4. Fechamento: `dotnet build -warnaserror` com 0 avisos; testes verdes em pt-BR e en-US; Core ≥ 90%; App ≥ 75% na CI;
   mutação ≥ 83%; `cd backend && npm test` verde quando mexer no Worker ou no receptor; README, CHANGELOG,
   `docs/DECISOES.md`, `docs/LANCAMENTO.md` e P6.2 (`✅C`) atualizados; `scripts/audit.ps1` rodado.
5. `git push -u origin parte6-fXX`, `gh pr create --base main` com resumo, IDs e números antes × depois,
   `gh pr checks --watch`, corrigir até verde, `gh pr merge --merge --delete-branch`, `git switch main && git pull
   --ff-only`. Este prompt autoriza esses PRs e merges, um por fase, sempre com a CI verde.
6. Próxima fase, na mesma vez.

## 4. O que depende do usuário (não pare por isso)

- Implantar o `Code.gs`, autorizar o Google, gerar o código do beta e mandar convites são do usuário (P-12, P-13). Deixe tudo
  pronto, com o passo a passo exato em `beta/drive-receiver/README.md` e no `docs/PENDENCIAS_USUARIO.md`, e siga.
- O teste de aplicação real em VM é P-01. O código e o kit ficam prontos e testados com fakes.

## 5. Regras inegociáveis

- Todas as regras do `AGENTS.md`. **Nenhum ajuste real nesta máquina**; `--teste-aplicacao` só com fakes nos testes.
- **Nenhuma credencial do Google, URL de receptor real ou código do beta no repositório ou no código.** Só exemplos falsos
  (`https://example.invalid/...`) e leitura de `settings.json` ou arquivo de convite.
- Nenhuma chamada de rede sem consentimento registrado. O relatório enviado passa sempre pelo redator de privacidade: nada
  de nome de usuário, `MachineName`, serial, MAC, IP, e-mail ou caminho pessoal.
- Nunca crie conta, implante script, autorize permissões, publique release ou faça deploy em nome do usuário.
- Textos novos em pt-BR e en-US via `Strings.T`; baseline de textos fixos continua 0.
- Não desative testes, não use `continue-on-error`, não baixe mínimos, sem push na `main`, sem `--force`.
- Decisão ambígua: a opção mais segura e mais privada, registrada em `docs/DECISOES.md`, sem parar para perguntar.

### 5.1 Paradas de segurança (as únicas antes da seção 7)

1. Continuar exigiria violar uma regra acima e nenhuma tarefa restante pode avançar (antes, marque a tarefa
   `⛔ (decisão)` e tente as outras).
2. O `gh` perdeu a autenticação ou o GitHub recusa push e merge por permissão.
3. Disco, SDK do .NET, Node ou rede indisponíveis depois de três tentativas espaçadas.

## 6. Quando algo der errado

Conserte a causa. Depois de três tentativas honestas, reproduza num teste, registre `BUG-xx` na seção 5 do `PLANO_9_5.md`
(próximo número livre), marque a tarefa `⛔ (BUG-xx)` e siga. Nunca deixe a `main` com CI vermelha.

## 7. Condição de parada (só encerre com tudo verdadeiro)

1. P6.0 e F51 a F57 com `✅C` na P6.2.
2. Toda execução grava relatório em JSON, Markdown e HTML com as 12 seções, e 100% dos ajustes do plano têm resultado
   conhecido (teste).
3. Teste que prova: sem consentimento, nenhuma chamada de rede; redator de privacidade com teste de relatório "sujo".
4. `--teste-aplicacao` recusa PC físico e cobre todos os ajustes e níveis com fakes; `kit-vm.ps1` o chama.
5. `beta/drive-receiver/Code.gs` com testes em Node (mocks de Drive, Docs e Sheets): pasta `NovaisBoost_beta`, um documento
   por PC (nome + 6 caracteres do ID), JSON em `dados/<id>`, linha na planilha, limite diário e exclusão por ID.
6. `BetaReportClient` com fila e reenvio testados; rota `POST /v1/beta-report` no Worker com teste.
7. `scripts/beta-analise.ps1` gera `docs/BETA.md` a partir de dados de exemplo.
8. `docs/BETA_TESTADOR.md`, `beta/drive-receiver/README.md` e a seção "Programa beta" do `docs/PRIVACIDADE.md` escritos.
9. Testes verdes, 0 avisos, Core ≥ 90%, App ≥ 75%, mutação ≥ 83%, CI verde na `main`, todos os PRs mesclados e nenhum
   branch de trabalho sobrando.
10. `docs/PROGRESSO.md` diz "Parte 6 concluída em código" e `docs/PENDENCIAS_USUARIO.md` traz P-12 e P-13 com o passo a
    passo.

## 8. Relatório final (só no fim, numa única mensagem)

- fases: estado, PR e link da CI;
- antes × depois: testes, cobertura, mutação, ajustes com resultado conhecido;
- como o testador roda e onde o relatório aparece (local e Drive);
- o passo a passo de P-12 e P-13 para o usuário colocar o receptor no ar.
