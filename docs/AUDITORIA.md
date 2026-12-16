# Auditoria das 26 áreas (F50)

Gerado por `scripts/audit.ps1` em 16/12/2026 no commit `a3e32f0`. Critérios: seção 9 de `PLANO_9_5.md` e seção 8 de `PLANO_PARTE5.md`, em `data/audit.json`.
Nota da área = nota de hoje + (9,5 − hoje) × critérios comprovados ÷ critérios. Critério que depende de máquina, conta ou certificado do usuário só conta quando a evidência existir; enquanto isso fica ⛔ com o P-xx que falta. Só chega a 9,5 quem comprova todos.

**Nota média das 26 áreas: 7,9** (antes da Parte 4: 6,2). Áreas em 9,5: 2 de 26.

## Indicadores medidos

| Indicador | Valor |
|---|---|
| Avisos do build | 0 |
| Testes (Core + App) | 1856 |
| Cobertura do Core / App (local) | 92.47% / 78.52% |
| Mutação (última execução na CI) | 83.04% (GitHub Actions mutation.yml run 47721751287) |
| Métricas | 143 native, 15 bridge, 4 declared de 162 |
| Regras do diagnóstico | 105 |
| Reparos | 16 |
| Ajustes medidos | 0 de 74 |
| Ajustes com fonte oficial | 69 de 74 |
| Chaves de idioma (pt-BR = en-US) | 1954 |

## Evidência de campo do servidor

Esta seção é informativa e não comprova medições de laboratório, não muda notas e não promove ajustes.
Nenhuma exportação de campo foi fornecida. Use `-ServerExportPath <audit.json>` ou importe-a com `lab-ingest.ps1`.

## Nota por área

| Área | Hoje | Nota | Meta | Critérios | O que falta para 9,5 |
|---|---:|---:|---:|---:|---|
| A01 FPS médio | 5,0 | **6,1** | 9,5 | 1/4 | ⛔ P-03, P-09 |
| A02 1% / 0,1% low | 6,0 | **8,1** | 9,5 | 3/5 | ⛔ P-03 |
| A03 Latência de input | 6,0 | **8,8** | 9,5 | 4/5 | ⛔ P-09 |
| A04 Latência DPC/ISR | 7,0 | **7,8** | 9,5 | 1/3 | ⛔ P-01, P-03 |
| A05 Rede para jogos | 6,5 | **8,8** | 9,5 | 3/4 | ⛔ P-03 |
| A06 Leveza do app | 7,0 | **8,2** | 9,5 | 2/4 | ⛔ P-03 |
| A07 Benchmark e estatística | 8,0 | **8,9** | 9,5 | 3/5 | ⛔ P-03 |
| A08 Evidência por ajuste | 4,0 | **6,8** | 9,5 | 2/4 | ⛔ P-03, P-07 |
| A09 Diagnóstico | 8,5 | **9,3** | 9,5 | 4/5 | ⛔ P-03 |
| A10 Modo Reparar | 8,5 | **8,8** | 9,5 | 1/3 | ⛔ P-01 |
| A11 Reversibilidade e backup | 9,0 | **9,1** | 9,5 | 1/4 | código: F54: todos os ajustes individuais com resultado conhecido e reversão limpa na VM · ⛔ P-01 |
| A12 Anti-cheat | 8,5 | **9,2** | 9,5 | 2/3 | ⛔ P-09 |
| A13 Validação em hardware real | 2,5 | **2,5** | 9,5 | 0/2 | código: F54: teste completo de aplicação registrado em VM (parte VM do portão V) · ⛔ P-01 |
| A14 Cobertura desktop | 6,0 | **9,5** | 9,5 | 3/3 | nada |
| A15 Cobertura notebook | 4,0 | **8,1** | 9,5 | 3/4 | ⛔ P-03 |
| A16 GPU AMD e Intel | 4,0 | **5,8** | 9,5 | 1/3 | ⛔ P-03 |
| A17 Windows e arquitetura | 4,0 | **5,4** | 9,5 | 1/4 | ⛔ P-01, P-03, P-08 |
| A18 Configuração dentro dos jogos | 4,5 | **7,8** | 9,5 | 2/3 | ⛔ P-09 |
| A19 Instalação e primeiro uso | 7,0 | **8,0** | 9,5 | 2/5 | ⛔ P-01, P-05, P-06 |
| A20 Distribuição e confiança | 3,0 | **5,6** | 9,5 | 2/5 | ⛔ P-05 |
| A21 Engenharia e testes | 9,0 | **9,5** | 9,5 | 5/5 | nada |
| A22 Transparência | 9,0 | **9,4** | 9,5 | 3/4 | ⛔ P-01 |
| A23 Automação | 8,0 | **8,5** | 9,5 | 1/3 | ⛔ P-01, P-03 |
| A24 Debloat e privacidade | 7,0 | **9,2** | 9,5 | 9/10 | ⛔ P-01 |
| A25 Idioma | 5,0 | **8,4** | 9,5 | 3/4 | ⛔ P-10 |
| A26 Amplitude de métricas | 5,2 | **8,6** | 9,5 | 4/5 | ⛔ P-03 |

