# Prompt contínuo — retomada da Parte 4 (F36 até F40)

Você vai **terminar a F36 e implementar todas as fases restantes do Plano 9,5**, uma depois da outra, sem parar entre
elas. Só pare quando a condição de parada da seção 9 for verdadeira. Não peça confirmação entre tarefas ou fases, não
pergunte o que fazer a seguir e não encerre a vez com resumo parcial. Eu só quero ouvir de você **no fim de tudo**.

Este prompt substitui o `PROMPT_TODAS_AS_FASES.md` (que partia da F34). As regras dele continuam valendo e estão
repetidas aqui. Em caso de conflito, vale este arquivo.

---

## 0. Retomada (leia sempre primeiro, inclusive depois de cada resumo de contexto)

1. Leia `docs/PROGRESSO.md` antes de qualquer outra coisa. Ele é a fonte da verdade sobre onde você está. Continue
   exatamente da "Próxima ação" anotada lá.
2. Leia por completo `AGENTS.md`, `PLANO_9_5.md` (seções 2, 3, 4, 5, 6, 7, 9, 10, 11 e os apêndices) e as tabelas
   P4.2 e P4.3 do `PLANO_DE_ACAO.md`. Ao começar cada fase, releia a seção 8 dessa fase inteira (e, para F27 a F31,
   as tarefas da `ANALISE_COMPLETA.md` que a fase "mantém").
3. Rode `git status`, `git branch -vv` e `git log --oneline -15`. Se houver mudança sem commit, termine ou desfaça
   conforme o `PROGRESSO.md`. Nunca descarte trabalho sem entender o que é.

## 1. Estado de partida (03/12/2026, conferido no repositório)

- F0 a F25b, **F33, F34 e F35 estão `✅C`**. Portão V de todas pendente (P-01); F35 também pende jogo real e
  CapFrameX (P-03).
- **F36 está `🛠 em andamento`** no branch `parte4-f36` (5 commits; `origin/parte4-f36` = `c3f61ba`). A `main`
  local e remota está em `fb9553c`.
- **Primeira coisa a fazer:** `git fetch`, `git checkout parte4-f36`, `git pull`, e compare com a `main`
  (`git log --oneline main..parte4-f36` e `git log --oneline parte4-f36..main`). Se a `main` tiver commits que o
  `parte4-f36` não tem, **não faça merge**: anote no `PROGRESSO.md` e siga no `parte4-f36` (eu resolvo a ordem dos
  merges no fim).
- Já feito na F36 (segundo o `PROGRESSO.md`): F36.1/F36.3 (`da3da00`), F36.8 só GP-18 (`da3da00`), F36.14 só
  DK-07..09 e SY-12 (`da3da00`), F36.7 NVML completo (`c16d5d3`), F36.12/BUG-16 parcial (`e7a19b0`).
- Catálogo hoje: **99 `native`, 0 `bridge`, 37 `declared`**. As 37 que faltam:
  - F36 (35): CP-03, CP-08, CP-09, CP-10, CP-12, CP-13, CP-19, CP-20, GP-06, GP-07, GP-10, GP-14, RM-07, RM-09,
    RM-10, RM-11, RM-12, RM-15, RM-16, DK-01, DK-02, DK-03, DK-04, DK-06, DK-13, DK-14, DK-16, SY-04, SY-07, SY-09,
    SY-16, SY-18, SY-21, SY-22, SY-23;
  - F37 (2): NW-09, NW-10.
- Números no fim da F35: 0 avisos, testes **598 Core / 270 App**, cobertura local 93,47% / 77,16%, mutação 83,57%.
- O cabeçalho do `PROGRESSO.md` está desatualizado ("Último commit registrado pela tarefa F34.4") e falta a linha
  de números da F36. Corrija isso na primeira atualização.
- `docs/PENDENCIAS_USUARIO.md` **ainda não existe**: crie-o já na F36 (seção 5).
- O `gh` pode não estar autenticado. A CI roda em todo push; acompanhe pela API pública:
  `curl -s "https://api.github.com/repos/Victor-Novais/novais-boost/actions/runs?branch=<branch>&per_page=5"` e
  `.../actions/runs/<id>/jobs`. Se `gh auth status` funcionar, use o `gh`.

## 2. Ordem das fases

Siga a seção 7 do `PLANO_9_5.md`:

**F36 (terminar) → F26 → F38 → F27 → F28 → F29 → F30 → F37 → F39 → F31 → F32 → F40**

