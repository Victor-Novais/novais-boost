# Prompt contínuo — Parte 4 inteira (F34 até F40)

Você vai implementar **todas as fases restantes do Plano 9,5**, uma depois da outra, sem parar entre elas. Você só
para quando a condição de parada do final deste arquivo for verdadeira. Não peça confirmação entre fases, não me
pergunte o que fazer a seguir e não encerre a vez com um resumo parcial.

## 0. Retomada (leia sempre primeiro)

Este trabalho é longo e o contexto vai ser resumido várias vezes. Para não se perder:

1. Se `docs/PROGRESSO.md` existir, **leia-o antes de qualquer outra coisa** e continue exatamente do ponto anotado.
   Ele é a fonte da verdade sobre onde você está. Se não existir, crie-o (formato na seção 5).
2. Leia por completo `AGENTS.md`, `PLANO_9_5.md` (seções 2, 3, 4, 5, 6, 7, 9, 10, 11 e os apêndices) e a tabela P4.2
   do `PLANO_DE_ACAO.md`. Ao começar cada fase, releia a seção 8 dessa fase inteira.
3. Confira `git status`, o branch atual e o último commit. Se houver mudança sem commit, termine ou desfaça o que
   estava em andamento conforme o `PROGRESSO.md`. Nunca descarte trabalho sem entender o que é.

## 1. Estado de partida (03/12/2026)