## O que mais destrava

| Pendência | Critérios que destrava | Áreas |
|---|---:|---|
| P-03 | 18 | A01, A02, A04, A05, A06, A07, A08, A09, A15, A16, A17, A23, A26 |
| P-01 | 11 | A04, A10, A11, A13, A17, A19, A22, A23, A24 |
| P-05 | 4 | A19, A20 |
| P-09 | 4 | A01, A03, A12, A18 |
| P-06 | 1 | A19 |
| P-07 | 1 | A08 |
| P-08 | 1 | A17 |
| P-10 | 1 | A25 |

## Evidência por área

### A01 · FPS médio · 6,1

- **⛔ pendente** · Ganho de FPS médio ≥ 5% com IC 95% acima de zero em PCs com problema de configuração — P-03: falta resultado de laboratório validado
- **⛔ pendente** · Nenhum grupo de ajustes com Worse em qualquer classe — P-03: falta resultado de laboratório validado
- **⛔ pendente** · Presets validados em 12 jogos — P-09: falta resultado de laboratório validado
- **✓ ok** · Assistente de BIOS e de driver para os achados de maior ganho — data/bios-paths.json, data/driver-hints.json, src/NovaisBoost.Core/BiosGuides.cs

### A02 · 1% / 0,1% low · 8,1

- **⛔ pendente** · Ganho de 1% low com IC acima de zero em PCs com bloat — P-03: falta resultado de laboratório validado
- **✓ ok** · As duas definições de 1% low — src/NovaisBoost.Core/Performance.cs contém /OnePercentLowPercentileFps/
- **✓ ok** · Travadas classificadas por gravidade — src/NovaisBoost.Core contém /StutterCounts/
- **⛔ pendente** · Zero piora — P-03: falta resultado de laboratório validado
- **✓ ok** · Atribuição a processo/rede em pelo menos 80% das fixtures de picos — 4/5 fixtures atribuíveis (80%; mínimo 80); teste executável presente: True. SH-01 permanece declared até P-03.

### A03 · Latência de input · 8,8

- **✓ ok** · Latência decomposta (entrada, jogo, render, fila, tela) — src/NovaisBoost.Core contém /LatencyBreakdown/
- **✓ ok** · Reflex, Anti-Lag e limite de quadros aplicados por preset — src/NovaisBoost.Core/GameConfig.cs contém /FrameCap/
- **⛔ pendente** · Redução de PC latency medida em 5 jogos — P-09: falta resultado de laboratório validado
- **✓ ok** · Polling de mouse e teclado — src/NovaisBoost.Core/InputReport.cs contém /low-polling/
- **✓ ok** · Monitor, VRR e modo de apresentação diagnosticados (DS-01 a DS-03) — DS-01..DS-03: 3/3 caminhos de leitura/diagnóstico com teste; 0 ausentes no catálogo

### A04 · Latência DPC/ISR · 7,8

- **⛔ pendente** · ETW por driver validado em VM e 3 PCs — P-01: falta resultado de laboratório validado
- **⛔ pendente** · Diferença ≤ 10% para o LatencyMon — P-03: falta resultado de laboratório validado
- **✓ ok** · Dica específica para os 30 drivers mais comuns — 31 (mínimo 30)

### A05 · Rede para jogos · 8,8

- **✓ ok** · Wi-Fi completo, traceroute por salto e nota de bufferbloat — src/NovaisBoost.Core/Wifi.cs, src/NovaisBoost.Core/Traceroute.cs, src/NovaisBoost.Core/Network.cs
- **✓ ok** · Servidores de 12 jogos — 12 (mínimo 12)
- **✓ ok** · Rede monitorada durante a captura — src/NovaisBoost.Core/CaptureNetwork.cs
- **⛔ pendente** · Validado em cabo e em Wi-Fi — P-03: falta resultado de laboratório validado

