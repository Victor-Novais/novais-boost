Leia por completo, antes de começar: `AGENTS.md`, `PLANO_DE_ACAO.md` (Partes 2, 3 e 4) e `PLANO_9_5.md`, com atenção
às seções 2 (definições), 3 (regras de execução), 5 (registro de bugs), 8 (fase **F33**) e 9 (critérios das áreas
A21, A09, A11, A06 e A07).

Tarefa: implementar **somente a Fase F33 — Bugs e qualidade de engenharia** do Plano 9,5. Não comece a F34 nem outra
fase. F0 a F25b já existem: leia o código antes de mudar qualquer coisa e mantenha o estilo dele.

## Antes de codar

1. Crie o branch `parte4-f33` a partir da `main` atualizada.
2. Rode `dotnet --version` (o `global.json` exige o SDK 10.0.404 ou mais novo da mesma faixa).
3. Rode `dotnet build NovaisBoost.slnx -c Release -warnaserror` e `dotnet test NovaisBoost.slnx -c Release`.
   Linha de base esperada: **0 avisos, 487 testes** (412 Core + 75 App). Se não bater, pare e me avise.
4. Rode em modo leitura e guarde as saídas para comparar no fim:
   `--diagnostico --json`, `--doctor --json` e o tempo do `--doctor` (hoje passa de 5 s).
5. Marque a F33 como `🛠 em andamento` na tabela P4.2 do `PLANO_DE_ACAO.md`.

## Entregas (IDs do `PLANO_9_5.md`)

### Bugs (seção 5) — cada um com um teste que falharia antes da correção
- **BUG-01** `OptimizerTraces` no Core, usado pelo `--doctor` e pelo diagnóstico: programas, processos, planos de
  energia com nome conhecido (`data/optimizers.json` ganha `powerPlanNames`), afinidade de interrupções forçada e
  achados do Modo Reparar. Teste `DoctorAndDiagnosticsAgreeOnOptimizerTraces`. Neste PC, os dois precisam mostrar o
  "SilvaBoostFps".
- **BUG-02** Sem PCIe para GPU integrada (coleta, regra e relatório). Teste `IntegratedGpuHasNoPcieLink`.
- **BUG-03** `--doctor` sem esperar o contador `Win32_PerfFormattedData_PerfOS_Memory` (removido, ou só em
  `--doctor --completo`, em paralelo, com 1,5 s). Meta: `--doctor` < 3 s neste PC. Teste
  `DoctorDoesNotWaitForUnusedCounters`.