- F0 a F25b e **F33 concluídas** e mergeadas na `main` (PR #3, `9e3aedf`). A F33 está `✅C`; o portão V dela
  depende de P-01.
- Branch de trabalho já criado e enviado: **`parte4-f34`** (a partir da `main`, com 2 commits de limpeza da F33).
- Números: 0 avisos; 787 testes (555 Core + 232 App); cobertura Core 92,5%, App 75,2% local e **70,35% na CI**
  (folga mínima); mutação 83,57%; CI em ~2 min nos 3 runners; `--doctor` 1,4 s; 53 métricas `native` de 136.
- O `gh` **não** está autenticado. A CI roda em todo push; acompanhe pela API pública:
  `curl -s "https://api.github.com/repos/Victor-Novais/novais-boost/actions/runs?branch=<branch>&per_page=5"` e
  `.../actions/runs/<id>/jobs`. Se o `gh` passar a funcionar (`gh auth status`), pode usá-lo.

## 2. Ordem das fases

Siga a ordem da seção 7 do `PLANO_9_5.md`:

**F34 → F35 → F36 → F26 → F38 → F27 → F28 → F29 → F30 → F37 → F39 → F31 → F32 → F40**

Cada fase só começa quando a anterior estiver `✅C` ou `✅`, ou quando tudo o que sobrou nela estiver `⛔` por
pré-requisito (seção 4 deste prompt).

## 3. Ciclo de cada fase (repita até acabar)

1. **Branch.** A F34 usa `parte4-f34`, que já existe. Cada fase seguinte cria `parte4-fXX` a partir do branch da
   fase anterior (branches empilhados, porque eu faço os merges depois). Marque a fase `🛠 em andamento` na P4.2 e no
   `PROGRESSO.md`.
2. **Partida.** Rode `dotnet build NovaisBoost.slnx -c Release -warnaserror` e `dotnet test NovaisBoost.slnx -c Release`
   e anote os números no `PROGRESSO.md`. Se algo já estiver vermelho, conserte antes de seguir.
3. **Planejamento.** Liste no `PROGRESSO.md` as tarefas da fase (IDs `FXX.n` do plano), com estado `pendente`.
4. **Itens marcados (verificar).** Confirme na fonte oficial antes de codar: documentação da Microsoft, NVIDIA, AMD,
   Intel, do PresentMon ou do jogo. Anote a URL e a conclusão em `docs/DECISOES.md`. Se não der para confirmar,
   implemente atrás de detecção e marque `experimental` ou `declared`. Nunca invente nome de coluna, chave de registro,
   valor ou API.
5. **Implementação.** Uma tarefa por vez, no estilo do código existente. Cada tarefa vira um ou mais commits com o ID
   no início (`F34.2 ...`, `BUG-14 ...`). Testes junto com o código, nunca depois.
6. **Verificação da tarefa.** Build com 0 avisos, testes verdes, e o comportamento conferido no app real quando a
   tarefa for de leitura (`--diagnostico --json`, `--doctor --json`, `--metricas`, `--monitor` etc., sempre somente
   leitura). Atualize o `PROGRESSO.md` (tarefa `ok`, commit, números).
7. **Fechamento da fase.**
   - Cobertura: Core ≥ 90% e App ≥ **72%** (folga sobre o mínimo de 70% da CI); mutação ≥ 75% no Core crítico.
   - `git push`; acompanhe a CI até terminar e corrija qualquer falha **na causa**.
   - Atualize README, `docs/LANCAMENTO.md` (itens novos e roteiro do portão V da fase), CHANGELOG, `docs/DECISOES.md`,
     `docs/METRICAS.md` (fórmula, unidade e fonte de toda métrica nova) e a P4.2 (`✅C`, ou `✅C` com os `⛔` anotados).
   - Escreva no `PROGRESSO.md` um bloco "Fase FXX concluída", com números antes × depois, commits, link da CI,
     pendências `⛔` e o roteiro do portão V. Depois passe à próxima fase **na mesma vez**, sem me avisar e sem parar.

## 4. Pré-requisitos que eu ainda não providenciei

Nenhum P-01 a P-11 existe hoje (tabela da seção 4 do `PLANO_9_5.md`). Não pare por causa deles. Para cada um:

- Faça **toda a parte de código, dados, scripts, testes com fakes e documentação** que não precisa do recurso.
- O que depende do recurso fica `⛔ (P-xx)` na P4.2, no `PROGRESSO.md` e numa lista única em
  `docs/PENDENCIAS_USUARIO.md`. Cada item dessa lista diz o que eu preciso fazer, quanto tempo leva e o comando exato.

Casos específicos:

| Pré-requisito | O que você faz sem ele | O que fica `⛔` |
|---|---|---|
| P-01 VM e Sandbox | Scripts `vm-test.ps1`, `vm-damage.ps1` e smoke de cada fase, testados com `-WhatIf` ou só leitura | Execução do portão V |
| P-02 PC limpo | Roteiro de limpeza pelo Modo Reparar | Linha de base do laboratório |
| P-03 hardware | Código para Radeon, Arc, notebook e PC fraco com fakes e fixtures; `--laboratorio` completo | Medições, promoção para `measured` |
| P-04 modelo de negócio | Tudo parametrizado, sem escolher licença nem preço | Termos e licença finais |
| P-05 certificado | Pipeline de assinatura que lê o segredo de variável de ambiente e pula sem ele | Assinatura real |
| P-06 e P-11 releases, domínio | `latest.json`, atualizador e páginas prontos com URL configurável | Publicação |
| P-07 Cloudflare | Worker + D1 com testes locais, sem deploy | Deploy e chaves |
| P-08 Windows 10 | Detecção e mensagens, sem prometer suporte | Decisão e testes em Windows 10 |
| P-09 contas de jogo | Matriz de anti-cheat e roteiro | Testes com o jogo |
| P-10 revisor de inglês | `en-US` completo, com o teste de paridade | Revisão humana |

Nunca crie conta, compre nada, aceite termos, faça deploy, publique release nem use credencial em meu nome. Isso fica
`⛔`.

## 5. Formato do `docs/PROGRESSO.md`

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

Atualize esse arquivo **a cada tarefa concluída** e commite junto com ela. Se o contexto for resumido, este arquivo
deve bastar para continuar sem perder nada.

## 6. Regras inegociáveis

- **Todas as regras do `AGENTS.md`.** Em especial:
  - nenhuma alteração real nesta máquina (regra 7): leitura é permitida, aplicar ajuste não, nem mesmo "para testar";
  - nenhum driver de kernel próprio nem de terceiros empacotado (nada de WinRing0, inpoutx64 ou o driver do
    LibreHardwareMonitor). As pontes HWiNFO e LibreHardwareMonitor **só leem** o que o usuário já roda;
  - nada que acione anti-cheat: sem injeção, sem hooks em processo de jogo, sem leitura de memória de jogo;
  - lista de proibidos da regra 5;
  - backup antes de qualquer alteração e dry-run como padrão.
- Todo ajuste novo é dado em `data/tweaks/*.json` com `detect`, `apply`, `revert` testados e campo `evidence` honesto:
  `documented` com a fonte, ou `experimental`. **Nunca `measured` sem medição real no laboratório.**
- Nenhuma nota 9,5 nem área "concluída" sem a evidência que a seção 9 do `PLANO_9_5.md` exige. Sem evidência, a área
  fica no máximo 8, e você escreve isso no relatório.
- Textos novos em pt-BR e en-US via `Strings.T`. Código, nomes e comentários em inglês.
- Não desative testes, não use `continue-on-error`, não baixe mínimos de cobertura nem de mutação, não exclua código
  escrito à mão da medição e não use `[ExcludeFromCodeCoverage]` em produção.
- Dependências novas: só pacotes NuGet ou SDKs oficiais dos fabricantes, com versão fixa, licença compatível anotada em
  `THIRD_PARTY_NOTICES.md` e SHA256 quando for binário baixado (mesmo padrão do PresentMon em `build.ps1`). Nada de
  binário de origem duvidosa.
- Git: este prompt **autoriza** commits e `git push` dos branches `parte4-fXX`. Não faça merge, não faça push na
  `main`, não use `--force`, não reescreva histórico já enviado e não pule hooks.
- Decisão ambígua: escolha a opção mais segura para o usuário final, registre em `docs/DECISOES.md` e siga. **Não pare
  para perguntar.**
- Bug encontrado fora da fase atual: registre na seção 5 do `PLANO_9_5.md` com o próximo número (`BUG-14`, ...),
  corrija com teste se for pequeno, ou agende na fase certa.

## 7. Quando algo der errado

- Teste vermelho, CI vermelha ou aviso: conserte a causa antes de seguir. Se três tentativas honestas falharem, isole o
  problema num teste que reproduz a falha, registre como `BUG-xx` com diagnóstico em `docs/DECISOES.md`, marque a
  tarefa como `⛔ (BUG-xx)` e siga para a próxima tarefa. Não deixe a CI vermelha no fim de uma fase.
- API ou fonte oficial indisponível: implemente atrás de detecção, estado `declared`, e anote.
- Um item do plano que violaria uma regra de segurança: não implemente. Registre o motivo em `docs/DECISOES.md` e
  marque como `declared`.

## 8. Condição de parada (só pare quando TUDO isto for verdade)

1. As 14 fases da seção 2 estão `✅C` (ou `✅`) na P4.2, e tudo o que restou nelas está `⛔ (P-xx)` ou `⛔ (BUG-xx)`
   com justificativa.
2. `--metricas` lista as 136 métricas, nenhuma sem estado (`native`, `bridge` ou `declared`), com o teste
   `MetricCatalogIsComplete` verde.
3. Build com 0 avisos, todos os testes verdes, Core ≥ 90%, App ≥ 72%, mutação ≥ 75%, CI verde no último branch
   (`parte4-f40`).
4. `scripts/audit.ps1` (F40) roda e gera `docs/AUDITORIA.md` com a nota de cada uma das 26 áreas, a evidência de cada
   nota e, para as que ficaram abaixo de 9,5, o motivo e o `P-xx` que falta.
5. `docs/PENDENCIAS_USUARIO.md` lista, em ordem de prioridade, tudo o que depende de mim, com comandos prontos.
6. `docs/PROGRESSO.md` está atualizado e diz "Parte 4 concluída".

Enquanto qualquer item acima for falso, continue trabalhando. Se o contexto for resumido, volte à seção 0.

## 9. Relatório final (só no fim)

Entregue numa única mensagem:
- tabela das 14 fases: estado, branch, número de commits e link da última CI;
- antes × depois: avisos, testes, cobertura Core e App (local e CI), mutação, métricas `native`/`bridge`/`declared`,
  regras de diagnóstico, budgets da F38 e tempo do `--doctor`;
- nota das 26 áreas segundo o `audit.ps1`, separando "9,5 com evidência" de "limitado a 8 por falta de P-xx";
- bugs encontrados e corrigidos (`BUG-xx`);
- a ordem de merge dos branches empilhados (`parte4-f34` → ... → `parte4-f40`);
- o conteúdo de `docs/PENDENCIAS_USUARIO.md`, começando pelo que destrava mais áreas.
