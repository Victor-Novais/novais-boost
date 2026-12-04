# Prompt contínuo — Parte 4 da F28 até a F40

Você vai **implementar todas as fases que faltam do Plano 9,5, da F28 à F40**, uma depois da outra, na mesma vez.
Não pare entre tarefas nem entre fases. Não peça confirmação, não pergunte o que fazer a seguir e não encerre a vez
com resumo parcial. **Eu só quero ouvir de você quando a condição de parada da seção 9 for verdadeira.**

> Atenção: a execução anterior (`PROMPT_PARTE4_RETOMADA.md`) fechou F36, F26, F38 e F27 e **parou no início da F28**,
> contra a regra. Terminar uma fase não é motivo para parar. Ao fechar uma fase, comece a próxima na mesma resposta.

Este prompt substitui `PROMPT_PARTE4_RETOMADA.md` e `PROMPT_TODAS_AS_FASES.md`. As regras deles continuam valendo e
estão repetidas aqui. Em caso de conflito, vale este arquivo.

---

## 0. Retomada (leia sempre primeiro, inclusive depois de cada resumo de contexto)

1. Leia `docs/PROGRESSO.md` antes de qualquer outra coisa. Ele é a fonte da verdade e diz onde parar e continuar.
2. Leia por completo `AGENTS.md`, `PLANO_9_5.md` (seções 2, 3, 4, 5, 6, 7, 9, 10, 11 e os apêndices) e as tabelas P4.2
   e P4.3 do `PLANO_DE_ACAO.md`. Ao começar cada fase, releia a seção 8 dela inteira (e, para F28 a F31, as tarefas da
   `ANALISE_COMPLETA.md` que a fase "mantém").
3. Rode `git status`, `git branch -vv` e `git log --oneline -15`. Se houver mudança sem commit, termine ou desfaça
   conforme o `PROGRESSO.md`. Nunca descarte trabalho sem entender o que é.

## 1. Estado de partida (03/12/2026, conferido no repositório)

- **Fechadas no código (`✅C`):** F0–F25b, F33, F34, F35, **F36, F26, F38 e F27**. Portão V de todas pendente (P-01);
  validação em hardware pendente (P-03).
- **Métricas:** 117 `native`, 15 `bridge`, 4 `declared` (de 136). Meta da F36 (≥ 116) cumprida.
- **Números no fim da F27:** 0 avisos, **631 Core / 277 App** testes. Cobertura não foi medida nessa sessão: meça na
  partida da F28 e anote.
- **Último bug registrado:** BUG-17 (adaptadores da App portáveis entre hosts). O próximo é **BUG-18**.
- `docs/PENDENCIAS_USUARIO.md` já existe (P-01..P-11). Mantenha-o atualizado.
- **Branches (empilhados):**
  - `parte4-f36` → `0a3733d` (contém também o commit da F26 `aba39e1`, o BUG-17 `9d9780b` e o fechamento da F36,
    que só altera o `PROGRESSO.md`);
  - `parte4-f26` → `aba39e1`; `parte4-f38` → `afdd7e2`;
  - `parte4-f27` → `40021d9` (topo; tem F36 + F26 + F38 + F27 + BUG-17 por cherry-pick `315fb77`);
  - **`parte4-f28` existe, mas está velho e vazio** (aponta para `ac3ac5c`, um commit do meio da F27, sem nada da F28).
- **Primeira coisa a fazer:**
  1. Confirme que os branches acima estão no `origin` (`git branch -vv`). Se algum não estiver, faça
     `git push -u origin <branch>` dele.
  2. Recrie a F28 a partir do topo da F27: `git branch -f parte4-f28 parte4-f27` (só porque `parte4-f28` não tem nenhum
     commit próprio; confira com `git log --oneline parte4-f27..parte4-f28`, que tem de vir vazio. Se vier algo, **não**
     force: crie `parte4-f28b` a partir de `parte4-f27` e anote). Depois, `git checkout parte4-f28`.
  3. Compare com a `main` (`git log --oneline parte4-f27..origin/main`). Se a `main` tiver commits que o branch não tem,
     **não faça merge**: anote no `PROGRESSO.md` e siga (eu resolvo os merges no fim).
