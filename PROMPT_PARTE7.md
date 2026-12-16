# Prompt contínuo — Parte 7 inteira (F58 a F66, servidor próprio de auditoria)

Você vai executar o `PLANO_PARTE7_SERVIDOR.md` (versão 2.1, servidor sob demanda) inteiro, da F58 à F66, **sem parar entre as fases**. A F67 (entrada
em produção) não é sua: ela é feita com o usuário presente, pelo roteiro `server/docs/GO-LIVE.md` que você escreve na F66.

Tudo fica neste repositório. A decisão de não dividir em três repositórios está na seção 1 do plano: não a reabra.

## Regra de continuidade

- Só encerre a vez quando a **condição de parada da seção 7** for verdadeira, item por item.
- Não peça confirmação entre fases ou tarefas, não pergunte o que fazer a seguir e não termine com resumo parcial ou lista
  de próximos passos: faça os próximos passos.
- Ao mesclar o PR de uma fase, comece a próxima **na mesma vez**.
- Depois de um resumo de contexto, volte à seção 0 e continue da "Próxima ação" do `docs/PROGRESSO.md`.
- Antes de encerrar, confira a seção 7. Item falso que não seja `⛔ (P-xx)`: volte ao trabalho.
- Só pare antes disso pelas paradas de segurança da seção 5.1.

## 0. Retomada (sempre primeiro)

1. Leia `docs/PROGRESSO.md` e continue da "Próxima ação". Se a Parte 7 não começou, a próxima ação é "P7.0".
2. Leia por completo `AGENTS.md`, `PLANO_PARTE7_SERVIDOR.md`, `docs/PRIVACIDADE.md` e a seção 4 do `PLANO_PARTE5.md`. Antes
   de cada fase, releia a fase inteira no plano.
3. Rode `git status`, `git branch -vv`, `git log --oneline -10` e `gh pr list`. PR aberto da Parte 7: termine-o primeiro.
   Mudança sem commit: entenda antes de mexer.
4. Nas fases F62 e F63 (painel), carregue antes as skills de front-end exigidas pelo `CLAUDE.md` do usuário:
   `frontend-design`, `impeccable` e `shadcn` antes do código; `web-design-guidelines` e `webapp-testing` antes de fechar.
5. Onde o plano fixa nome, rota, coluna, limite ou versão, use exatamente esse valor. Onde deixa uma escolha, decida pela
   opção mais segura e registre em `docs/DECISOES.md`.

## 1. Estado de partida (15/12/2026)

- `main` com a Parte 6 completa, o envio automático do beta para o receptor do Google Drive e o plano da Parte 7.
- O app já tem `RunReport` (12 seções, schema v1), redator de privacidade, consentimento único, ID da instalação, fila de 7
  dias, `--beta-status` e receptor embutido pela CI (`AssemblyMetadata`).
- `backend/` tem o Worker da base coletiva (nunca publicado, P-07), com testes em Node que servem de referência de regras.
- O Docker Desktop existe no PC do usuário, mas o servidor nunca rodou. O agente não sobe o servidor de produção.

## 2. Ordem do trabalho

**P7.0 → F58 → F59 → F60 → F61 → F62 → F63 → F64 → F65 → F66**

P7.0, num branch `parte7-p70`: tabela **P7.2** no `PLANO_DE_ACAO.md` (F58 a F67, `Pendente`; F67 é assistida), seção "Parte 7" no
`docs/PROGRESSO.md` com "Próxima ação: F58.1", P-14, P-16 a P-18 no `docs/PENDENCIAS_USUARIO.md` e a linha da Parte 7 no
`AGENTS.md`. PR, CI verde, merge.

## 3. Ciclo de cada fase

1. `git switch main && git pull --ff-only`; crie `parte7-fXX` a partir da `main` atualizada.
2. Marque `🛠 em andamento` na P7.2 e no `PROGRESSO.md`; anote os números de partida.
3. Uma tarefa por vez, com testes junto; commits com o ID no início (`F59.2 ...`); atualize a "Próxima ação" a cada tarefa.
4. Fechamento:
   - app: `dotnet build -warnaserror` com 0 avisos; testes verdes em pt-BR e en-US; Core ≥ 90%; App ≥ 75%; mutação ≥ 83%;
   - Contracts: cobertura ≥ 95%;
   - servidor: build sem avisos; testes com Postgres em contêiner; cobertura ≥ 85%; teste de desempenho verde;
   - painel: lint, typecheck, Vitest (≥ 80%), Playwright e axe verdes;
   - ponta a ponta (a partir da F65): Compose de teste + `fake-client.ps1` + Playwright verdes;
   - `docker compose -f server/deploy/compose.yaml config` sem erro;
   - README, CHANGELOG, `docs/DECISOES.md`, docs do `server/` e P7.2 (`✅C`) atualizados; `scripts/audit.ps1` rodado.