Uma fase começa quando a anterior estiver `✅C` (ou `✅`), ou quando tudo o que sobrou nela estiver `⛔` por
pré-requisito (seção 4) ou por bug (seção 8).

## 3. O que falta na F36 (ordem sugerida)

| Ordem | ID | O que entregar |
|---|---|---|
| 1 | F36.15 | SY-04 boot (evento 100), SY-07 todos os serviços × padrão, SY-09 tarefas de terceiros, SY-16 VBS em execução, SY-18 Hyper-V, SY-21 firewall, SY-22 updates e reinício pendentes, SY-23 dispositivos com erro |
| 2 | F36.14 (resto) | Teste rápido com escrita seq e 4K leitura/escrita sem cache em arquivo temporário (DK-01..04, DK-06), apagado no fim mesmo em falha; NVMe PCIe pelo cfgmgr32 (DK-13, DK-14); driver do controlador (DK-16) |
| 3 | F36.8 (resto) | GP-14 orçamento de VRAM por DXGI `QueryVideoMemoryInfo` |
| 4 | F36.2 | CP-03 threads do jogo por tempo de CPU |
| 5 | F36.5 | CP-08 pelo `Energy Meter` do Windows quando exposto, senão ponte |
| 6 | F36.17 + F36.6 + F36.11 + F36.13 | Pontes `HwinfoBridge` (memória compartilhada) e `LhmBridge` (WMI `root\LibreHardwareMonitor`), só leitura, sem instalar nada. Cobrem CP-09, 10, 12, 13, GP-06, 07, 10, RM-07, 09..12, 15, 16 como `bridge`, com `declared` de reserva. Tela "Sensores avançados" explicando como ligar. **(verificar)** limites da versão gratuita do HWiNFO e anote em `DECISOES.md` |
| 7 | F36.4 | CP-19 e CP-20 por ETW PMC **(verificar)** suporte por CPU e com VBS ligado. Sem suporte → `declared` explicado |
| 8 | F36.9 | ADLX: telemetria primeiro (uso, clocks, temperatura, hotspot, consumo, VRAM, ventoinha), depois ligar o `AmdSettingAction` real. SDK oficial da AMD (licença MIT), versão fixa, SHA256 se for binário |
| 9 | F36.10 | IGCL Intel Arc, só leitura |
| 10 | F36.16 | Pelo menos 15 regras novas de diagnóstico com as métricas novas, cada uma com teste de disparo e de não disparo |

**Pronto quando:** `--metricas` mostra **≥ 116 `native`** neste PC (até 123 com fontes condicionais), o resto
`bridge`/`declared` com motivo pt/en, e `MetricCatalogIsComplete` verde. A validação em Radeon e Arc fica `⛔ (P-03)`.

## 4. Pré-requisitos que eu ainda não providenciei

Nenhum P-01 a P-11 existe hoje (tabela P4.3). **Não pare por causa deles.** Para cada um:

- Faça toda a parte de código, dados, scripts, testes com fakes e documentação que não precisa do recurso.
- O que depende do recurso fica `⛔ (P-xx)` na P4.2, no `PROGRESSO.md` e em `docs/PENDENCIAS_USUARIO.md`.

| Pré-requisito | O que você faz sem ele | O que fica `⛔` |
|---|---|---|
| P-01 VM e Sandbox | `vm-test.ps1`, `vm-damage.ps1`, `vm-smoke.ps1` e smoke de cada fase, testados com `-WhatIf` ou só leitura | Execução do portão V |
| P-02 PC limpo | Roteiro de limpeza pelo Modo Reparar | Linha de base do laboratório |
| P-03 hardware | Código para Radeon, Arc, notebook e PC fraco com fakes e fixtures; `--laboratorio` completo | Medições, promoção para `measured` |
| P-04 modelo de negócio | Tudo parametrizado, sem escolher licença nem preço | Termos e licença finais |
| P-05 certificado | Assinatura lendo o segredo de variável de ambiente e pulando sem ele | Assinatura real |
| P-06 e P-11 releases, domínio | `latest.json`, atualizador, manifestos winget/Scoop e páginas com URL configurável | Publicação |
| P-07 Cloudflare | Worker + D1 com testes locais, sem deploy | Deploy e chaves |
| P-08 Windows 10 | Detecção e mensagens, sem prometer suporte | Decisão e testes no Windows 10 |
| P-09 contas de jogo | Matriz de anti-cheat (`data/anticheat.json`) e roteiro | Testes com o jogo |
| P-10 revisor de inglês | `en-US` completo, com teste de paridade | Revisão humana |