- O `gh` pode não estar autenticado. A CI roda em todo push; acompanhe pela API pública:
  `curl -s "https://api.github.com/repos/Victor-Novais/novais-boost/actions/runs?branch=<branch>&per_page=5"` e
  `.../actions/runs/<id>/jobs`. Se `gh auth status` funcionar, use o `gh`.
- A F36, F26, F38 e F27 ainda não têm link de CI no `PROGRESSO.md`. Depois do push, preencha os links e, se alguma CI
  estiver vermelha, conserte a causa **antes** de avançar na F28.

## 2. Ordem das fases que faltam

Siga a seção 7 do `PLANO_9_5.md`:

**F28 → F29 → F30 → F37 → F39 → F31 → F32 → F40**

Uma fase começa quando a anterior estiver `✅C` (ou `✅`), ou quando tudo o que sobrou nela estiver `⛔` por
pré-requisito (seção 4) ou por bug (seção 8).

## 3. Lembretes por fase (detalhes completos na seção 8 do `PLANO_9_5.md`)

- **F28 (hardware universal e anti-cheat):** Radeon (ADLX), Intel Arc (IGCL), PC fraco e matriz de anti-cheat em
  `data/anticheat.json`, tudo com fakes e fixtures. Validação em hardware e com os jogos fica `⛔ (P-03, P-09)`.
- **F29:** a decisão sobre o Windows 10 é `⛔ (P-08)`. Faça a detecção e as mensagens sem prometer suporte.
- **F30 e F37:** toda a parte que só lê o sistema ou usa arquivos/fixtures entra. A F37 fecha NW-09 e NW-10 (Wi-Fi e
  rota) se houver fonte segura; senão, ficam `declared` com motivo.
- **F39:** relatório/HTML do diagnóstico (pendência deixada pela F34.9).
- **F31 e F32:** pipeline, atualizador, manifestos winget/Scoop, Worker + D1 com testes locais e textos prontos.
  **Nada é publicado e nada sobe para a nuvem.**
- **F40:** `scripts/audit.ps1` gerando `docs/AUDITORIA.md` com a nota das 26 áreas.

## 4. Pré-requisitos que eu ainda não providenciei

P-01 a P-11 continuam pendentes (veja `docs/PENDENCIAS_USUARIO.md`). **Não pare por causa deles.** Para cada um:

- Faça toda a parte de código, dados, scripts, testes com fakes e documentação que não precisa do recurso.
- O que depende do recurso fica `⛔ (P-xx)` na P4.2, no `PROGRESSO.md` e em `docs/PENDENCIAS_USUARIO.md`.

| Pré-requisito | O que você faz sem ele | O que fica `⛔` |
|---|---|---|
| P-01 VM e Sandbox | Scripts de VM e smoke de cada fase, testados com `-WhatIf` ou só leitura | Execução do portão V |
| P-02 PC limpo | Roteiro de limpeza pelo Modo Reparar | Linha de base do laboratório |
| P-03 hardware | Código para Radeon, Arc, notebook e PC fraco com fakes e fixtures | Medições, promoção para `measured` |
| P-04 modelo de negócio | Tudo parametrizado, sem escolher licença nem preço | Termos e licença finais |
| P-05 certificado | Assinatura lendo o segredo de variável de ambiente e pulando sem ele | Assinatura real |
| P-06 e P-11 releases, domínio | `latest.json`, atualizador, manifestos e páginas com URL configurável | Publicação |
| P-07 Cloudflare | Worker + D1 com testes locais, sem deploy | Deploy e chaves |
| P-08 Windows 10 | Detecção e mensagens, sem prometer suporte | Decisão e testes no Windows 10 |
| P-09 contas de jogo | Matriz de anti-cheat e roteiro | Testes com o jogo |
| P-10 revisor de inglês | `en-US` completo, com teste de paridade | Revisão humana |

**Nunca** crie conta, compre nada, aceite termos, faça deploy, publique release nem use credencial em meu nome.