5. `git push -u origin parte7-fXX`, `gh pr create --base main` com resumo, IDs e números antes × depois,
   `gh pr checks --watch`, corrigir até verde, `gh pr merge --merge --delete-branch`, `git switch main && git pull
   --ff-only`. Este prompt autoriza esses PRs e merges, um por fase, sempre com a CI verde.
6. Próxima fase, na mesma vez.

## 4. O que depende do usuário (não pare por isso)

Domínio, conta Cloudflare ou Tailscale, DNS, túnel real, destino do backup, webhook opcional, primeiro administrador e
segredos da CI são do usuário (P-13, P-14 e P-16 a P-18). Deixe tudo pronto, com o passo a passo exato em
`server/docs/GO-LIVE.md`, `server/docs/OPERACAO.md` e `docs/PENDENCIAS_USUARIO.md`, marque `⛔ (P-xx)` e siga.

## 5. Regras inegociáveis

- Todas as regras do `AGENTS.md`. **Nenhum ajuste real nesta máquina.**
- **Nenhuma credencial real no repositório**: só `.env.example` com valores de exemplo (`example.invalid`, `troque-isto`).
  URL do servidor, códigos, senhas, tokens do túnel e chaves de backup ficam no `.env` local do usuário e nos segredos da CI.
- **O agente não cria contas, não registra domínio, não altera DNS, não abre túnel de produção, não instala serviços do
  Windows e não sobe o servidor de produção (o projeto Compose `novais`).** `docker compose` só em ambiente de teste (CI ou
  projeto temporário com nome próprio, derrubado ao fim).
- O app continua sem nenhuma chamada de rede sem consentimento; o redator roda no app e na API; a API não grava IP.
- O painel nunca fica acessível só com uma camada de login.
- Textos novos do app em pt-BR e en-US via `Strings.T`; textos do painel em pt-BR; código e comentários em inglês.
- Não desative testes, não use `continue-on-error`, não baixe mínimos, sem push na `main`, sem `--force`.
- Decisão ambígua: a opção mais segura e mais privada, registrada em `docs/DECISOES.md`, sem parar para perguntar.

### 5.1 Paradas de segurança (as únicas antes da seção 7)

1. Continuar exigiria violar uma regra acima e nenhuma tarefa restante pode avançar (antes, marque a tarefa
   `⛔ (decisão)` e tente as outras).
2. O `gh` perdeu a autenticação ou o GitHub recusa push e merge por permissão.
3. Disco, SDK do .NET, Node, Docker da CI ou rede indisponíveis depois de três tentativas espaçadas.

## 6. Quando algo der errado

Conserte a causa. Depois de três tentativas honestas, reproduza num teste, registre o próximo `BUG-xx` na seção 5 do
`PLANO_9_5.md` (o último é o BUG-35), marque a tarefa `⛔ (BUG-xx)` e siga. Nunca deixe a `main` com CI vermelha.

## 7. Condição de parada (só encerre com tudo verdadeiro)

Os 10 itens da seção 18 do `PLANO_PARTE7_SERVIDOR.md`, conferidos um a um no código, nos testes e na CI (não pela memória),
mais:

1. P7.0 e F58 a F66 com `✅C` na P7.2; F67 marcada `⛔ (P-13, P-14 e P-16 a P-18)` com o roteiro pronto.
2. `docs/DECISOES.md` com a decisão de um repositório e as escolhas feitas durante a execução.
3. Nenhum projeto Compose de teste ou contêiner de teste sobrando na máquina.

## 8. Relatório final (só no fim, numa única mensagem)

- fases: estado, PR e link da CI;
- como subir o servidor em casa, em ordem, com os comandos;
- o que cada página do painel responde;
- o passo a passo de P-13, P-14 e P-16 a P-18.
