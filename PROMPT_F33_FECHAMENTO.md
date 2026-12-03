Leia por completo, antes de começar: `AGENTS.md`, `PLANO_9_5.md` (seções 2, 3, 5 e 8, fase **F33**),
a tabela P4.2 do `PLANO_DE_ACAO.md`, `docs/DECISOES.md`, `docs/METRICAS.md` e a seção "Portão V da F33" de
`docs/LANCAMENTO.md`.

Tarefa: **concluir 100% da Fase F33 (Bugs e qualidade de engenharia)**. A F33 já está quase toda implementada no branch
`parte4-f33` (último commit `ed1c260`). Faltam apenas os itens desta lista. Não comece a F34.

## Estado de partida (revalidado em 03/12/2026)

| Medida | Hoje | Meta |
|---|---:|---:|
| Avisos (Release, `-warnaserror`, analisadores) | 0 | 0 |
| Testes Core / App | 550 / 93 | todos verdes |
| Cobertura de linhas do Core | 92,2% | ≥ 90% |
| Cobertura de linhas da App | **40,8%** | **≥ 70%** |
| Mutação do Core crítico | 83,6% | ≥ 75% |
| `--doctor --json` neste PC | 1,2–1,5 s | < 3 s |
| CI hospedada | **nunca rodou** | verde, < 15 min |
| Portão V da F33 | **não executado** | roteiro executado |

Já concluídos e validados: BUG-01 a BUG-08, BUG-10, F33.3, F33.4, F33.6, F33.8, F33.9 e F33.10.

## Antes de codar

1. Confirme que está no branch `parte4-f33` e que `git status` mostra apenas os arquivos do plano sem commit
   (`AGENTS.md`, `PLANO_DE_ACAO.md`, `PLANO_9_5.md`, `PROMPT_F33.md` e este arquivo). Commite-os primeiro, num commit
   separado: `Plano: Parte 4 (Plano 9,5), prompts da F33`.
2. Rode `dotnet build NovaisBoost.slnx -c Release -warnaserror` e `dotnet test NovaisBoost.slnx -c Release`. Os números
   precisam bater com a tabela acima. Se não baterem, pare e me avise.
3. Meça a cobertura da App exatamente como a CI mede:
   `dotnet test tests/NovaisBoost.App.Tests -c Release -p:CollectCoverage=true "-p:Include=[NovaisBoost.App]*" -p:CoverletOutputFormat=cobertura`.
   Gere a lista de arquivos por linhas não cobertas e guarde-a em `artifacts/f33-close/coverage-before.txt`.

## Entregas

### 1. F33.7 — Cobertura da App ≥ 70% (prioridade máxima)

Faltam cerca de 2.900 linhas instrumentadas. Os maiores buracos medidos hoje (linhas não cobertas):

| Arquivo | Cobertura | Não cobertas |
|---|---:|---:|
| `Views.cs` | 12,8% | 956 |
| `ConsoleUi.cs` | 36,2% | 416 |
| `Protection.cs` | 0% | 384 |
| `GuardianService.cs` | 11,3% | 378 |
| `MaintenanceService.cs` | 30,2% | 342 |
| `ProofView.cs` | 40,8% | 250 |
| `NetworkTools.cs` | 0% | 244 |
| `Program.cs` | 26,5% | 216 |
| `GuardianSystem.cs` | 7,3% | 202 |
| `NvidiaDrs.cs` | 26,8% | 202 |
| `SettingsView.cs` | 31,9% | 196 |
| `WindowsSettings.cs` | 47,8% | 166 |
| `InputAndStreaming.cs`, `QuickBenchRunner.cs`, `WifiScan.cs`, `AppStorage.cs` | 0% | 124 + 100 + 96 + 84 |
| `DebloatSystems.cs`, `Benchmark.cs`, `GameConfigFiles.cs`, `Wmi.cs` | 22–34% | 110 + 100 + 90 + 86 |

Regras:
- **Nenhuma alteração real nesta máquina** (regra 7 do `AGENTS.md`). Nada de registro, serviço, tarefa agendada,
  ponto de restauração, plano de energia, rede ou arquivo de sistema de verdade. Use as interfaces existentes
  (`SystemInterfaces.cs`) e fakes. Arquivos só em `Directory.CreateTempSubdirectory()`, sempre apagados no `finally`.