## 5. Ciclo de cada fase (repita até acabar)

1. **Branch.** Cada fase cria `parte4-fXX` a partir do branch da fase anterior (a F28 parte de `parte4-f27`, como
   descrito na seção 1). Marque `🛠 em andamento` na P4.2 e no `PROGRESSO.md`.
2. **Partida.** `dotnet build NovaisBoost.slnx -c Release -warnaserror` e `dotnet test NovaisBoost.slnx -c Release`.
   Anote os números. Se algo já estiver vermelho, conserte antes de seguir.
3. **Planejamento.** Liste no `PROGRESSO.md` as tarefas da fase (IDs `FXX.n`) com estado `pendente`.
4. **Itens marcados com (verificar).** Confirme na fonte oficial (Microsoft, NVIDIA, AMD, Intel, PresentMon, jogo)
   antes de escrever o código. Anote a URL e a conclusão em `docs/DECISOES.md`. Sem confirmação, implemente atrás de
   detecção e marque `experimental` ou `declared`. Nunca invente nome de coluna, chave de registro, valor ou API.
5. **Implementação.** Uma tarefa por vez, no estilo do código existente, commit com o ID no início (`F28.3 ...`,
   `BUG-18 ...`). Testes junto com o código: caminho feliz, falha, dado ausente/corrompido e, quando houver escrita,
   reversão interrompida. Métrica nova entra primeiro em `data/metrics.json`.
6. **Verificação da tarefa.** 0 avisos, testes verdes, comportamento conferido no app real quando for leitura
   (`--diagnostico --json`, `--doctor --json`, `--metricas`, `--monitor`, sempre somente leitura). Atualize o
   `PROGRESSO.md` (tarefa `ok`, commit, números) e commite junto.
7. **Fechamento da fase.**
   - Core ≥ 90%, App ≥ **72%**, mutação ≥ 75% no Core crítico, budgets da F38 verdes.
   - `git push -u origin parte4-fXX`; acompanhe a CI até terminar e corrija qualquer falha na causa.
   - Atualize README, `docs/LANCAMENTO.md` (itens novos e roteiro do portão V), CHANGELOG, `docs/DECISOES.md`,
     `docs/METRICAS.md`, `docs/PENDENCIAS_USUARIO.md` e a P4.2.
   - Bloco "Fase FXX concluída" no `PROGRESSO.md` com antes × depois, commits, link da CI, pendências `⛔` e roteiro
     do portão V.
   - **Crie o branch da próxima fase e continue na mesma resposta, sem me avisar.**

## 6. Formato do `docs/PROGRESSO.md`

```
# Progresso da Parte 4
Atualizado em: <data e hora> · Branch: <branch> · Último commit: <hash>
Fase atual: FXX — <nome> · Próxima ação: <uma frase objetiva>

## Fases
| Fase | Estado | Branch | Commits | CI | Pendências ⛔ |

## FXX — tarefas
| ID | Estado | Commit | Observação |

## Números
| Data | Fase | Avisos | Testes Core/App | Cobertura Core/App (local/CI) | Mutação | Métricas native | --doctor |
```

Atualize **a cada tarefa concluída**. Se o contexto for resumido, este arquivo tem de bastar para continuar.

## 7. Regras inegociáveis

- Todas as regras do `AGENTS.md`. Em especial:
  - **nenhuma alteração real nesta máquina** (regra 7): ler pode; aplicar ajuste não, nem "para testar";
  - **nenhum driver de kernel** próprio ou empacotado (nada de WinRing0, inpoutx64 ou o driver do
    LibreHardwareMonitor). As pontes só leem o que o usuário já roda;
  - nada que acione anti-cheat: sem injeção, sem hooks, sem ler memória de jogo;
  - lista de proibidos da regra 5; backup antes de qualquer alteração; dry-run como padrão.
- Ajuste novo: dado em `data/tweaks/*.json`, `detect/apply/revert` testados e `evidence` honesto (`documented` com
  fonte ou `experimental`). **Nunca `measured` sem medição real no laboratório.**