### A06 · Leveza do app · 8,2

- **✓ ok** · Budgets e harness da F38 no repositório — data/budgets.json, scripts/perf-budget.ps1
- **⛔ pendente** · Budgets medidos e verdes em 3 PCs — P-03: falta resultado de laboratório validado
- **✓ ok** · Budgets F38 e integração OBS somente leitura cobertos por testes — budgets F38, captura OBS no monitor e testes presentes; medida ao vivo continua P-03
- **⛔ pendente** · Budgets medidos com OBS integrado ligado em 3 PCs — P-03: falta resultado de laboratório validado

### A07 · Benchmark e estatística · 8,9

- **✓ ok** · Cenários repetíveis para 8 jogos — 8 (mínimo 8)
- **⛔ pendente** · Coeficiente de variação entre rodadas < 3% — P-03: falta resultado de laboratório validado
- **⛔ pendente** · Paridade com o CapFrameX ≤ 0,5% — P-03: falta resultado de laboratório validado
- **✓ ok** · A/B com IC 95% e reinício entre os lados — src/NovaisBoost.Core/Performance.cs contém /Resamples/
- **✓ ok** · GN-01 e GN-02 integrados a todos os A/B, inclusive custo de OBS — GN-01/GN-02 cobertos no A/B e o A/B de OBS reutiliza BenchmarkSession

### A08 · Evidência por ajuste · 6,8

- **⛔ pendente** · 80% dos ajustes de nível 1 e 2 medidos em 3 classes — P-03: exige A/B real em três classes e N/IC aceitos pelo ingest
- **✓ ok** · Nenhum experimental dentro dos níveis — tests/NovaisBoost.Tests/TweakCatalogTests.cs contém /xperimental/
- **⛔ pendente** · Base coletiva recebendo dados e promovendo automaticamente — P-07: Worker pronto, sem publicação
- **✓ ok** · Percentual de ganho bloqueado sem medição e IC aprovados — guardião textual e bloqueio de ganho numérico sem IC aprovado testados

### A09 · Diagnóstico · 9,3

- **✓ ok** · 85 regras ou mais — 105 regras (mínimo 85)
- **✓ ok** · Cada regra com teste — as 105 regras aparecem nos testes
- **⛔ pendente** · Zero falso positivo nas 6 máquinas do laboratório — P-03: falta resultado de laboratório validado
- **✓ ok** · Diagnóstico em menos de 15 s — 8.3 s (limite 15 s) neste PC
- **✓ ok** · Histórico e diferença entre execuções — src/NovaisBoost.Core/Diagnostics.cs contém /HealthScoreDiff/

### A10 · Modo Reparar · 8,8

- **✓ ok** · 16 reparos ou mais — 16 (mínimo 16)
- **⛔ pendente** · vm-damage.ps1 cobre todos — P-01: falta resultado de laboratório validado
- **⛔ pendente** · Restauração validada com reinício saudável — P-01: falta resultado de laboratório validado

### A11 · Reversibilidade e backup · 9,1

- **⛔ pendente** · Diff vazio após aplicar tudo e reverter em todas as edições — P-01: falta resultado de laboratório validado
- **⛔ pendente** · Queda de energia em 3 pontos recuperada — P-01: falta resultado de laboratório validado
- **⛔ pendente** · F54: todos os ajustes individuais com resultado conhecido e reversão limpa na VM — F54: falta relatório de aplicação completa validado pelo lab-ingest
- **✓ ok** · Mutação ≥ 75% no motor — 83.04% (GitHub Actions mutation.yml run 47721751287, 2026-12-07)

### A12 · Anti-cheat · 9,2

- **⛔ pendente** · Matriz do Apêndice C completa sem aviso — P-09: falta resultado de laboratório validado
- **✓ ok** · anticheat.json conferido no último mês — entrada mais antiga conferida há 14 dia(s) (limite 35)
- **✓ ok** · Processo protegido nunca é tocado sem opt-in (teste) — tests contém /rotected/

### A13 · Validação em hardware real · 2,5

- **⛔ pendente** · Portão V ok em todas as fases, em VM e 3 PCs reais — P-01: falta resultado de laboratório validado
- **⛔ pendente** · F54: teste completo de aplicação registrado em VM (parte VM do portão V) — F54: falta relatório de aplicação completa validado pelo lab-ingest