- Telas Spectre.Console: use `Spectre.Console.Testing` (`TestConsole`) com entradas roteirizadas. Teste os caminhos
  reais do menu: dry-run, confirmação negada, confirmação aceita com fakes, erro do adaptador e cancelamento.
- Onde o código chama a API do Windows direto, sem interface, extraia uma interface **sem mudar o comportamento** e
  injete-a pelo `AppServices`. Uma refatoração por commit, com os testes antigos verdes.
- `Protection.cs` (backup e ponto de restauração) é crítico: cubra sucesso, falha do ponto de restauração, falha do
  export, disco cheio e "backup obrigatório antes de aplicar". Nada pode aplicar sem backup.
- `NetworkTools.cs` e `WifiScan.cs`: teste os parsers e as decisões com saídas gravadas em `tests/.../Fixtures`.
  Nenhum ping, DNS ou mudança de adaptador real.
- `[WindowsFact]` só para leituras que funcionam em runner hospedado sem GPU, sem admin e sem som. Uma leitura que
  depende de hardware tolera ausência, sem falhar.
- Código gerado (`*.g.cs`: `LibraryImports.g.cs`, `RegexGenerator.g.cs`) pode sair da medição com
  `ExcludeByFile="**/*.g.cs"`, aplicado igual na CI e no comando local. Registre em `docs/DECISOES.md`. **Não** exclua
  arquivos escritos à mão, não use `[ExcludeFromCodeCoverage]` em código de produção e não baixe o mínimo de 70%.
- Teste comportamento, não linhas: cada teste novo afirma um resultado visível (texto da tela, chamada ao fake, arquivo
  escrito, código de saída). Testes que só executam código sem `Assert` não contam.
- Meta prática: **≥ 72% local**, para ter folga na CI.

### 2. BUG-13 — Proteções do processador desligadas viram achado próprio

Hoje, mitigações Spectre/Meltdown desligadas aparecem só dentro de `other-optimizers` (info, −2 pontos). Isto é um
risco de segurança e precisa de achado próprio.
- Regra `cpu-mitigations-off`, gravidade **Warning**, categoria coerente com `Diagnostics.Category` (registre a escolha
  em `docs/DECISOES.md`). Fonte: a mesma detecção do reparo `repair-cpu-mitigations` (`data/repairs/cpu-mitigations.json`).
- Título, detalhe e recomendação em `data/i18n/pt-BR.json` e `en-US.json` via `Strings.T`. A recomendação aponta para
  o Modo Reparar e explica o risco sem alarmismo.
- O vestígio continua listado em `other-optimizers`, sem penalidade dupla para o mesmo item.
- Testes: `CpuMitigationsOffIsWarning` (desligadas → Warning; padrão → sem achado) e um teste de que a nota não
  desconta duas vezes.
- Acrescente o BUG-13 na seção 5 do `PLANO_9_5.md`.

### 3. F33.11 — CI hospedada de verdade

Este prompt **autoriza** `git push -u origin parte4-f33` e um **PR em rascunho** para a `main`. Não faça merge nem
ative auto-merge.
- Se o `gh` não estiver autenticado (`gh auth status`), faça o push e me passe o link para eu abrir o PR. Se o push
  pedir credencial, pare e me avise. Não tente contornar.