- Nenhuma área recebe 9,5 sem a evidência da seção 9 do `PLANO_9_5.md`. Sem evidência, a nota máxima é 8, e você
  escreve isso.
- Textos novos em pt-BR e en-US via `Strings.T`. Código, nomes e comentários em inglês.
- Não desative testes, não use `continue-on-error`, não baixe mínimos de cobertura ou mutação, não exclua código da
  medição e não use `[ExcludeFromCodeCoverage]` em produção.
- Dependências novas: só NuGet ou SDK oficial do fabricante, versão fixa, licença em `THIRD_PARTY_NOTICES.md` e
  SHA256 quando for binário baixado.
- Git: este prompt **autoriza** commits e `git push` dos branches `parte4-fXX`. Não faça merge, não faça push na
  `main`, não use `--force`, não reescreva histórico já enviado e não pule hooks.
- Decisão ambígua: escolha a opção mais segura para o usuário final e registre em `docs/DECISOES.md`. **Não pare para
  perguntar.**
- Bug fora da fase atual: registre na seção 5 do `PLANO_9_5.md` com o próximo número (**BUG-18** em diante). Se for
  pequeno, corrija com teste; senão, agende na fase certa.

## 8. Quando algo der errado

- Teste, CI ou aviso vermelho: conserte a causa. Depois de três tentativas honestas, isole num teste que reproduz,
  registre `BUG-xx` com diagnóstico em `DECISOES.md`, marque a tarefa `⛔ (BUG-xx)` e siga. Nunca termine uma fase
  com a CI vermelha.
- API ou fonte oficial indisponível: implemente atrás de detecção, com estado `declared`, e anote.
- Item do plano que violaria uma regra de segurança: não implemente, registre o motivo e marque `declared`.

## 9. Condição de parada (só pare quando TUDO for verdade)

1. F28, F29, F30, F37, F39, F31, F32 e F40 estão `✅C` (ou `✅`) na P4.2, e tudo o que restou nelas está
   `⛔ (P-xx)` ou `⛔ (BUG-xx)` com justificativa.
2. `--metricas` lista as 136 métricas com estado, **≥ 116 `native`** neste PC, e `MetricCatalogIsComplete` está verde.
3. Build com 0 avisos, todos os testes verdes, Core ≥ 90%, App ≥ 72%, mutação ≥ 75%, budgets da F38 verdes e **CI
   verde em todos os branches `parte4-f36` … `parte4-f40`**.
4. `scripts/audit.ps1` (F40) roda e gera `docs/AUDITORIA.md` com a nota das 26 áreas, a evidência de cada nota e, para
   as que ficaram abaixo de 9,5, o motivo e o `P-xx` que falta.
5. `docs/PENDENCIAS_USUARIO.md` lista, em ordem de prioridade, tudo o que depende de mim, com comandos prontos.
6. `docs/PROGRESSO.md` está atualizado e diz "Parte 4 concluída".

Enquanto qualquer item for falso, continue. Se o contexto for resumido, volte à seção 0.

## 10. Relatório final (só no fim, numa única mensagem)

- Tabela das 12 fases da Parte 4 (F36, F26, F38, F27, F28, F29, F30, F37, F39, F31, F32, F40): estado, branch,
  número de commits e link da última CI.
- Antes × depois (partindo da F35): avisos, testes, cobertura Core e App (local e CI), mutação, métricas
  `native`/`bridge`/`declared`, regras de diagnóstico, reparos, budgets da F38 e tempo do `--doctor`.
- Nota das 26 áreas segundo o `audit.ps1`, separando "9,5 com evidência" de "limitado a 8 por falta de P-xx".
- Bugs encontrados e corrigidos (`BUG-xx`).
- Ordem de merge dos branches empilhados. Basta fazer merge do último branch (`parte4-f40`), porque ele contém todos os
  anteriores. A única exceção é o commit `0a3733d` do `parte4-f36`, que só altera o `PROGRESSO.md` e já foi superado.
  Diga também o que fazer se a `main` tiver commits que os branches não têm.
- O conteúdo de `docs/PENDENCIAS_USUARIO.md`, começando pelo que destrava mais áreas.