- **BUG-04** `scripts/fetch-tools.ps1` (mesma versão e SHA256 do `build.ps1`, compatível com PowerShell 5.1) e target
  MSBuild que copia `tools\` para o `bin` quando o arquivo está em cache. Teste `DevBuildFindsPresentMonWhenCached`.
- **BUG-05** 1% e 0,1% low nas duas definições (média dos mais lentos e percentil), com nomes claros em toda a
  interface, no JSON e no HTML. Teste `OnePercentLowBothDefinitions`.
- **BUG-06** Travada = quadro > 2× a mediana **e** > mediana + 8 ms (configurável em `settings.json`), com classes
  leve/média/grave. Teste `StutterUsesAbsoluteAndRelativeThresholds`.
- **BUG-07** Histórico do diagnóstico (`reports/history.jsonl`) e "o que mudou desde o último diagnóstico" na tela e
  no JSON. Teste `HealthScoreDiffListsChanges`.
- **BUG-08** Percentis por interpolação linear, iguais em todo o código. Teste `PercentilesUseLinearInterpolation`.
- **BUG-10** Ajuste de áudio (`FxProperties`) só aparece com permissão de escrita confirmada. Teste
  `AudioTweakHiddenWithoutWriteAccess`.

### Documentação
- **F33.3** `docs/METRICAS.md`: fórmula, janela e unidade de cada métrica de frame, com os exemplos numéricos usados
  nos testes.
- **F33.4** `docs/DECISOES.md`: registro de decisões, começando pelas que já existem (sem driver de kernel, Guardian
  em AboveNormal, Low Latency Mode fora, Overwatch 2 só guia etc.).

### Redes de segurança
- **F33.6** Analisadores: `AnalysisLevel=latest-recommended`, `EnforceCodeStyleInBuild=true` e
  `TreatWarningsAsErrors=true` no `Directory.Build.props`, com `.editorconfig`. Corrija os avisos por pasta, um commit
  por regra. Só desligue uma regra com justificativa escrita no `.editorconfig` e em `docs/DECISOES.md`.
- **F33.7** Cobertura com coverlet na CI: **Core ≥ 90%** e **App ≥ 70%** de linhas, com a CI falhando abaixo disso e
  o relatório publicado como artefato. Se a App ficar abaixo, escreva os testes que faltam (adaptadores com fakes).
- **F33.8** Stryker.NET no Core (`TweakEngine`, `SnapshotManager`, `BenchmarkSession`, `Diagnostics`, `GameConfig`)
  com **score ≥ 75%**, em job semanal (`schedule`) e manual (`workflow_dispatch`). Anote o score inicial e o final.
- **F33.9** Testes por propriedade (FsCheck) dos parsers: CSV do PresentMon, SMBIOS, ini/KeyValues/cfg/json de jogos,
  `$I` da Lixeira, saídas de `bcdedit` e `netsh`. Nunca lançam exceção não tratada e nunca corrompem arquivo.
- **F33.10** Reversão interrompida em 3 pontos (antes do backup, no meio do lote, depois do lote) para **todos** os
  tipos de ação existentes.
- **F33.11** CI: matriz `windows-2022` e `windows-2025`, testes do Core também em `ubuntu-latest`, cache de NuGet,
  tempo total < 15 min.

## Regras
- Nenhum ajuste real nesta máquina (regra 7 do `AGENTS.md`). Leitura é permitida.
- Textos novos em `data/i18n/pt-BR.json` e `en-US.json` via `Strings.T`.
- Commits com o ID no início (ex.: `BUG-01 OptimizerTraces único para doctor e diagnóstico`). Não faça push nem PR:
  eu reviso antes.
- Decisão ambígua: escolha a opção mais segura, registre em `docs/DECISOES.md` e siga; não pare para perguntar.

## Critérios de aceite
- `dotnet build -warnaserror` com os analisadores: 0 avisos. `dotnet test`: tudo verde.
- Cobertura Core ≥ 90% e App ≥ 70%; mutação ≥ 75% no Core crítico.
- `--doctor` < 3 s neste PC e mostrando o "SilvaBoostFps", igual ao diagnóstico.
- iGPU sem PCIe no `--diagnostico --json`.
- Workflow da CI válido (rode `act` ou confira a sintaxe; a execução real acontece no PR).

## Ao terminar
1. Atualize README, `docs/LANCAMENTO.md` (itens novos do checklist), CHANGELOG e a tabela P4.2 (F33 como `✅C`).
2. Me entregue:
   - arquivos alterados e commits por ID;
   - antes × depois: testes, avisos, cobertura, mutação e tempo do `--doctor`;
   - comparação das saídas `--diagnostico --json` e `--doctor --json` de antes e de depois;
   - o que testar manualmente na VM (portão V da F33);
   - decisões registradas e o que ficou pendente para a F34.

---

## Modelo para as próximas fases

Troque `FXX` e o nome pela próxima fase da ordem da seção 7 do `PLANO_9_5.md`
(F34 → F35 → F36 → F26 → F38 → F27 → F28 → F29 → F30 → F37 → F39 → F31 → F32 → F40):

> Leia por completo `AGENTS.md`, `PLANO_DE_ACAO.md` e `PLANO_9_5.md`, com atenção às seções 2, 3, 6 (se a fase mexe
> em métricas), 8 (fase **FXX**), 9 (áreas que a fase sobe) e ao Apêndice A (IDs das métricas da fase).
> Implemente **somente a FXX — <nome>**. As fases anteriores estão prontas: leia o código e mantenha o estilo.
> Crie o branch `parte4-fxx`, confirme build e testes verdes e anote os números de partida.
> Siga as tarefas e o "Pronto quando" da FXX e a definição de pronto da seção 3. Itens marcados **(verificar)**:
> confirme na fonte oficial antes de codar; se não der, implemente atrás de detecção e marque `experimental` ou
> `declared`. O que depender da trilha L ou P fica pendente com o ID (P-xx) na tabela P4.2.
> Ao terminar, atualize README, `docs/LANCAMENTO.md`, CHANGELOG e P4.2 (`✅C`), e me entregue: arquivos e commits
> por ID, números de antes × depois (testes, cobertura, métricas `native` em `--metricas`, budgets), o roteiro do
> portão V da fase e o que ficou pendente. Não faça push nem PR.