### A14 · Cobertura desktop · 9,5

- **✓ ok** · 300 nomes de CPU e 200 IDs de GPU classificados — 633 nomes de CPU e 550 IDs PCI de GPU; classificação coberta por CpuCatalogTests e GpuCatalogTests
- **✓ ok** · Topologia real de CPU — src/NovaisBoost.App/CpuTopologyReader.cs
- **✓ ok** · Caminho de hardware desconhecido — src/NovaisBoost.Core contém /HardwareCoverage/

### A15 · Cobertura notebook · 8,1

- **✓ ok** · Perfis tomada × bateria — src/NovaisBoost.App/GuardianService.cs contém /Battery/
- **✓ ok** · MUX e Optimus detectados — src/NovaisBoost.Core contém /Mux/
- **✓ ok** · Modo do fabricante lido — 5 (mínimo 1)
- **⛔ pendente** · Validado em 2 notebooks com ganho medido — P-03: falta resultado de laboratório validado

### A16 · GPU AMD e Intel · 5,8

- **✓ ok** · Telemetria ADLX e IGCL — src/NovaisBoost.App/AmdAdlx.cs, src/NovaisBoost.App/Telemetry/NativeIgclApi.cs
- **⛔ pendente** · Ajustes ADLX aplicados e revertidos — P-03: falta resultado de laboratório validado
- **⛔ pendente** · Validado em Radeon e em Arc — P-03: falta resultado de laboratório validado

### A17 · Windows e arquitetura · 5,4

- **⛔ pendente** · Windows 10 22H2 (se P-08) e Windows 11 23H2 a 25H2 — P-08: decisão e VMs
- **⛔ pendente** · ARM64 publicado e validado — P-03: falta resultado de laboratório validado
- **⛔ pendente** · Matriz de edições — P-01: falta resultado de laboratório validado
- **✓ ok** · PC gerenciado em modo leitura — src/NovaisBoost.Core contém /ManagedPc/

### A18 · Configuração dentro dos jogos · 7,8

- **✓ ok** · 12 jogos com preset ou guia — 15 (mínimo 12)
- **✓ ok** · testedVersion e bloqueio por versão nova — src/NovaisBoost.Core/GameConfig.cs contém /testedVersion|TestedVersion/
- **⛔ pendente** · Aplicar e reverter byte a byte com o jogo real — P-09: falta resultado de laboratório validado

### A19 · Instalação e primeiro uso · 8,0

- **⛔ pendente** · VM limpa até o app aberto em menos de 5 minutos — P-01: falta resultado de laboratório validado
- **⛔ pendente** · winget — P-06: manifesto pronto; falta o PR com o release
- **⛔ pendente** · Release assinado — P-05: falta o certificado
- **✓ ok** · Primeiro uso em até 3 decisões — src/NovaisBoost.Core/GuidedSetup.cs contém /MaxDecisions = 3/
- **✓ ok** · GUI com pelo menos 13 telas renderizadas dentro da janela — 14/14 telas embutidas, IDs únicos; teste de renderização dentro da janela: True (mínimo 13)

### A20 · Distribuição e confiança · 5,6

- **⛔ pendente** · Authenticode — P-05: falta o certificado
- **⛔ pendente** · WDSI a cada release — P-05: exige release assinado
- **⛔ pendente** · VirusTotal com no máximo 1 detecção em 70 — P-05: exige release assinado
- **✓ ok** · Atualização automática com rollback — tests/NovaisBoost.App.Tests/DistributionFlowTests.cs contém /NewOneCannotBePutInPlace/
- **✓ ok** · SBOM e SHA256 — scripts/release-assets.ps1

### A21 · Engenharia e testes · 9,5

- **✓ ok** · Zero avisos com analisadores — 0 aviso(s)
- **✓ ok** · Cobertura Core ≥ 90% e App ≥ 75% — Core 92.47% (mínimo 90), App 78.52% (mínimo 75)
- **✓ ok** · Mutação ≥ 83% — 83.04% (GitHub Actions mutation.yml run 47721751287, 2026-12-07)
- **✓ ok** · Fuzzing dos parsers — tests/NovaisBoost.Tests/ParserFuzzTests.cs
- **✓ ok** · CI em 2 imagens do Windows e Core no Linux — .github/workflows/ci.yml contém /windows-2022[\s\S]*windows-2025[\s\S]*core-linux/