Notas por fase:
- **F26** é quase toda trilha L. Em código entregue: `data/bench-scenarios.json` (F26.3), `--laboratorio` com A/B,
  reinício entre lados e saída em `lab/<maquina>/<data>/` (F26.4), lógica de promoção e rebaixamento com testes
  (F26.5, F26.6), modelos de `docs/VALIDACAO.md` (Apêndice D) e `docs/RESULTADOS.md`, e `vm-damage.ps1` e
  `vm-test.ps1` ampliados (F26.9, F26.10). Medições, promoção real para `measured` e matriz de anti-cheat ficam `⛔`.
- **F27 a F30 e F37:** toda a parte que só lê o sistema ou usa arquivos/fixtures entra; validação em hardware fica `⛔`.
- **F31 e F32:** pipeline, manifestos, Worker e textos prontos; nada é publicado.

**Nunca** crie conta, compre nada, aceite termos, faça deploy, publique release nem use credencial em meu nome.

## 5. Ciclo de cada fase (repita até acabar)

1. **Branch.** A F36 continua em `parte4-f36`. Cada fase seguinte cria `parte4-fXX` a partir do branch da fase
   anterior (branches empilhados; eu faço os merges). Marque `🛠 em andamento` na P4.2 e no `PROGRESSO.md`.
2. **Partida.** `dotnet build NovaisBoost.slnx -c Release -warnaserror` e `dotnet test NovaisBoost.slnx -c Release`.
   Anote os números. Se algo já estiver vermelho, conserte antes de seguir.
3. **Planejamento.** Liste no `PROGRESSO.md` as tarefas da fase (IDs `FXX.n`) com estado `pendente`.
4. **Itens (verificar).** Confirme na fonte oficial (Microsoft, NVIDIA, AMD, Intel, PresentMon, jogo) antes de codar.
   Anote URL e conclusão em `docs/DECISOES.md`. Sem confirmação: implemente atrás de detecção e marque
   `experimental` ou `declared`. Nunca invente nome de coluna, chave de registro, valor ou API.
5. **Implementação.** Uma tarefa por vez, no estilo do código existente, commit com o ID no início
   (`F36.15 ...`, `BUG-17 ...`). Testes junto com o código: caminho feliz, falha, dado ausente/corrompido e, quando
   houver escrita, reversão interrompida. Métrica nova entra primeiro em `data/metrics.json`.
6. **Verificação da tarefa.** 0 avisos, testes verdes, comportamento conferido no app real quando for leitura
   (`--diagnostico --json`, `--doctor --json`, `--metricas`, `--monitor`, sempre somente leitura). Atualize o
   `PROGRESSO.md` (tarefa `ok`, commit, números) e commite junto.
7. **Fechamento da fase.**
   - Core ≥ 90%, App ≥ **72%**, mutação ≥ 75% no Core crítico; budgets da F38 verdes a partir da F38.
   - `git push`; acompanhe a CI até terminar e corrija qualquer falha na causa.
   - Atualize README, `docs/LANCAMENTO.md` (itens novos e roteiro do portão V), CHANGELOG, `docs/DECISOES.md`,
     `docs/METRICAS.md` (fórmula, unidade e fonte de toda métrica nova), `docs/PENDENCIAS_USUARIO.md` e a P4.2.
   - Bloco "Fase FXX concluída" no `PROGRESSO.md` com antes × depois, commits, link da CI, pendências `⛔` e roteiro
     do portão V. Passe à próxima fase **na mesma vez**, sem me avisar.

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

`docs/PENDENCIAS_USUARIO.md`: uma lista em ordem de prioridade (o que destrava mais áreas primeiro). Cada item tem
o ID (`P-xx` ou `BUG-xx`), o que eu preciso fazer, quanto tempo leva, o comando exato e quais tarefas/áreas destrava.

## 7. Regras inegociáveis

- Todas as regras do `AGENTS.md`. Em especial:
  - **nenhuma alteração real nesta máquina** (regra 7): ler pode, aplicar ajuste não, nem "para testar". O teste
    rápido de disco escreve só num arquivo temporário próprio e o apaga;
  - **nenhum driver de kernel** próprio ou empacotado (nada de WinRing0, inpoutx64 ou o driver do LibreHardwareMonitor).
    As pontes só leem o que o usuário já roda;
  - nada que acione anti-cheat: sem injeção, sem hooks, sem ler memória de jogo;
  - lista de proibidos da regra 5; backup antes de qualquer alteração; dry-run como padrão.