- Com o PR aberto, acompanhe os 3 runners (`windows-2022`, `windows-2025`, `ubuntu-latest`). Corrija o que falhar
  **na causa**: teste dependente de hardware, caminho com `\`, cultura, fuso ou ordem de testes. Não desative testes,
  não marque `continue-on-error` e não reduza os mínimos.
- Anote em `docs/DECISOES.md` o tempo total da CI (meta < 15 min), a cobertura publicada pela CI e o link da execução.
  Se passar de 15 min, otimize o cache do NuGet, `--no-restore`/`--no-build` e o paralelismo antes de pedir exceção.
- O job semanal do Stryker (`mutation.yml`) precisa rodar uma vez por `workflow_dispatch`, com score ≥ 75%.

### 4. Portão V da F33 — preparar e, se possível, executar

O portão V exige um Windows limpo (P-01). Prepare tudo para eu rodar com um comando:
- `scripts/vm-smoke.ps1` (compatível com PowerShell 5.1, **somente leitura**). Ele roda `--doctor --json`,
  `--diagnostico --json` duas vezes (para testar o histórico) e `--help`. Mede os tempos, confere as saídas
  (JSON válido, iGPU sem PCIe, doctor < 3 s, "o que mudou" sem ruído, PresentMon com SHA256 válido) e grava tudo em
  uma pasta de resultados com um `resumo.md`. Sai com código diferente de 0 se algo falhar.
- `scripts/f33-sandbox.wsb`: configuração do **Windows Sandbox** que mapeia o executável publicado como somente leitura
  e a pasta de resultados como gravável, e roda o `vm-smoke.ps1` no logon. O Sandbox é um Windows limpo e descartável
  e serve como portão V mínimo enquanto a VM completa não existe.
- Se o Windows Sandbox já estiver habilitado nesta máquina (`Get-WindowsOptionalFeature -Online -FeatureName
  Containers-DisposableClientVM`, consulta somente leitura), publique o exe com `scripts/build.ps1`, rode o `.wsb`,
  confira o `resumo.md` e anexe o resultado em `docs/VALIDACAO.md`. Se não estiver, **não habilite** (exige admin e
  reinício): me diga o comando e o passo a passo.
- Inclua no roteiro o teste manual do BUG-10: uma conta **padrão** (não administradora) não vê o ajuste de áudio.
- Atualize a seção "Portão V da F33" em `docs/LANCAMENTO.md` para apontar para esses scripts.

## Regras

- Todas as regras do `AGENTS.md`, em especial a 7 (nenhum ajuste real nesta máquina; leitura é permitida).
- Commits com o ID no início: `F33.7 ...`, `BUG-13 ...`, `F33.11 ...`, `F33 Portão V ...`. Um assunto por commit.
- Textos novos em pt-BR e en-US via `Strings.T`. Código e comentários em inglês.
- Decisão ambígua: escolha a opção mais segura, registre em `docs/DECISOES.md` e siga. Não pare para perguntar, exceto
  nos casos marcados acima (credencial do push, números de partida diferentes).

## Critérios de aceite (a F33 só fica `✅C` com todos)

- `dotnet build -warnaserror`: 0 avisos. `dotnet test`: tudo verde, localmente e nos 3 runners da CI.
- Cobertura: Core ≥ 90% e App ≥ 70%, **medidas pela CI**, com o relatório publicado como artefato.
- Mutação ≥ 75% no job do Stryker.
- CI total < 15 min.
- BUG-13 implementado e testado. `--diagnostico --json` neste PC mostra `cpu-mitigations-off` como Warning.
- `--doctor` < 3 s neste PC, mostrando o SilvaBoostFps igual ao diagnóstico.
- `scripts/vm-smoke.ps1` e `scripts/f33-sandbox.wsb` prontos e testados pelo menos com `-WhatIf` ou com uma execução
  local somente leitura.

A F33 passa de `✅C` para `✅` (validada) só quando o portão V rodar num Windows limpo (Sandbox ou VM) com o
`resumo.md` todo verde. Se isso acontecer nesta sessão, marque `✅`. Senão, deixe `✅C` com "portão V pendente (P-01)".

## Ao terminar

1. Atualize README, `docs/LANCAMENTO.md`, CHANGELOG, `docs/DECISOES.md` (tabela antes × depois) e a linha da F33 na
   tabela P4.2 do `PLANO_DE_ACAO.md`.
2. Me entregue:
   - commits por ID e arquivos alterados;
   - antes × depois: testes, avisos, cobertura Core e App (local e CI), mutação, tempo da CI e tempo do `--doctor`;
   - link do PR e das execuções da CI;
   - resultado do portão V ou o passo a passo para eu rodar;
   - o que ficou pendente e o que precisa de mim. Se nada ficar pendente, diga que a F33 está pronta para a F34.