### A22 · Transparência · 9,4

- **✓ ok** · --explicar para todo ajuste, reparo e métrica — 273 ids explicáveis (esperado 252)
- **✓ ok** · Fonte oficial em todo ajuste selecionável por nível — 30 de 30 ajustes selecionáveis por nível com fonte oficial
- **✓ ok** · RESULTADOS.md e DECISOES.md no repositório — docs/RESULTADOS.md, docs/DECISOES.md
- **⛔ pendente** · Builds reprodutíveis comprovados — P-01: falta resultado de laboratório validado

### A23 · Automação · 8,5

- **⛔ pendente** · Guardian validado tomada × bateria, com e sem anti-cheat — P-03: falta resultado de laboratório validado
- **✓ ok** · Budgets do Guardian — data/budgets.json contém /guardian/
- **⛔ pendente** · Cronogramas validados com notificação — P-01: falta resultado de laboratório validado

### A24 · Debloat e privacidade · 9,2

- **✓ ok** · Paridade documentada com os itens oficiais do ShutUp10++ — docs/PRIVACIDADE-AJUSTES.md
- **✓ ok** · Todos reversíveis e testados — tests/NovaisBoost.Tests contém /Revert/
- **⛔ pendente** · Nada que quebre Store, Xbox (X3D) ou updates — P-01: falta resultado de laboratório validado
- **✓ ok** · Relatório de aplicação mantém as 12 seções nos formatos JSON, Markdown e HTML — tests/NovaisBoost.App.Tests/ApplicationTestReportTests.cs contém /SavedReportContainsTwelveStandardSectionsAndTheSpecialResultsTableInAllFormats/
- **✓ ok** · Sem consentimento explícito, o relatório beta não chega ao transporte — tests/NovaisBoost.App.Tests/BetaReportClientTests.cs contém /NoConsentMeansTheReportNeverReachesTheTransport/
- **✓ ok** · O redator remove dados pessoais de relatório sujo em todas as seções — tests/NovaisBoost.Tests/RunReportTests.cs contém /PrivacyRedactorRemovesSensitiveTextFromEveryReportSection/
- **✓ ok** · Fluxo com fakes cobre os níveis e todos os ajustes individuais — tests/NovaisBoost.App.Tests/ApplicationTestRunnerTests.cs contém /RunsEveryLevelThenEveryAdjustmentAndRestoresEachState|FakeFlowCoversEveryDefinedCatalogAdjustmentIndividually/
- **✓ ok** · --teste-aplicacao recusa host físico antes de criar serviços — tests/NovaisBoost.App.Tests/ProgramFlowTests.cs contém /ApplicationTestRefusesPhysicalHostsBeforeIdentityElevationOrServiceCreation/
- **✓ ok** · kit-vm chama --teste-aplicacao — scripts/kit-vm.ps1 contém /--teste-aplicacao/
- **✓ ok** · Teste mantém as palavras-chave de privacidade do programa beta — tests/NovaisBoost.Tests/PrivacyPolicyTests.cs contém /BetaSectionContainsRequiredPrivacyDisclosureKeywords/

### A25 · Idioma · 8,4

- **✓ ok** · Zero textos fixos visíveis (teste) — 0 literais em português ainda no código (teste de catraca)
- **⛔ pendente** · en-US revisado por uma pessoa — P-10: docs/REVISAO_EN.md pronto
- **✓ ok** · Manual em português e em inglês — docs/MANUAL.md, docs/MANUAL.en.md
- **✓ ok** · en-US com paridade de chaves e placeholders — pt-BR=1954, en-US=1954, sem chave en-US=0, sem chave pt-BR=0, placeholders divergentes=0, teste=True

### A26 · Amplitude de métricas · 8,6

- **✓ ok** · 162 de 162 métricas com estado — 162 de 162 métricas com estado (143 native, 15 bridge, 4 declared)
- **✓ ok** · Pelo menos 140 native neste PC — 143 native (mínimo 140)
- **⛔ pendente** · Pontes HWiNFO e LibreHardwareMonitor funcionando com o programa real — P-03: falta resultado de laboratório validado
- **✓ ok** · --monitor e exportação — src/NovaisBoost.App/MonitorView.cs contém /csv/
- **✓ ok** · Todas as métricas têm estado válido e fonte — 162 entradas, 162 IDs únicos, 0 sem estado/fonte válido; total exigido 162