- Ajuste novo: dado em `data/tweaks/*.json`, `detect/apply/revert` testados, `evidence` honesto (`documented` com
  fonte ou `experimental`). **Nunca `measured` sem medição real no laboratório.**
- Nenhuma área "9,5" sem a evidência da seção 9 do `PLANO_9_5.md`. Sem evidência, máximo 8, e você escreve isso.
- Textos novos em pt-BR e en-US via `Strings.T`. Código, nomes e comentários em inglês.
- Não desative testes, não use `continue-on-error`, não baixe mínimos de cobertura ou mutação, não exclua código da
  medição e não use `[ExcludeFromCodeCoverage]` em produção.
- Dependências novas: só NuGet ou SDK oficial do fabricante, versão fixa, licença em `THIRD_PARTY_NOTICES.md` e
  SHA256 quando for binário baixado (padrão do PresentMon no `build.ps1`).
- Git: este prompt **autoriza** commits e `git push` dos branches `parte4-fXX`. Não faça merge, não faça push na
  `main`, não use `--force`, não reescreva histórico enviado e não pule hooks.
- Decisão ambígua: a opção mais segura para o usuário final, registrada em `docs/DECISOES.md`. **Não pare para
  perguntar.**
- Bug fora da fase atual: registre na seção 5 do `PLANO_9_5.md` com o próximo número (o último é **BUG-16**), corrija
  com teste se for pequeno, ou agende na fase certa.

## 8. Quando algo der errado

- Teste, CI ou aviso vermelho: conserte a causa. Depois de três tentativas honestas, isole num teste que reproduz,
  registre `BUG-xx` com diagnóstico em `DECISOES.md`, marque a tarefa `⛔ (BUG-xx)` e siga. Nunca termine uma fase
  com a CI vermelha.
- API ou fonte oficial indisponível: implemente atrás de detecção, estado `declared`, e anote.
- Item do plano que violaria uma regra de segurança: não implemente, registre o motivo e marque `declared`.

## 9. Condição de parada (só pare quando TUDO for verdade)

1. F36, F26, F38, F27, F28, F29, F30, F37, F39, F31, F32 e F40 estão `✅C` (ou `✅`) na P4.2, e tudo o que restou
   nelas está `⛔ (P-xx)` ou `⛔ (BUG-xx)` com justificativa.
2. `--metricas` lista as 136 métricas, todas com estado, **≥ 116 `native`** neste PC, e `MetricCatalogIsComplete`
   verde.
3. Build com 0 avisos, todos os testes verdes, Core ≥ 90%, App ≥ 72%, mutação ≥ 75%, budgets da F38 verdes e CI
   verde no último branch (`parte4-f40`).
4. `scripts/audit.ps1` (F40) roda e gera `docs/AUDITORIA.md` com a nota das 26 áreas, a evidência de cada nota e,
   para as abaixo de 9,5, o motivo e o `P-xx` que falta.
5. `docs/PENDENCIAS_USUARIO.md` lista, em ordem de prioridade, tudo o que depende de mim, com comandos prontos.
6. `docs/PROGRESSO.md` está atualizado e diz "Parte 4 concluída".

Enquanto qualquer item for falso, continue. Se o contexto for resumido, volte à seção 0.

## 10. Relatório final (só no fim, numa única mensagem)

- Tabela das 12 fases: estado, branch, número de commits e link da última CI.
- Antes × depois: avisos, testes, cobertura Core e App (local e CI), mutação, métricas `native`/`bridge`/`declared`,
  regras de diagnóstico, reparos, budgets da F38 e tempo do `--doctor`.
- Nota das 26 áreas segundo o `audit.ps1`, separando "9,5 com evidência" de "limitado a 8 por falta de P-xx".
- Bugs encontrados e corrigidos (`BUG-xx`).
- Ordem de merge dos branches empilhados (`parte4-f36` → `parte4-f26` → ... → `parte4-f40`), incluindo o que fazer
  se a `main` tiver commits que o `parte4-f36` não tem.
- O conteúdo de `docs/PENDENCIAS_USUARIO.md`, começando pelo que destrava mais áreas.
