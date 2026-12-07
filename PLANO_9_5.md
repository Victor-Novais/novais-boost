# NOVAIS boost — Plano de Ação 9,5 (Parte 4 do roadmap)

> **Documento de execução.** Leva o produto da nota **6,2** para **9,5 em todas as 26 áreas** avaliadas e de **52%** para
> **100% das 136 métricas de mercado**, além de corrigir todos os bugs conhecidos.
>
> Base: avaliação de 03/12/2026 em `main` (`8fcaa5c`): build com 0 avisos, 487 testes passando, `--diagnostico --json` e
> `--doctor --json` executados em modo leitura no PC de desenvolvimento. O artefato da avaliação está em
> https://claude.ai/artifact/MTxMZdovbLZT5pJkWT9Neb (privado).
>
> Este plano **substitui a ordem** das fases pendentes da Parte 3 (F26 a F32): elas continuam existindo, com os mesmos
> números, mas ampliadas e reordenadas aqui. As fases novas vão de **F33 a F40**.

---

## Sumário

0. [Como usar este documento](#0-como-usar-este-documento)
1. [Ponto de partida e meta](#1-ponto-de-partida-e-meta)
2. [O que significa "100%" e "9,5"](#2-o-que-significa-100-e-95)
3. [Regras de execução](#3-regras-de-execução)
4. [Trilhas, pré-requisitos e o que depende de você](#4-trilhas-pré-requisitos-e-o-que-depende-de-você)
5. [Registro de bugs](#5-registro-de-bugs)
6. [Arquitetura de telemetria (base das métricas)](#6-arquitetura-de-telemetria)
7. [Roadmap: ondas, fases e marcos](#7-roadmap-ondas-fases-e-marcos)
8. [Fases detalhadas](#8-fases-detalhadas)
9. [Critério 9,5 por área (rubrica de auditoria)](#9-critério-95-por-área)
10. [Riscos e mitigação](#10-riscos-e-mitigação)
11. [Governança: portões, versões e acompanhamento](#11-governança)
- [Apêndice A — Catálogo das 136 métricas com fonte e fase](#apêndice-a--catálogo-das-136-métricas)
- [Apêndice B — Matriz do laboratório](#apêndice-b--matriz-do-laboratório)
- [Apêndice C — Matriz de jogos e anti-cheat](#apêndice-c--matriz-de-jogos-e-anti-cheat)
- [Apêndice D — Modelo de registro de validação](#apêndice-d--modelo-de-registro-de-validação)

---

## 0. Como usar este documento

- **Ordem obrigatória:** as fases seguem a seção 7. Uma fase só começa quando as dependências estão com status ✅
  (implementada **e** validada pelo portão da fase, seção 11).
- **Uma fase por sessão de trabalho.** Use o modelo de prompt em `PROMPT_F33.md` (seção "Modelo para as próximas fases").
- **Cada tarefa tem ID** (`F34.3`, `BUG-02`...). Commits, PRs, CHANGELOG e testes citam o ID.
- **Status** fica na tabela P4.2 do `PLANO_DE_ACAO.md`. Este documento é a especificação; aquele é o painel.
- Onde estiver escrito **(verificar)**, o dado depende de fonte externa que muda com o tempo (nome de coluna, API,
  política de anti-cheat). Confirme antes de codar; se não der, implemente atrás de detecção e marque como
  `experimental`.

---

## 1. Ponto de partida e meta

### 1.1 Estado em 03/12/2026

| Item | Valor |
|---|---|
| Código | ~26.100 linhas (Core, App, GUI, dados, testes, scripts) |
| Testes | 487 (412 Core + 75 App), 0 falhas, 0 avisos |
| Catálogo | 44 ajustes JSON, **0 `measured`**, 7 reparos + 1 por serviço crítico |
| Fases | F0 a F25b implementadas; **nenhuma validada em hardware real** (portão V) |
| Nota geral | **6,2 / 10** |
| Cobertura de métricas | **52%** (51 medidas, 22 parciais, 47 faltando, 16 exigem driver) |
| Saúde do PC de desenvolvimento | 56/100 (3 desligamentos inesperados, ReBAR off, driver de 01/2026, C: 13% livre) |

### 1.2 Notas de hoje e meta por área

| # | Área | Hoje | Meta | Fases que levam à meta |
|---|---|---|---|---|
| A01 | FPS médio | 5 | 9,5 | F30, F26, F28 |
| A02 | 1% / 0,1% low | 6 | 9,5 | F30, F35, F26 |
| A03 | Latência de input | 6 | 9,5 | F35, F30, F37 |
| A04 | Latência DPC/ISR | 7 | 9,5 | F35, F26 |
| A05 | Rede para jogos | 6,5 | 9,5 | F37, F36 |
| A06 | Leveza do app | 7 | 9,5 | F38 |
| A07 | Benchmark e estatística | 8 | 9,5 | F35, F26 |
| A08 | Evidência por ajuste | 4 | 9,5 | F26, F32 |
| A09 | Diagnóstico | 8,5 | 9,5 | F36, F33 |
| A10 | Modo Reparar | 8,5 | 9,5 | F26, F30 |
| A11 | Reversibilidade e backup | 9 | 9,5 | F33, F26 |
| A12 | Anti-cheat | 8,5 | 9,5 | F28, F26 |
| A13 | Validação em hardware real | 2,5 | 9,5 | F26 (e o portão de todas) |
| A14 | Cobertura desktop | 6 | 9,5 | F28 |
| A15 | Cobertura notebook | 4 | 9,5 | F27 |
| A16 | GPU AMD e Intel | 4 | 9,5 | F36, F28 |
| A17 | Windows e arquitetura | 4 | 9,5 | F29 |
| A18 | Configuração dentro dos jogos | 4,5 | 9,5 | F30 |
| A19 | Instalação e primeiro uso | 7 | 9,5 | F31, F39 |
| A20 | Distribuição e confiança | 3 | 9,5 | F31 |
| A21 | Engenharia e testes | 9 | 9,5 | F33 |
| A22 | Transparência | 9 | 9,5 | F39 |
| A23 | Automação (Guardian, cronogramas) | 8 | 9,5 | F27, F38, F26 |
| A24 | Debloat e privacidade | 7 | 9,5 | F30 |
| A25 | Idioma | 5 | 9,5 | F32 |
| A26 | Amplitude de métricas | 5,2 | 9,5 | F34, F35, F36 |

---

## 2. O que significa "100%" e "9,5"

### 2.1 Cobertura 100% das métricas

Cada uma das 136 métricas do Apêndice A termina **obrigatoriamente** em um destes estados:

| Estado | Significado | Conta como coberta? |
|---|---|---|
| `native` | O NOVAIS boost mede sozinho, sem nada instalado além dele | Sim |
| `bridge` | Medida lendo uma ferramenta confiável que o usuário já usa (HWiNFO, LibreHardwareMonitor), sem driver nosso | Sim, quando a ferramenta está presente; senão cai em `declared` |
| `declared` | Não existe fonte pública sem driver. A interface diz "indisponível sem driver de kernel", explica o porquê e indica a ponte | Sim (é um estado explícito, testado e documentado) |

**Regra de 100%:** nenhuma métrica pode ficar sem estado, sem coletor ou sem texto. Isso é garantido por teste
(`MetricCatalogIsComplete`, F34) e reportado por `NOVAIS boost.exe --metricas`.

**Meta numérica:** **116 `native` garantidas** (85%), até **123** quando a fonte condicional existe na máquina (marcadores de latência do jogo, PMC, ADLX), e **13 `bridge`** com `declared` de reserva. Hoje são 51 `native`.

### 2.2 Nota 9,5 numa área

Uma área só recebe 9,5 quando **todos** os critérios dela na seção 9 estão cumpridos **com evidência** (link para
teste, relatório de laboratório ou registro de validação). Sem evidência, a nota máxima da área é 8.

A auditoria final (F40) refaz a avaliação com o mesmo método de 03/12/2026 e mais o `scripts/audit.ps1`, que calcula
de forma automática o que é calculável (cobertura de métricas, testes, cobertura de código, ajustes `measured`, textos
traduzidos, budgets de desempenho).

### 2.3 Limites que este plano respeita

- **Sem driver de kernel próprio** (P2.0 item 4 e regra 6 do `AGENTS.md`). É por isso que existem `bridge` e `declared`.
- **Sem promessa de FPS fixo.** A nota de FPS mede quanto do ganho disponível em cada PC o produto encontra e entrega,
  provado no laboratório (seção 9, A01).
- Notas que dependem de **hardware, certificado ou usuários reais** só fecham quando a trilha L ou P (seção 4) entrega.

---

## 3. Regras de execução

Valem para todas as fases, além do `AGENTS.md` e da P2.0.

1. **Backup, dry-run e `detect/apply/revert` testado** em todo tipo novo de ação (receita da P2.0 item 2).
2. **Nunca aplicar ajuste real na máquina de desenvolvimento** (regra 7). Leitura é permitida; escrita só em VM ou
   nas máquinas do laboratório (Apêndice B).
3. **Definição de pronto de cada tarefa:**
   - código com 0 avisos (`-warnaserror`) e analisadores ligados (F33.6);
   - testes novos: caminho feliz, falha, dado ausente/corrompido e (quando houver escrita) reversão interrompida;
   - textos novos em `data/i18n/pt-BR.json` **e** `en-US.json` via `Strings.T`;
   - log de toda ação;
   - README, `docs/LANCAMENTO.md` (checklist) e CHANGELOG atualizados;
   - status no `PLANO_DE_ACAO.md` (P4.2).
4. **Métricas novas** entram primeiro no `data/metrics.json` (F34) e só depois ganham coletor.
5. **Tudo que mede tem fonte visível:** cada valor exibido carrega a fonte (`source`) no JSON e no relatório.
6. **Budgets de desempenho** (F38) são verificados na CI a partir da F38; nenhuma fase posterior pode estourá-los.
7. **Sem commit direto na `main`:** um branch por fase (`parte4-fXX`), PR com a lista de IDs entregues.
8. **Decisão ambígua:** escolher a opção mais segura, registrar em `docs/DECISOES.md` (data, fase, decisão, motivo)
   e seguir.

---

## 4. Trilhas, pré-requisitos e o que depende de você

O plano tem três trilhas. A trilha C é executável por um agente; L e P dependem de você.

| Trilha | Quem | O que é |
|---|---|---|
| **C — Código** | Agente / desenvolvedor | Todas as tarefas de implementação das fases |
| **L — Laboratório** | Você (com roteiro pronto) | Executar validações em VM e PCs reais, rodar cenários, preencher registros |
| **P — Produto** | Você | Decisões, contas, certificados, compras, publicação |

### 4.1 Pré-requisitos da trilha P (com prazo para não travar a trilha C)

| ID | Item | Desbloqueia | Precisa estar pronto antes de |
|---|---|---|---|
| P-01 | VM Windows 11 limpa (Hyper-V) + Windows Sandbox habilitado | Portão V de todas as fases | F26 |
| P-02 | Seu PC "limpo": rodar **Reverter tudo** + remover restos do SilvaBoostFps (pelo Modo Reparar) | Linha de base do laboratório | F26 |
| P-03 | Acesso a hardware: notebook com dGPU, notebook só iGPU, uma Radeon (RX 6000+), uma Intel Arc, um PC fraco (8 GB) | F26, F27, F28, F36 | F26 (pode ser emprestado; ver Apêndice B) |
| P-04 | Decisão: modelo de negócio e licença (grátis, freemium, open source) | F31, F32, termos | F31 |
| P-05 | Certificado de assinatura (Azure Trusted Signing ou OV) — **verificar** elegibilidade no Brasil | F31, auto-update | F31 |
| P-06 | Repositório público ou site para releases (`latest.json`) | F31 | F31 |
| P-07 | Conta Cloudflare (Worker + D1) para a base coletiva e relatórios de erro | F32 | F32 |
| P-08 | Decisão: suportar Windows 10 22H2 (fora de suporte desde 14/10/2025) | F29 | F29 |
| P-09 | Contas de jogos para teste de anti-cheat (contas secundárias, nunca a principal) | F26, F28 | F26 |
| P-10 | Revisor de inglês (nativo ou profissional) para `en-US` | F32 | F32 |
| P-11 | Domínio e e-mail de suporte (para `docs/PRIVACIDADE.md` e termos) | F31 | F31 |

**Se um pré-requisito P atrasar:** a fase segue com tudo que é código, e o critério que depende dele fica pendente com
o ID do pré-requisito na tabela de status. A nota da área não passa de 8 até ele chegar.

---

## 5. Registro de bugs

Todos entram na **F33**, exceto onde indicado. Cada correção vem com um teste que falharia antes dela.

| ID | Severidade | Onde | Problema | Correção | Teste |
|---|---|---|---|---|---|
| BUG-01 | Alta | `DoctorProbe.cs:54`, `WindowsHardwareProbe.ReadOptimizers`, `Diagnostics.cs:300,394` | O `--doctor` diz "nenhum otimizador" e o diagnóstico mostra o plano "SilvaBoostFps". O doctor só procura programas instalados/processos; restos (plano de energia, afinidade de interrupções, BCD, valores de latência) não contam | Criar `OptimizerTraces` no Core, alimentado por: programas, processos, planos de energia não padrão com nome conhecido (`data/optimizers.json` ganha `powerPlanNames`), afinidade de interrupções forçada e achados do Modo Reparar. Doctor e diagnóstico passam a usar a mesma fonte | `DoctorAndDiagnosticsAgreeOnOptimizerTraces` |
| BUG-02 | Média | `HardwareProbe.cs:96`, `DeepProbe.cs:200` | GPU integrada aparece com "PCIe x16 Gen 4" (sem significado para iGPU) | Não ler PCIe quando `IsIntegrated`; regra de PCIe ignora iGPU; relatório omite o campo | `IntegratedGpuHasNoPcieLink` |
| BUG-03 | Média | `DoctorProbe.cs:26-28` | O doctor espera 5 s por `Win32_PerfFormattedData_PerfOS_Memory`, que o app não usa mais | Remover do doctor (ou mover para `--doctor --completo` com 1,5 s em paralelo). Meta: `--doctor` < 3 s | `DoctorDoesNotWaitForUnusedCounters` + budget F38 |
| BUG-04 | Média | `Benchmark.FindPresentMon`, `build.ps1` | Em execução de desenvolvimento (`dotnet run`/bin) o PresentMon não existe; benchmark não roda | `scripts/fetch-tools.ps1` (mesmo download e SHA256 do build) + target MSBuild que copia `tools\` para o `bin` quando o arquivo existe em cache | `DevBuildFindsPresentMonWhenCached` |
| BUG-05 | Média | `Performance.cs` (`FrameAnalysis.Compute`) | "1% low" só existe como média dos 1% mais lentos. Ferramentas de mercado também usam o **percentil** (P99 → FPS). Comparações com CapFrameX dão números diferentes | Calcular as duas definições, nomear claramente ("1% low (média)" e "1% low (percentil)") e documentar em `docs/METRICAS.md` | `OnePercentLowBothDefinitions` |
| BUG-06 | Baixa | `FrameAnalysis.StutterFactor` | Travada com limiar único (2× a mediana). Em 360 FPS, 2× a mediana é imperceptível; em 30 FPS, 2× é enorme | Travada = quadro > 2× a mediana **e** > mediana + 8 ms (configurável); classes leve/média/grave | `StutterUsesAbsoluteAndRelativeThresholds` |
| BUG-07 | Baixa | `Diagnostics` (nota de saúde) | A nota caiu de 64 para 56 sem histórico; o usuário não sabe o que piorou | Histórico em `reports/` + "o que mudou desde o último diagnóstico" | `HealthScoreDiffListsChanges` |
| BUG-08 | Baixa | `FrameAnalysis.Compute` | P99 calculado por índice arredondado; com poucas amostras diverge do método de interpolação usado pelo mercado | Percentil por interpolação linear (mesmo método em todos os percentis) | `PercentilesUseLinearInterpolation` |
| BUG-09 | Média | Catálogo `data/bloat/appx.json`, `data/bloat/oem.json` | `storeId`s e nomes de serviço OEM nunca conferidos em PC real | Validação L na F26; teste que impede `storeId` vazio | `AppxEntriesHaveStoreIds` + registro V |
| BUG-10 | Média | `FxProperties` (áudio, F19) | Permissão de escrita não confirmada | Detectar acesso antes de oferecer o ajuste; marcar indisponível se negado | `AudioTweakHiddenWithoutWriteAccess` |
| BUG-11 | Baixa | `data/baselines.json` | Valores de referência do teste rápido não conferidos | Recalibrar com o laboratório (F26) | Registro V |
| BUG-12 | — | Todo o código | Caça sistemática | F33.6 a F33.9 (analisadores, fuzzing, mutação, cobertura) | — |
| BUG-13 | Alta | `Diagnostics.Software`, `data/repairs/cpu-mitigations.json` | Mitigações de CPU desligadas aparecem só como vestígio de otimizador | Emitir `cpu-mitigations-off` como Warning a partir da detecção do reparo, com uma única penalidade para o mesmo vestígio | `CpuMitigationsOffIsWarning`, `MitigationsAreCountedOnceAndRemainInOptimizerTraces` |
| BUG-26 | Baixa | `ThreadCpuSource.cs` | A série de CPU mantinha contadores de threads encerradas e podia misturar processos que reutilizassem o mesmo PID | Medir diferenças apenas entre amostras consecutivas do mesmo processo, identificado por PID e início | `ThreadCountersUseOnlyConsecutiveSamplesFromTheSameProcess`, `MissingForegroundAndReusedProcessIdsDoNotPublishReadings` |
| BUG-27 | Baixa | `GameLibrary.cs` | Manifesto Epic válido como JSON com `InstallLocation` de outro tipo interrompia a descoberta | Ignorar o campo com tipo inesperado e continuar lendo os outros manifestos | `LauncherLocationsAcceptValidMetadataAndKeepScanningAfterMalformedFiles` |
| BUG-28 | Alta | `DxgiSource.cs` | Consultar o orçamento de VRAM podia encerrar o processo com erro nativo | Usar os identificadores e a ordem de métodos COM do Windows SDK e liberar fábrica e adaptadores | `VramBudgetReadersReleaseWindowsAdaptersAndAllowTheProviderToBeAbsent` |
| BUG-29 | Baixa | `SensorBridgeSource.cs` | Um registro de sensor curto podia invadir o campo do registro seguinte | Validar o tamanho de cada registro antes de ler os nomes e as unidades | `HeaderAndPerRecordBoundsAreCheckedBeforeReadingSensorNames` |
| BUG-30 | Média | `DeepProbe.cs`, `ExistingMetrics.cs` | `--diagnostico` podia esperar uma busca online do Windows Update. Dados indisponíveis apareciam como ausência de pendências | Consultar somente o cache com prazo, reutilizar a busca em andamento e manter `SY-22` indisponível quando o estado for desconhecido | `PendingUpdatesAreReadFromCacheWithoutUpgradingTheService`, `TimedOutReadsReuseTheInFlightSearch`, `UpdateStatusKeepsUnknownStateButPreservesKnownPendingChanges` |
| BUG-31 | Média | `scripts/perf-budget.ps1`, `data/audit.json` | A interpolação do código de saída impedia o PowerShell de executar a medição. A auditoria procurava o número 633 apenas no código de teste | Delimitar a variável de saída e contar os modelos e IDs distintos nos catálogos usados pelos testes | Medição F38 com dois pacotes `win-x64`, `CpuCatalogTests` e `GpuCatalogTests` |
| BUG-32 | Crítica | `ManagedPc.ActiveEnrollments` | PCs pessoais com Windows 11 têm inscrições criadas pelo próprio sistema (`Local Authority`, `Deploy Authority`, `Cloud Authority`). Elas contavam como MDM, o PC virava "gerenciado" e nenhum ajuste era aplicado | Ignorar os provedores internos do Windows; Intune e outros MDMs continuam contando | `ManagedPcTests.EnrollmentsWindowsCreatesOnPersonalPcsDoNotMakeThePcManaged`; `--otimizar` no PC de desenvolvimento passou a montar o plano |
| BUG-33 | Média | `OptimizationView`, `ConsoleUi` | Ajuste bloqueado por PC gerenciado aparecia no relatório como "hardware incompatível" | Motivo próprio `managedPc` em pt-BR e en-US | `RunReportTests` |
| BUG-34 | Baixa | `RunReportPrivacyRedactor` | Num PC chamado "NOVAIS", o relatório trocava o nome do produto por "[removido]" | O nome público do produto nunca é redigido; o resto do texto continua | `RunReportTests.RedactionKeepsTheProductNameWhenThePcSharesAWordWithIt` |
| BUG-35 | Baixa | `ProofView.LatestReport` (testes) | Dois testes liam a pasta real de relatórios do usuário e falhavam ou passavam conforme o que havia nela | Sobrecarga com a pasta do usuário explícita; os testes passam `null` | `RepairAndFileAdapterTests`, `ViewFlowTests` |
| BUG-14 | Alta | `Benchmark.Capture` (argumentos do PresentMon) | O PresentMon 2.6 só grava `MsPCLatency` com `--track_pc_latency` e `FrameType` com `--track_frame_type`; o app não passava as opções, então LT-01 e os quadros gerados nunca eram lidos | Passar as duas opções e ler as colunas de `CsvOutput.cpp` da v2.6.0 | `PresentMonArgumentsTrackLatencyAndFrameType`, `ReadsEveryPresentMon26Column` |
| BUG-15 | Média | `TelemetryHost.Sample` | Uma única amostra acima do orçamento desligava a fonte até o fim da sessão; no `--monitor` real de 10 min, o PDH parou aos 97 s e a memória aos 144 s | Desligar só depois de 3 estouros seguidos | `OneSlowSampleDoesNotCloseASource` |
| BUG-16 | Baixa | `ExistingMetrics.Hardware` (RM-06) | A frequência por pente usava só o slot; placas que chamam o slot de cada canal de "DIMM 1" juntavam os pentes numa série e escondiam o segundo | Dimensão "banco / slot" | `MemoryModulesWithTheSameSlotNameStayApart` |
| BUG-17 | Baixa | `GamePresetFiles`, `AppServices`, `Program.Help` | A resolução de presets por conta assumia `\\` e os testes portáveis inicializavam `PackageManager` WinRT fora do Windows; a ajuda também interpretava colchetes como markup | Normalizar separadores antes de expandir `*`, usar um adaptador Store indisponível fora do Windows e escapar a linha da ajuda | `PresetResolverFindsOnlyExistingAccountFilesAndKeepsThePlainFileForReview`, `CliHelpVersionAndJsonErrorsExitBeforeAnySystemAction` |
| BUG-18 | Média | Cobertura App no Windows CI; F26/F27 e branches F36/F38 | F26/F36/F38 e F27 ficaram abaixo de 70% depois das mudanças de laboratório, notebook e bateria | Cobrir planos/fallbacks com fakes; injetar leituras nativas/WMI e testar projeções de notebook; confirmar >=70% nos dois runners Windows. Resolvido: F26 70,10/70,03; F36 70,06/70,14; F38 70,02/70,18; F27 70,15/70,31 (CI 47188116428) | `LaboratoryViewTests`, `PortableFallbackReportsUnsupportedOperationsWithoutCallingWindowsApis`, `BatteryTelemetryTests`, `FormFactorProbeTests`, `NotebookProbeTests` |
| BUG-19 | Média | `Telemetry/VendorGpuSources.cs` | A fonte ADLX simulada enviava velocidade de ventoinha como temperatura da VRAM e milivolts em uma métrica em volts | Ler `GPUMemoryTemperature` e converter a tensão para volts antes de publicar | `AdlxSourcePublishesOnlyItsDeclaredReadings`, `ReadsTheLatestRadeonSampleAndFreesEveryReferenceBeforeTerminating` |
| BUG-20 | Baixa | `ProgramFlowTests.UnknownHardwareKeepsDiagnosisAndBlocksAdvancedDirectApplicationBeforeBackup` | O aviso pt-BR de hardware desconhecido tem 194 caracteres; no console de teste de 140 colunas a quebra caía entre `--doctor` e `--json`, então o teste falhava em máquinas pt-BR e passava na CI (en-US) | Desenhar a tela do teste com 240 colunas; o texto ao usuário não muda | O próprio teste, executado com `LANG=pt_BR.UTF-8` e `en_US.UTF-8` |
| BUG-21 | Média | `SensorBridgeSource.Map` | O limite PPT era publicado como potência da CPU, e a temperatura de junção da memória como hotspot da GPU | Conferir rótulos de limite e VRAM antes dos mais genéricos | `BridgePublishesSupportedDimensionsWithTheirOriginalSource` |

---

## 6. Arquitetura de telemetria

Base comum para levar todas as métricas a `native`/`bridge`/`declared`. Construída na **F34** e usada por F35, F36 e
pelo relatório.

### 6.1 Componentes

```
data/metrics.json                     catálogo: id, área, nome pt/en, unidade, "maior é melhor", estado, fonte, fase
src/NovaisBoost.Core/Telemetry/
  MetricCatalog.cs                    carrega e valida metrics.json (schema em data/metrics.schema.json)
  MetricSample.cs                     (MetricId, Timestamp, Value, Source, Quality)
  MetricSeries.cs                     ring buffer por métrica, agregações (média, min, máx, p50/p95/p99/p99.9, desvio)
  TelemetrySession.cs                 janela de captura, alinhamento de tempo entre fontes, exportação
  Coverage.cs                         conta native/bridge/declared e gera o relatório de cobertura
src/NovaisBoost.App/Telemetry/
  ITelemetrySource.cs                 Start/Stop/Sample, métricas que fornece, custo estimado
  Sources/PerfCounterSource.cs        PDH (contadores do Windows), sem WMI formatado
  Sources/NvmlSource.cs               NVIDIA (NVML)
  Sources/DxgiSource.cs               VRAM budget/uso por adaptador (qualquer fabricante)
  Sources/AdlxSource.cs               AMD (ADLX)            [F36]
  Sources/IgclSource.cs               Intel Arc (IGCL)       [F36]
  Sources/PresentMonSource.cs         frames e latência      [F35]
  Sources/EtwKernelSource.cs          DPC/ISR, CSwitch, ReadyThread, PMC [F35/F36]
  Sources/SmbiosSource.cs             RAM (tipo 17), placa
  Sources/CfgMgrSource.cs             PCIe de GPU e NVMe
  Sources/WlanSource.cs               Wi-Fi                  [F37]
  Sources/HwinfoBridge.cs             memória compartilhada do HWiNFO (verificar limites da versão gratuita)
  Sources/LhmBridge.cs                WMI do LibreHardwareMonitor (root\LibreHardwareMonitor)
  TelemetryHost.cs                    orquestra fontes, respeita budget de CPU (F38)
```

### 6.2 Regras

- Cada fonte tem **fake** nos testes e declara o custo (CPU, tempo). O host recusa fontes que estourem o budget.
- Amostragem padrão 1 Hz (frames: por quadro via PresentMon). Modo `--monitor` 2 Hz.
- Exportação: `--monitor --csv <arquivo>`, JSON no relatório, seção "Telemetria" no HTML.
- **Pontes:** só leitura; nunca instalam nada; detectam a ferramenta, versão e se a exportação está ligada; mostram
  como ligar.

### 6.3 Comandos novos

| Comando | Faz |
|---|---|
| `--metricas [--json]` | Lista as 136 métricas, estado, fonte e cobertura total |
| `--monitor [--segundos N] [--csv arq]` | Painel ao vivo no terminal (Spectre), por área |
| `--capturar <jogo> [--segundos N]` | Benchmark + telemetria completa alinhada no tempo |

---

## 7. Roadmap: ondas, fases e marcos

### 7.1 Visão geral

| Onda | Fase | Nome | Duração | Depende de | Trilhas |
|---|---|---|---|---|---|
| 0 Estabilizar | **F33** | Bugs e qualidade de engenharia | 1,5 sem | — | C |
| 1 Medir tudo | **F34** | Catálogo de métricas e motor de telemetria | 2 sem | F33 | C |
| 1 | **F35** | Frames e latência a 100% | 2,5 sem | F34 | C |
| 1 | **F36** | CPU, GPU, RAM, disco, sistema a 100% + pontes + AMD/Intel | 3,5 sem | F34 | C, L (Radeon/Arc) |
| 2 Provar | **F26** | Portão V e laboratório de prova (ampliada) | 3 sem | F35, F36, P-01..03, P-09 | C, L |
| 2 | **F38** | Leveza e desempenho do próprio app | 1 sem | F34 | C |
| 3 Cobrir | **F27** | Notebook de primeira classe | 3 sem | F26 | C, L |
| 3 | **F28** | Cobertura universal de hardware e anti-cheat | 3,5 sem | F26 | C, L |
| 3 | **F29** | Windows 10, ARM64 e edições | 2,5 sem | F26, P-08 | C, L |
| 4 Ganhar | **F30** | Mais ganho real (jogos, BIOS, driver, debloat) | 4 sem | F26 | C, L |
| 4 | **F37** | Rede e entrada a 9,5 | 2 sem | F36 | C, L |
| 5 Produto | **F39** | Experiência, transparência e documentação | 3 sem | F30 | C |
| 5 | **F31** | Distribuição confiável (em paralelo desde F33) | 2 sem | P-04..06, P-11 | C, P |
| 5 | **F32** | Base coletiva ativa e idioma 100% | 3 sem | F26, F31, P-07, P-10 | C, P |
| 6 Auditar | **F40** | Auditoria 9,5 e versão 3.0 | 1,5 sem | todas | C, L |

**Total:** ~38 semanas para uma pessoa em tempo integral (≈ 9 meses). Com F31 em paralelo e a trilha L rodando junto,
o caminho crítico fica em ~34 semanas.

### 7.2 Caminho crítico

`F33 → F34 → F35/F36 → F26 → F30 → F39 → F32 → F40`

F27, F28, F29, F37 e F38 correm entre F26 e F39 sem bloquear o caminho crítico se houver mais de uma pessoa.

### 7.3 Marcos de versão

| Versão | Conteúdo | Notas esperadas |
|---|---|---|
| **v1.4** | F33 + F34 + F35 + F36 | Amplitude de métricas 9,5; engenharia 9,5; diagnóstico 9 |
| **v1.5** | F26 + F38 | Validação, evidência, benchmark, leveza ≥ 9 |
| **v2.0** | F27 + F28 + F29 + F37 | Notebook, desktop, AMD/Intel, Windows, rede ≥ 9 |
| **v2.5** | F30 + F39 + F31 | FPS, jogos, debloat, distribuição, instalação ≥ 9 |
| **v3.0** | F32 + F40 | Todas as áreas ≥ 9,5 com evidência |

---

## 8. Fases detalhadas

Formato de cada fase: objetivo · áreas que sobem · tarefas · testes · pronto quando · riscos.

---

### F33 — Bugs e qualidade de engenharia (1,5 semana)

**Objetivo:** zerar os bugs conhecidos e instalar as redes de segurança que impedem bugs novos.
**Áreas:** A21 9 → 9,5 · A09 8,5 → 9 · A11 9 → 9,3 · A06 (doctor) · A07 (definições de frame).

| ID | Tarefa | Detalhe |
|---|---|---|
| F33.1 | BUG-01 a BUG-08 | Conforme seção 5 |
| F33.2 | BUG-10 | Detecção de permissão do `FxProperties` |
| F33.3 | `docs/METRICAS.md` | Definição exata de cada métrica de frame (fórmula, janela, unidade), com exemplos numéricos usados nos testes |
| F33.4 | `docs/DECISOES.md` | Registro de decisões (seção 3, regra 8), começando pelas decisões já tomadas (sem driver, AboveNormal, etc.) |
| F33.5 | Histórico de diagnóstico | `reports/history.jsonl` com nota e achados; base do BUG-07 |
| F33.6 | Analisadores | `Directory.Build.props`: `AnalysisLevel=latest-recommended`, `EnforceCodeStyleInBuild=true`, `TreatWarningsAsErrors=true`; corrigir tudo que aparecer; `.editorconfig` com as regras escolhidas |
| F33.7 | Cobertura de código | coverlet na CI; meta **Core ≥ 90%** linhas e **App ≥ 70%**; relatório publicado como artefato da CI; a CI falha abaixo da meta |
| F33.8 | Testes de mutação | Stryker.NET no Core (`TweakEngine`, `SnapshotManager`, `BenchmarkSession`, `Diagnostics`, `GameConfig`): **score ≥ 75%**; job semanal na CI |
| F33.9 | Fuzzing de parsers | Testes por propriedade (FsCheck) para CSV do PresentMon, SMBIOS, ini/KeyValues/cfg/json de jogos, `$I` da Lixeira, `bcdedit`, `netsh`: nunca lançam exceção não tratada e nunca corrompem arquivo |
| F33.10 | Testes de queda | Reversão interrompida em 3 pontos (antes do backup, no meio do lote, depois do lote) para **todos** os tipos de ação |
| F33.11 | CI ampliada | Matriz `windows-2022` e `windows-2025`; job de testes Core em `ubuntu-latest` (garante Core portátil); cache de NuGet; tempo total < 15 min |

**Testes:** um por bug (seção 5) + metas de cobertura e mutação na CI.
**Pronto quando:** todos os BUG-01..08 e 10 fechados; cobertura e mutação nas metas; CI verde nas duas imagens;
`--doctor` < 3 s neste PC.
**Riscos:** analisadores geram centenas de avisos → corrigir por pasta, um commit por regra.

---

### F34 — Catálogo de métricas e motor de telemetria (2 semanas)

**Objetivo:** a fundação da seção 6. Ao fim, toda métrica tem estado, e as que já existem passam pelo motor novo.
**Áreas:** A26 5,2 → 7 · A22 9 → 9,3.

| ID | Tarefa | Detalhe |
|---|---|---|
| F34.1 | `data/metrics.json` + schema | As 136 métricas do Apêndice A, com `id` (ex.: `FR-07`), área, nomes pt/en, unidade, `higherIsBetter`, `state` alvo, `source`, `phase`, `declaredReason` |
| F34.2 | Core de telemetria | `MetricCatalog`, `MetricSample`, `MetricSeries` (ring buffer + agregações por interpolação linear), `TelemetrySession`, `Coverage` |
| F34.3 | `ITelemetrySource` + `TelemetryHost` | Registro de fontes, custo declarado, budget, alinhamento de tempo (QPC) |
| F34.4 | `PerfCounterSource` (PDH) | Trocar leituras por `Win32_PerfFormattedData_*` por PDH direto (mais rápido, sem timeout de WMI) |
| F34.5 | Migrar fontes existentes | NVML, SMBIOS, cfgmgr32, Guardian, latência DPC/ISR e PresentMon passam a publicar `MetricSample` |
| F34.6 | `--metricas` | Tabela e JSON com estado, fonte e cobertura total |
| F34.7 | `--monitor` | Painel ao vivo Spectre (por área), `--csv` |
| F34.8 | Teste `MetricCatalogIsComplete` | Toda métrica tem estado; toda `native`/`bridge` tem fonte registrada; toda `declared` tem motivo pt/en |
| F34.9 | Relatório | Seção "Telemetria" no HTML e no JSON do diagnóstico, com fonte de cada valor |

**Pronto quando:** `--metricas` lista 136 métricas; as 51 já medidas aparecem como `native` pelo motor novo; teste de
catálogo verde; `--monitor` roda 10 min sem vazamento de memória (teste de longa duração local).

---

### F35 — Frames e latência a 100% (2,5 semanas)

**Objetivo:** paridade com CapFrameX + FrameView em frames, e decomposição completa da latência.
**Áreas:** A02 → 8 · A03 → 8,5 · A04 → 8,5 · A07 → 9 · A26 → 8.

| ID | Tarefa | Detalhe |
|---|---|---|
| F35.1 | Colunas do PresentMon 2 | Ler todas as colunas da 2.6 relevantes **(verificar nomes)**: `MsCPUBusy`, `MsCPUWait`, `MsGPULatency`, `MsGPUTime`, `MsGPUBusy`, `MsGPUWait`, `MsVideoBusy`, `MsAnimationError`, `MsDisplayLatency`, `MsDisplayedTime`, `MsUntilDisplayed`, `MsPCLatency`, `MsClickToPhotonLatency`, `MsAllInputToPhotonLatency`, `FrameType`, `PresentMode`, `AllowsTearing`. Coluna ausente → métrica `declared` para aquela captura |
| F35.2 | Estatísticas de frame | P99.9 (FR-06), desvio padrão e coeficiente de variação (FR-07), histograma + curva de percentis (FR-10), travadas por minuto e classes (FR-08, FR-11, BUG-06) |
| F35.3 | Frame pacing (FR-09) | A partir de `MsAnimationError` (quando houver) e da variação entre quadros consecutivos (|Δ| médio e p95) |
| F35.4 | Quadros perdidos (FR-12) | Quadros não exibidos (`MsDisplayedTime` NA / `FrameType`), em número e % |
| F35.5 | Fila de render (FR-13) | `MsCPUWait` + `MsGPULatency` → "quadros esperando"; alerta quando a fila cresce (fila de pré-render alta = latência) |
| F35.6 | Decomposição da latência | Barra empilhada no relatório: entrada → jogo (LT-03) → render (LT-04) → fila da GPU (LT-05) → tela (LT-06); total = PC latency (LT-01) |
| F35.7 | Polling do teclado e confirmação do mouse | `bInterval` do endpoint USB via IOCTL do hub (`IOCTL_USB_GET_NODE_CONNECTION_INFORMATION_EX`, como o USBView) para teclado (LT-08) e mouse; Raw Input continua para o mouse |
| F35.8 | Latência de agendamento (LT-12) e migração de threads (CP-17) | ETW `CSwitch` + `ReadyThread` na sessão de kernel existente: tempo de "pronto até rodar" por thread do jogo (p50/p99), migrações/s |
| F35.9 | Latência de interrupção USB (LT-09) | ISR/DPC do `USBXHCI.sys` separados por controlador (já há atribuição por driver) |
| F35.10 | Validação cruzada | Script `scripts/compare-capframex.ps1`: mesma captura CSV lida pelo NOVAIS e pelo CapFrameX → diferença ≤ 0,5% em FPS médio e 1% low (percentil) |
| F35.11 | Relatório v2 | Seções novas no HTML: distribuição, pacing, latência decomposta, comparação A/B por métrica |

**Pronto quando:** Frames 13/13 e Latência 12/12 em `native` (exceto onde o jogo não expõe marcadores: estado
`declared` por captura, explicado); teste de fixtures com CSV real do PresentMon 2.6 (gravado na VM ou no laboratório).
**Riscos:** nomes de coluna mudam entre versões → mapa de aliases + teste com CSV de cada versão suportada.

---

### F36 — CPU, GPU, RAM, disco e sistema a 100%, pontes e AMD/Intel (3,5 semanas)

**Objetivo:** fechar as áreas CPU, GPU, RAM, Armazenamento e Sistema do Apêndice A.
**Áreas:** A26 → 9,5 · A09 → 9,5 · A16 → 7 (8,5 após validação) · A05 (base de rede).

| ID | Tarefa | Detalhe |
|---|---|---|
| F36.1 | CPU por núcleo e por tipo | PDH `Processor Information(*)`: `% Processor Utility`, `% Processor Performance`, `Processor Frequency`, `% C1/C2/C3 Time`, `% Performance Limit`; agrupar P-cores × E-cores e CCD pela topologia de CPU Sets (CP-01..07, CP-11, CP-14) |
| F36.2 | Por thread (CP-03) | Top threads do jogo por tempo de CPU (`NtQuerySystemInformation`/`Thread` PDH) |
| F36.3 | Sistema (CP-15, CP-16) | `System\Context Switches/sec`, `Interrupts/sec` |
| F36.4 | Contadores de hardware (CP-19, CP-20) | IPC e cache misses via **ETW PMC** (perfis de PMU do Windows, como o WPR) **(verificar** suporte por CPU e com VBS ligado). Sem suporte → `declared` |
| F36.5 | Energia da CPU (CP-08) | Contador `Energy Meter`/`Power Meter` do Windows quando a plataforma expõe (EMI); senão ponte |
| F36.6 | Temperatura e limites da CPU (CP-09, 10, 12, 13) | Ponte HWiNFO/LHM; senão `declared` com explicação |
| F36.7 | GPU NVIDIA completa | NVML: clocks (núcleo, memória), clock efetivo por amostragem, consumo, limite de energia, carga do controlador de memória, ventoinha, PCIe throughput (GP-02..04, 08, 09, 15, 16) |
| F36.8 | GPU qualquer fabricante | DXGI `QueryVideoMemoryInfo` (GP-14) e PDH `GPU Engine`/`GPU Adapter Memory` (GP-18) |
| F36.9 | AMD via ADLX (B6) | Bindings (SWIG do ADLX SDK) para telemetria: uso, clocks, temperatura, hotspot, consumo, VRAM, ventoinha; e as configurações já modeladas em `AmdSettingAction` |
| F36.10 | Intel Arc via IGCL (B7) | Somente leitura: telemetria, ReBAR, driver |
| F36.11 | Hotspot, temperatura de VRAM, tensão (GP-06, 07, 10) | ADLX quando AMD; ponte HWiNFO para NVIDIA; senão `declared` |
| F36.12 | RAM | Commit e limite exibidos e usados em regra (RM-03, 04), rank por SMBIOS `Attributes` (RM-14), CL nominal pelo part number com tabela por fabricante (RM-08), page faults, hard faults, paginação (RM-17, 18, 20), tamanho da memória comprimida (RM-19) |
| F36.13 | Timings de RAM (RM-07, 09..12, 15, 16) | Ponte HWiNFO quando exposto; senão `declared` |
| F36.14 | Disco | PDH `PhysicalDisk`: latência, fila, tempo ativo (DK-07..09); teste rápido ganha escrita sequencial e 4K aleatório leitura/escrita com `FILE_FLAG_NO_BUFFERING` em arquivo temporário de 1 GB (DK-01..06); link PCIe do NVMe pelo cfgmgr32 (DK-13, 14); driver de armazenamento (DK-16) |
| F36.15 | Sistema | Tempo de boot (evento 100 do Diagnostics-Performance, SY-04), atividade de disco por processo (SY-12), serviços completos com tipo de início × padrão (SY-07), tarefas agendadas de terceiros (SY-09), VBS em execução via `Win32_DeviceGuard` (SY-16), Hyper-V via `HypervisorPresent` (SY-18), firewall via `MSFT_NetFirewallProfile` (SY-21), updates pendentes e reinício pendente (SY-22), dispositivos com erro via `ConfigManagerErrorCode` (SY-23) |
| F36.16 | Regras novas de diagnóstico | Pelo menos 15 regras usando as métricas novas: NVMe em link reduzido, RAM com rank misto, page faults graves durante o jogo, GPU limitada por energia com folga térmica, jogo preso em E-cores, C-states profundos com latência alta, dispositivo com erro, boot > 60 s, firewall desligado, VRAM acima do orçamento, disco com fila alta no jogo etc. |
| F36.17 | Pontes | `HwinfoBridge` (memória compartilhada; **verificar** limite da versão gratuita) e `LhmBridge` (WMI). Tela "Sensores avançados" explica como ligar |

**Pronto quando:** `--metricas` mostra ≥ 116 `native` (até 123 com as fontes condicionais) e o restante `bridge`/`declared`; ADLX e IGCL com fakes e
testes; validação em Radeon e Arc registrada pela trilha L (senão o critério A16 fica pendente com P-03).
**Riscos:** ADLX via SWIG é trabalhoso → começar por telemetria; PMC pode não funcionar com VBS → `declared`.

---

### F26 — Portão V e laboratório de prova (3 semanas, ampliada)

**Objetivo:** provar tudo em hardware real e transformar "documentado" em "medido".
**Áreas:** A13 2,5 → 9,5 · A08 4 → 8,5 · A07 → 9,5 · A04 → 9,5 · A10 → 9,5 · A11 → 9,5 · A12 → 9.

| ID | Tarefa | Detalhe |
|---|---|---|
| F26.1 | Portão V completo | Executar o checklist de F12 a F25b e F33 a F36 na VM + PCs do Apêndice B; registro no formato do Apêndice D em `docs/VALIDACAO.md` |
| F26.2 | Laboratório | 6 máquinas do Apêndice B; cada uma com linha de base limpa (Windows atualizado, drivers oficiais, nenhum otimizador) |
| F26.3 | Cenários repetíveis | `data/bench-scenarios.json`: para cada jogo da matriz (Apêndice C), como iniciar, onde ficar, duração, configuração gráfica fixa, número de rodadas; prefira benchmarks embutidos (F1, SotTR, Cyberpunk, R6) e replays (Fortnite, CS2 demo) |
| F26.4 | Executor do laboratório | `--laboratorio <cenario> --grupo <id> --rodadas 5`: A/B com reinício entre lados quando exigido, salva tudo em `lab/<maquina>/<data>/` |
| F26.5 | Promoção `measured` | Cada grupo (energia, latência, serviços, debloat, GPU, rede, Guardian) testado em ≥ 3 classes de hardware. `RealGain` em ≥ 2 classes sem `Worse` em nenhuma → `measured` para essas classes |
| F26.6 | Rebaixar o que não prova | `WithinNoise` em todas as classes → sai dos níveis (vai para Custom) com a nota "sem ganho medido" |
| F26.7 | `docs/RESULTADOS.md` | Tabela pública: ajuste × classe × FPS/1% low/latência com IC 95% e N |
| F26.8 | Validação cruzada de medição | DPC/ISR comparado com LatencyMon (máximo por driver dentro de 10%); frames com CapFrameX (F35.10); polling com ferramenta de referência |
| F26.9 | Reparos | `scripts/vm-damage.ps1` ampliado para cobrir todos os reparos e os restos dos otimizadores mais comuns; `--reparar` restaura; reinício saudável |
| F26.10 | Reversibilidade total | `scripts/vm-test.ps1` em todas as edições: exporta registro/serviços/tarefas/BCD/plano, aplica nível 3 + presets + Guardian, reverte, exporta de novo → diff vazio |
| F26.11 | Anti-cheat | Matriz do Apêndice C com nível 3 + Guardian: jogo abre, joga 15 min, sem aviso de anti-cheat |
| F26.12 | BUG-09 e BUG-11 | Conferir `storeId`s, serviços OEM e `baselines.json` com os dados do laboratório |

**Pronto quando:** `docs/VALIDACAO.md` com todas as fases "ok"; ≥ 80% dos ajustes dos níveis 1 e 2 `measured` em ≥ 1
classe; diffs vazios; matriz de anti-cheat completa.
**Riscos:** ruído alto em jogos online → priorizar benchmarks embutidos; falta de hardware → P-03 (Apêndice B lista
alternativas como PCs de amigos e lan houses com autorização).

---

### F38 — Leveza e desempenho do próprio app (1 semana)

**Objetivo:** o otimizador não pode pesar no PC.
**Áreas:** A06 7 → 9,5 · A23 → 9.

| ID | Tarefa | Detalhe |
|---|---|---|
| F38.1 | Budgets | `data/budgets.json`: Guardian parado < 0,1% CPU e < 30 MB; `--monitor` < 1% CPU; diagnóstico < 15 s (p95); `--doctor` < 3 s; abertura do menu < 1,5 s; exe ≤ tamanho atual + 10% |
| F38.2 | Medição | `scripts/perf-budget.ps1` mede os budgets e falha se estourar; job na CI (Windows) e no laboratório |
| F38.3 | Otimizações | ReadyToRun/trimming onde seguro; inicialização preguiçosa de fontes; cache de consultas lentas; WMI fora do caminho quente |
| F38.4 | BenchmarkDotNet | Microbenchmarks de `FrameAnalysis`, `BenchmarkSession` (10.000 reamostragens), parsers |
| F38.5 | README | Números medidos (B9) com data e máquina |

**Pronto quando:** todos os budgets medidos e verdes em 3 máquinas do laboratório e na CI.

---

### F27 — Notebook de primeira classe (3 semanas)

Mantém as tarefas 27.1 a 27.9 da seção 7 do `ANALISE_COMPLETA.md`, com estes acréscimos:

| ID | Tarefa | Detalhe |
|---|---|---|
| F27.10 | Telemetria de bateria | Taxa de descarga, desgaste, ciclos (`BatteryStatus`, `powercfg /batteryreport` resumido) no `--monitor` |
| F27.11 | Perfis tomada × bateria no motor | `compat` `laptop-ac-only` aplicado pelo Guardian ao trocar a fonte, com reversão automática |
| F27.12 | Modo do fabricante | Leitura documentada (ASUS, Lenovo, HP, Dell, MSI) **(verificar** APIs públicas) e recomendação; nada gravado sem API oficial |
| F27.13 | Validação | 2 notebooks (dGPU com MUX e só iGPU) no laboratório, com A/B de energia e preset |

**Áreas:** A15 4 → 9,5 · A23 → 9,5.
**Pronto quando:** perfil "Notebook" com ajustes `measured`; nenhum ajuste que gaste bateria aplicado em `dc`
(teste `LaptopNeverGetsBatteryHostileTweaks` estendido); validação nos 2 notebooks.

---

### F28 — Cobertura universal de hardware e anti-cheat (3,5 semanas)

Mantém 28.1 a 28.6 da análise, com estes acréscimos:

| ID | Tarefa | Detalhe |
|---|---|---|
| F28.7 | Base de CPUs | `data/cpus.json` com famílias desde 2017 (Zen 1 a Zen 5, Intel 6ª a Core Ultra 200, mobile H/HX/U, APUs, Snapdragon X): topologia esperada, X3D, híbrido, iGPU, notas de BIOS. Teste com ≥ 300 nomes reais de CPU: 100% classificados |
| F28.8 | Base de GPUs por PCI ID | `data/gpus.json` (vendor/device ID → família, integrada/dedicada, suporte a HAGS/ReBAR/AV1). Teste com ≥ 200 IDs |
| F28.9 | Ajustes AMD/Intel validados | Configurações ADLX (Anti-Lag, Chill, Boost, Enhanced Sync, HYPR-RX) aplicadas e revertidas numa Radeon; IGCL só leitura na Arc |
| F28.10 | Anti-cheat por versão | `data/anticheat.json` com jogo, anti-cheat, exigências (Secure Boot, TPM, HVCI), data de conferência; aviso quando o ajuste conflita; revisão mensal agendada |
| F28.11 | Hardware desconhecido | Caminho genérico: diagnóstico completo + nível 1 + convite a enviar `--doctor --json` |

**Áreas:** A14 6 → 9,5 · A16 → 9,5 · A12 → 9,5 · A01/A02 (perfis certos).

---

### F29 — Windows 10, ARM64 e edições (2,5 semanas)

Mantém 29.1 a 29.5 da análise. Acréscimos:

| ID | Tarefa | Detalhe |
|---|---|---|
| F29.6 | `compat.os` em todos os ajustes | `win10`, `win11`, build mínimo; teste que exige o campo |
| F29.7 | Matriz de VMs | Win10 22H2, Win11 23H2, 24H2, 25H2; Home, Pro, Education, LTSC, IoT; `vm-test.ps1` em cada uma |
| F29.8 | ARM64 | Build `win-arm64` na CI; fontes que não existem em ARM (NVAPI/NVML) desligadas com `declared`; PresentMon ARM64 **(verificar)** |
| F29.9 | PC gerenciado | Domínio/Intune/MDM → somente leitura, com explicação |

**Áreas:** A17 4 → 9,5. (Se P-08 decidir não suportar o Windows 10, a nota máxima da área é 9: registrar em DECISOES.)

---

### F30 — Mais ganho real: jogos, BIOS, driver e debloat (4 semanas)

Mantém 30.1 a 30.9 da análise. Acréscimos:

| ID | Tarefa | Detalhe |
|---|---|---|
| F30.10 | 12 jogos com preset validado | CS2, Fortnite, R6, Apex, Marvel Rivals, PUBG, Rocket League, Overwatch 2 (guia), Valorant (guia ou arquivo **verificar**), COD (beta por título), Dota 2, LoL (guia). Arquivos reais, `testedVersion`, detecção de mudança de versão que bloqueia o preset até nova validação |
| F30.11 | Reflex/Anti-Lag/limite em todos os presets | Onde o arquivo controla; `FrameCap.For` por monitor e VRR |
| F30.12 | Assistente de BIOS | `data/bios-paths.json` (ASUS, MSI, Gigabyte, ASRock; AM4, AM5, LGA1700, LGA1851) para EXPO/XMP, ReBAR, iGPU, PBO, C-states, Above 4G |
| F30.13 | Assistente de driver | Versão instalada × última oficial (fontes públicas dos fabricantes **verificar**), link e guia de instalação limpa |
| F30.14 | Modo 1 comando | `--otimizar --confirmar`: diagnóstico → recomendado (só `measured`/`documented`) → backup → aplicar → reiniciar se preciso → provar → relatório |
| F30.15 | Debloat no nível do O&O | `data/privacy.json` com cada item documentado (mapeamento para a configuração oficial), todos reversíveis; tabela de paridade em `docs/PRIVACIDADE-AJUSTES.md` |
| F30.16 | Reparos novos | Restos dos otimizadores mais comuns (planos, afinidade, timers, MMCSS, serviços, tarefas, BCD), pelo menos 15 reparos no total |
| F30.17 | Cache de shader | Limpeza só após troca de driver detectada e com o jogo fechado |

**Áreas:** A01 → 9,5 · A02 → 9,5 · A03 → 9,5 · A18 → 9,5 · A24 → 9,5 · A10 → 9,5.
**Pronto quando:** cada preset aplicado/revertido byte a byte com o jogo real; ganhos do Apêndice B registrados em
`docs/RESULTADOS.md`; paridade de privacidade documentada.

---

### F37 — Rede e entrada a 9,5 (2 semanas)

| ID | Tarefa | Detalhe |
|---|---|---|
| F37.1 | Wi-Fi (NW-09) | `WlanQueryInterface`/`WlanGetNetworkBssList`: sinal (dBm), canal, banda, largura, padrão (Wi-Fi 5/6/7), redes vizinhas no mesmo canal; recomendações |
| F37.2 | Rota (NW-10) | Traceroute ICMP com TTL até o servidor do jogo; perda e latência por salto; identifica se o problema é casa, operadora ou servidor |
| F37.3 | Nota de bufferbloat | A–F por aumento de latência sob carga (download e upload) |
| F37.4 | Servidores por jogo | `data/servers.json` para os 12 jogos da F30 (regiões oficiais quando públicas) |
| F37.5 | Monitor de rede no jogo | Ping/jitter/perda durante a captura, alinhados com os frames |
| F37.6 | Entrada | Relatório de entrada: polling mouse/teclado, controlador USB compartilhado, aceleração, Raw Input |

**Áreas:** A05 → 9,5 · A03 → 9,5.

---

### F39 — Experiência, transparência e documentação (3 semanas)

| ID | Tarefa | Detalhe |
|---|---|---|
| F39.1 | Primeiro uso guiado | Assistente no terminal e na GUI: termo → diagnóstico → recomendado → revisão → aplicar → provar, em ≤ 3 decisões |
| F39.2 | `--explicar <id>` | Para cada ajuste, reparo e métrica: o que faz, por quê, fonte oficial, evidência medida, risco, como reverter |
| F39.3 | Paridade da GUI | Todas as telas do terminal existem na GUI (diagnóstico, métricas, monitor, prova, reparar, jogos, Guardian, cronogramas, configurações) |
| F39.4 | Acessibilidade | Terminal sem depender de cor (ícones/texto em cada estado); GUI com navegação por teclado e leitor de tela |
| F39.5 | Manual | `docs/MANUAL.md` (pt e en): instalação, cada tela, cada comando, perguntas frequentes, solução de problemas |
| F39.6 | Relatório compartilhável | HTML com cartão-resumo, comparação antes × depois e link para os resultados públicos |

**Áreas:** A19 → 9,5 · A22 → 9,5.

---

### F31 — Distribuição confiável (2 semanas, em paralelo)

Mantém 31.1 a 31.5 da análise. Acréscimos:

| ID | Tarefa | Detalhe |
|---|---|---|
| F31.6 | Releases reprodutíveis | Build determinístico, SHA256 publicado, SBOM (CycloneDX) |
| F31.7 | Reputação | Envio ao WDSI a cada release; checagem no VirusTotal com meta ≤ 1 detecção em 70 |
| F31.8 | winget e Scoop | Manifestos e PR nos repositórios oficiais |
| F31.9 | Instalador preferindo release assinado | Passo 2 do `bootstrap.ps1` ligado |

**Áreas:** A20 3 → 9,5 · A19 → 9,5.

---

### F32 — Base coletiva ativa e idioma 100% (3 semanas)

Mantém 32.1 a 32.4. Acréscimos:

| ID | Tarefa | Detalhe |
|---|---|---|
| F32.5 | Extração total de textos | Todas as telas, regras do Core, ajustes, métricas e reparos; teste que falha com qualquer texto fixo visível |
| F32.6 | Revisão do inglês | P-10 revisa `en-US.json` e o manual |
| F32.7 | Painel público de evidências | Página estática com agregados por classe de hardware |
| F32.8 | Promoção automática | Com dados reais: N ≥ 30, IC acima de zero, sem `Worse` |

**Áreas:** A08 → 9,5 · A25 → 9,5.

---

### F40 — Auditoria 9,5 e versão 3.0 (1,5 semana)

| ID | Tarefa | Detalhe |
|---|---|---|
| F40.1 | `scripts/audit.ps1` | Calcula: cobertura de métricas, testes, cobertura de código, mutação, % `measured`, textos traduzidos, budgets, validações registradas |
| F40.2 | Auditoria manual | Rubrica da seção 9, item por item, com link da evidência, em `docs/AUDITORIA.md` |
| F40.3 | Reavaliação de mercado | Mesmo método da avaliação de 03/12/2026, com as ferramentas atualizadas |
| F40.4 | Correções finais | Tudo que a auditoria apontar abaixo de 9,5 |
| F40.5 | Versão 3.0 | Release assinado, notas de versão, resultados públicos |

**Pronto quando:** as 26 áreas ≥ 9,5 com evidência e `audit.ps1` verde.

---

## 9. Critério 9,5 por área

Cada linha é um checklist. A área só tem 9,5 com **todos** os itens comprovados.

| Área | Critérios para 9,5 | Evidência |
|---|---|---|
| A01 FPS médio | (1) No laboratório, PCs com problema de configuração ganham ≥ 5% de FPS médio com IC 95% acima de zero seguindo as recomendações; (2) nenhum grupo de ajustes com `Worse` em qualquer classe; (3) presets validados em ≥ 12 jogos; (4) assistente de BIOS e driver para os achados de maior ganho | `RESULTADOS.md`, `VALIDACAO.md` |
| A02 1% / 0,1% low | (1) Ganho de 1% low com IC acima de zero em PCs com bloat ou "estragados"; (2) as duas definições de 1% low; (3) travadas classificadas por gravidade; (4) zero piora | `RESULTADOS.md`, testes F35 |
| A03 Latência de input | (1) Latência decomposta (entrada, jogo, render, fila, tela) em todo jogo com marcadores; (2) Reflex/Anti-Lag/limite aplicados por preset; (3) redução de PC latency medida em ≥ 5 jogos; (4) polling de mouse e teclado | `RESULTADOS.md`, F35/F37 |
| A04 DPC/ISR | (1) ETW por driver validado em VM + 3 PCs; (2) diferença ≤ 10% para o LatencyMon no máximo por driver; (3) dica específica para os 30 drivers mais comuns | `VALIDACAO.md`, `data/driver-hints.json` |
| A05 Rede | (1) Wi-Fi completo, traceroute por salto, nota de bufferbloat; (2) servidores de 12 jogos; (3) rede monitorada durante a captura; (4) validado em cabo e Wi-Fi | F37 + `VALIDACAO.md` |
| A06 Leveza | Todos os budgets da F38 medidos e verdes na CI e em 3 PCs | `perf-budget.ps1` |
| A07 Benchmark | (1) Cenários repetíveis para ≥ 8 jogos; (2) coeficiente de variação entre rodadas < 3% nos cenários embutidos; (3) paridade com CapFrameX ≤ 0,5%; (4) A/B com IC 95% e reinício entre lados | `RESULTADOS.md`, F35.10 |
| A08 Evidência | (1) ≥ 80% dos ajustes de nível 1–2 `measured` em ≥ 3 classes; (2) nenhum `experimental` nos níveis; (3) base coletiva recebendo dados e promovendo automaticamente | `audit.ps1`, painel F32 |
| A09 Diagnóstico | (1) ≥ 65 regras (hoje ~50); (2) cada regra com teste de disparo/não disparo; (3) zero falso positivo nas 6 máquinas do laboratório; (4) diagnóstico < 15 s; (5) histórico e diferença entre execuções | testes, `VALIDACAO.md` |
| A10 Reparar | (1) ≥ 15 reparos; (2) `vm-damage.ps1` cobre todos; (3) restauração validada com reinício saudável | `VALIDACAO.md` |
| A11 Reversibilidade | (1) Diff vazio após aplicar tudo e reverter em todas as edições; (2) queda de energia em 3 pontos recuperada; (3) mutação ≥ 75% no motor | `vm-test.ps1`, Stryker |
| A12 Anti-cheat | (1) Matriz do Apêndice C completa sem aviso; (2) `anticheat.json` conferido no último mês; (3) teste que garante que processo protegido nunca é tocado sem opt-in | Apêndice C, testes |
| A13 Validação | Portão V "ok" em todas as fases, em VM + ≥ 3 PCs reais, com data e máquina | `VALIDACAO.md` |
| A14 Desktop | (1) 100% dos ≥ 300 nomes de CPU e ≥ 200 IDs de GPU classificados; (2) topologia real; (3) caminho de hardware desconhecido | testes F28 |
| A15 Notebook | (1) Perfis tomada × bateria; (2) MUX/Optimus detectado; (3) modo do fabricante lido; (4) validado em 2 notebooks com ganho medido | `VALIDACAO.md`, `RESULTADOS.md` |
| A16 GPU AMD/Intel | (1) Telemetria ADLX e IGCL; (2) ajustes ADLX aplicados/revertidos; (3) validado em Radeon e Arc | `VALIDACAO.md` |
| A17 Windows | (1) Win10 22H2 (se P-08 = sim) e Win11 23H2–25H2; (2) ARM64 publicado e validado; (3) matriz de edições; (4) PC gerenciado em modo leitura | `vm-test.ps1` por edição |
| A18 Jogos | (1) 12 jogos com preset ou guia validado; (2) `testedVersion` e bloqueio por versão nova; (3) aplicar/reverter byte a byte com o jogo real | testes + `VALIDACAO.md` |
| A19 Instalação | (1) VM limpa → app aberto < 5 min; (2) winget; (3) release assinado; (4) primeiro uso em ≤ 3 decisões | F31, F39 |
| A20 Distribuição | (1) Authenticode; (2) WDSI por release; (3) VirusTotal ≤ 1/70; (4) auto-update funcionando com rollback; (5) SBOM e SHA256 | release |
| A21 Engenharia | (1) 0 avisos com analisadores; (2) cobertura Core ≥ 90%, App ≥ 70%; (3) mutação ≥ 75%; (4) fuzzing dos parsers; (5) CI em 2 imagens + Core em Linux | CI |
| A22 Transparência | (1) `--explicar` para todo ajuste, reparo e métrica; (2) fonte em todo valor exibido; (3) `RESULTADOS.md` e `DECISOES.md` públicos; (4) builds reprodutíveis | F39, F31 |
| A23 Automação | (1) Guardian validado tomada × bateria, com e sem anti-cheat; (2) budgets do Guardian; (3) cronogramas validados com notificação | `VALIDACAO.md`, F38 |
| A24 Debloat | (1) Paridade documentada com os itens oficiais equivalentes ao O&O ShutUp10++; (2) todos reversíveis e testados; (3) nada que quebre Store, Xbox (X3D) ou updates | `PRIVACIDADE-AJUSTES.md` |
| A25 Idioma | (1) 0 textos fixos (teste); (2) en-US revisado por P-10; (3) manual em pt e en | testes, F32 |
| A26 Métricas | (1) 136/136 com estado; (2) ≥ 116 `native` em toda máquina do laboratório e 123 onde as fontes condicionais existem; (3) pontes HWiNFO/LHM funcionando; (4) `--monitor` e exportação | `--metricas`, `audit.ps1` |

---

## 10. Riscos e mitigação

| ID | Risco | Prob. | Impacto | Mitigação |
|---|---|---|---|---|
| R-01 | Falta de hardware para validar (Radeon, Arc, notebooks) | Alta | Alto | P-03 cedo; Apêndice B com alternativas (empréstimo, comunidade, beta testers com `--laboratorio` e envio de resultados) |
| R-02 | Colunas do PresentMon mudam | Média | Médio | Aliases + fixtures por versão + versão fixa embutida |
| R-03 | Anti-cheat muda regras | Média | Alto | `anticheat.json` com data, revisão mensal, contas secundárias (P-09), nunca tocar processo protegido |
| R-04 | ADLX/IGCL difíceis de integrar | Alta | Médio | Começar por telemetria; manter `AmdSettingAction` atrás de fake até validar |
| R-05 | Ganhos medidos pequenos (perto do ruído) | Alta | Médio | Comunicação honesta; foco em diagnóstico, presets e reparo, onde o ganho é grande |
| R-06 | Certificado indisponível para pessoa física | Média | Alto | Verificar Azure Trusted Signing; alternativa: certificado OV via CNPJ (P-05) |
| R-07 | Falso positivo de antivírus | Média | Alto | Assinatura, WDSI, sem empacotadores suspeitos, SBOM |
| R-08 | Ponte HWiNFO limitada na versão gratuita | Média | Baixo | LHM como alternativa; `declared` como reserva |
| R-09 | Escopo grande para uma pessoa | Alta | Alto | Caminho crítico (7.2), marcos curtos, cortar em v2.5 se preciso sem perder segurança |
| R-10 | Windows 25H2/26H1 muda chaves | Média | Médio | `compat.os` + revalidação a cada versão do Windows |
| R-11 | LGPD na base coletiva | Baixa | Alto | Consentimento, sem dado pessoal, `PRIVACIDADE.md`, revisão jurídica antes de publicar |

---

## 11. Governança

### 11.1 Portões por fase

1. **Portão C (código):** build 0 avisos, testes, cobertura/mutação nas metas, budgets (a partir da F38).
2. **Portão V (validação):** checklist da fase em `docs/LANCAMENTO.md` executado em VM + ≥ 1 PC real, registrado em
   `docs/VALIDACAO.md` (Apêndice D).
3. **Portão A (área):** critérios da seção 9 afetados pela fase revisados e atualizados em `docs/AUDITORIA.md`.

Status possíveis na P4.2: `⏳ pendente`, `🛠 em andamento`, `✅C implementada`, `✅ validada`, `⛔ bloqueada (P-xx)`.

### 11.2 Ritual por fase

1. Ler este plano, a fase e as dependências.
2. Branch `parte4-fXX`.
3. Implementar tarefa por tarefa (commit por ID).
4. Portão C → PR → portão V (trilha L) → portão A.
5. Atualizar P4.2, CHANGELOG, README, LANCAMENTO.
6. Merge.

### 11.3 Métricas do projeto (acompanhamento semanal)

| Indicador | Base do plano | 04/12/2026 | Meta v3.0 |
|---|---|---|---|
| Métricas `native` | 51 / 136 | 117 `native`, 15 `bridge`, 4 `declared` | ≥ 116 `native` (até 123) |
| Ajustes por evidência | 0 `measured` | 44 ajustes, 36 `documented`, 8 `experimental`, 0 `measured` | ≥ 80% `measured` nos níveis 1–2 |
| Testes | 487 | 1.075 (701 Core, 374 App) | ≥ 1.200 |
| Avisos | — | 0 | 0 |
| Cobertura Core / App | (medir na F33) | ~92% / 70,02%–70,31% nas CIs das fases; 71,60% / 71,48% na App na integração | ≥ 90% / ≥ 72% |
| Mutação (Core crítico) | (medir na F33) | 83,6% | ≥ 75% |
| Fases validadas (portão V) | 0 | 0 | todas |
| Regras de diagnóstico | ~50 | ~69 | ≥ 65 |
| Reparos | 7 + serviços | 7 + serviços | ≥ 15 + serviços |
| Jogos com preset ou guia | 0 | 4 presets (CS2, Fortnite, Apex, R6) | 12 |
| Notas da seção 9 | Média 6,2 | Média 7,0; A14 e A21 em 9,5 | 26 áreas em 9,5 com evidência |

---

## Apêndice A — Catálogo das 136 métricas

Legenda de estado: **N** native · **B** bridge (com `declared` de reserva) · **D** declared.
"Hoje": ✅ medido · 🟡 parcial · ❌ falta · ⛔ exige driver.

### A.1 Frames (13)

| ID | Métrica | Hoje | Alvo | Fonte alvo | Fase |
|---|---|---|---|---|---|
| FR-01 | Average FPS | ✅ | N | PresentMon | — |
| FR-02 | 1% Low FPS | ✅ | N | PresentMon (média e percentil, BUG-05) | F33 |
| FR-03 | 0.1% Low FPS | ✅ | N | PresentMon (média e percentil) | F33 |
| FR-04 | Average Frametime | ✅ | N | PresentMon | — |
| FR-05 | P99 Frametime | ✅ | N | PresentMon (interpolação, BUG-08) | F33 |
| FR-06 | P99.9 Frametime | 🟡 | N | PresentMon | F35 |
| FR-07 | Frametime Variance | ❌ | N | Desvio padrão e CV dentro da captura | F35 |
| FR-08 | Frametime Spikes | 🟡 | N | Limiar relativo + absoluto, classes | F33/F35 |
| FR-09 | Frame Pacing | ❌ | N | `MsAnimationError` + Δ entre quadros | F35 |
| FR-10 | Frame Time Distribution | ❌ | N | Histograma e curva de percentis | F35 |
| FR-11 | Stutter Frequency | 🟡 | N | Travadas por minuto | F35 |
| FR-12 | Frame Drops | ❌ | N | `MsDisplayedTime`/`FrameType` | F35 |
| FR-13 | Render Queue | ❌ | N | `MsCPUWait` + `MsGPULatency` | F35 |

### A.2 Latência (12)

| ID | Métrica | Hoje | Alvo | Fonte alvo | Fase |
|---|---|---|---|---|---|
| LT-01 | System Latency | 🟡 | N* | `MsPCLatency` (*D por captura sem marcadores) | F35 |
| LT-02 | Input Latency | 🟡 | N* | `MsClickToPhotonLatency`/`MsAllInputToPhotonLatency` | F35 |
| LT-03 | Game Latency | ❌ | N* | Colunas do PresentMon 2 | F35 |
| LT-04 | Render Latency | ❌ | N | `MsGPUTime` + espera | F35 |
| LT-05 | GPU Queue Latency | ❌ | N | `MsGPULatency` | F35 |
| LT-06 | Display Latency | ❌ | N | `MsDisplayLatency` (latência interna do painel: D) | F35 |
| LT-07 | Mouse Polling Rate | ✅ | N | Raw Input + `bInterval` | F35 |
| LT-08 | Keyboard Polling Rate | ❌ | N | `bInterval` do endpoint via IOCTL do hub | F35 |
| LT-09 | USB Interrupt Latency | 🟡 | N | ETW ISR/DPC do `USBXHCI.sys` por controlador | F35 |
| LT-10 | DPC Latency | ✅ | N | ETW por driver | F26 (validar) |
| LT-11 | ISR Duration | ✅ | N | ETW por driver | F26 (validar) |
| LT-12 | Scheduling Latency | ❌ | N | ETW `ReadyThread`/`CSwitch` | F35 |

### A.3 CPU (20)

| ID | Métrica | Hoje | Alvo | Fonte alvo | Fase |
|---|---|---|---|---|---|
| CP-01 | CPU Total Usage | 🟡 | N | PDH `% Processor Utility` | F36 |
| CP-02 | Per-Core Usage | ❌ | N | PDH por núcleo | F36 |
| CP-03 | Per-Thread Usage | ❌ | N | Threads do jogo | F36 |
| CP-04 | P-Core Usage | ❌ | N | PDH + CPU Sets (`EfficiencyClass`) | F36 |
| CP-05 | E-Core Usage | ❌ | N | Idem | F36 |
| CP-06 | CPU Effective Clock | 🟡 | N | `% Processor Performance` × base | F36 |
| CP-07 | CPU Core Clock | 🟡 | N | `Processor Frequency` por núcleo | F36 |
| CP-08 | CPU Package Power | ⛔ | B | `Energy Meter` do Windows (quando exposto) → HWiNFO/LHM | F36 |
| CP-09 | CPU Temperature | ⛔ | B | HWiNFO/LHM | F36 |
| CP-10 | CPU Package Temperature | ⛔ | B | HWiNFO/LHM | F36 |
| CP-11 | CPU Thermal Throttling | 🟡 | N | `% Performance Limit` + ponte para o motivo | F36 |
| CP-12 | Power Limit Throttling | 🟡 | B | Ponte (motivo do limite) | F36 |
| CP-13 | Current Limit Throttling | ⛔ | B | Ponte | F36 |
| CP-14 | CPU C-State Residency | ❌ | N | PDH `% C1/C2/C3 Time` | F36 |
| CP-15 | Context Switches | ❌ | N | PDH `System` | F36 |
| CP-16 | Interrupt Rate | ✅ | N | PDH | — |
| CP-17 | Thread Migration | ❌ | N | ETW `CSwitch` | F35 |
| CP-18 | CPU Ready/Wait Time | ❌ | N | ETW `ReadyThread` | F35 |
| CP-19 | Cache Misses | ⛔ | N/D | ETW PMC (verificar) → D | F36 |
| CP-20 | IPC | ⛔ | N/D | ETW PMC (verificar) → D | F36 |

### A.4 GPU (20)

| ID | Métrica | Hoje | Alvo | Fonte alvo | Fase |
|---|---|---|---|---|---|
| GP-01 | GPU Utilization | ✅ (NVIDIA) | N | NVML / ADLX / IGCL / PDH | F36 |
| GP-02 | GPU Core Clock | ❌ | N | NVML / ADLX / IGCL | F36 |
| GP-03 | GPU Memory Clock | ❌ | N | Idem | F36 |
| GP-04 | GPU Effective Clock | ❌ | N | Média por amostragem | F36 |
| GP-05 | GPU Temperature | ✅ (NVIDIA) | N | NVML / ADLX / IGCL | F36 |
| GP-06 | GPU Hotspot | ⛔ | N/B | ADLX (AMD); ponte HWiNFO (NVIDIA) | F36 |
| GP-07 | VRAM Temperature | ⛔ | N/B | ADLX quando exposto; ponte | F36 |
| GP-08 | GPU Power Draw | ❌ | N | NVML / ADLX | F36 |
| GP-09 | GPU Power Limit | ❌ | N | NVML / ADLX | F36 |
| GP-10 | GPU Voltage | ⛔ | B | Ponte; ADLX se exposto | F36 |
| GP-11 | GPU Thermal Throttling | ✅ | N | NVML / ADLX | F36 |
| GP-12 | GPU Power Throttling | ✅ | N | NVML / ADLX | F36 |
| GP-13 | VRAM Usage | ✅ | N | NVML / DXGI | — |
| GP-14 | VRAM Budget | ❌ | N | DXGI `QueryVideoMemoryInfo` | F36 |
| GP-15 | GPU Memory Bandwidth | ❌ | N | Carga do controlador × largura teórica (estimativa marcada) | F36 |
| GP-16 | GPU Memory Controller Load | ❌ | N | NVML `utilization.memory` / ADLX | F36 |
| GP-17 | GPU Busy | ✅ | N | PresentMon | — |
| GP-18 | GPU Engine Utilization | ❌ | N | PDH `GPU Engine` | F36 |
| GP-19 | PCIe Link Speed | ✅ | N | cfgmgr32 (sem iGPU, BUG-02) | F33 |
| GP-20 | PCIe Link Width | ✅ | N | cfgmgr32 | — |

### A.5 RAM (21)

| ID | Métrica | Hoje | Alvo | Fonte alvo | Fase |
|---|---|---|---|---|---|
| RM-01 | Total Physical RAM | ✅ | N | `GetPerformanceInfo` + SMBIOS | — |
| RM-02 | Available RAM | ✅ | N | `GetPerformanceInfo` | — |
| RM-03 | Committed Memory | 🟡 | N | `GetPerformanceInfo` | F36 |
| RM-04 | Commit Limit | 🟡 | N | Idem | F36 |
| RM-05 | Memory Usage | ✅ | N | — | — |
| RM-06 | Memory Frequency | ✅ | N | SMBIOS tipo 17 | — |
| RM-07 | Memory Timings | ⛔ | B | Ponte HWiNFO (quando exposto) | F36 |
| RM-08 | CAS Latency | 🟡 | N | CL nominal do part number (tabela por fabricante); real via ponte | F36 |
| RM-09 | tRCD | ⛔ | B | Ponte | F36 |
| RM-10 | tRP | ⛔ | B | Ponte | F36 |
| RM-11 | tRAS | ⛔ | B | Ponte | F36 |
| RM-12 | Command Rate | ⛔ | B | Ponte | F36 |
| RM-13 | Memory Channels | ✅ | N | SMBIOS | — |
| RM-14 | Memory Rank | ❌ | N | SMBIOS tipo 17 `Attributes` | F36 |
| RM-15 | Memory Controller Clock | ⛔ | B | Ponte | F36 |
| RM-16 | Memory Gear Mode | ⛔ | B | Ponte | F36 |
| RM-17 | Page Faults | ❌ | N | PDH `Memory\Page Faults/sec` | F36 |
| RM-18 | Hard Page Faults | ❌ | N | PDH `Memory\Pages Input/sec` | F36 |
| RM-19 | Memory Compression | 🟡 | N | Estado + memória do processo "Memory Compression" | F36 |
| RM-20 | Paging Activity | ❌ | N | PDH `Paging File`, `Pages/sec` | F36 |
| RM-21 | Standby Memory | ✅ | N | Leitura nativa | — |

### A.6 Armazenamento (16)

| ID | Métrica | Hoje | Alvo | Fonte alvo | Fase |
|---|---|---|---|---|---|
| DK-01 | Disk Read Speed | 🟡 | N | Teste rápido (seq + 4K) | F36 |
| DK-02 | Disk Write Speed | ❌ | N | Teste rápido | F36 |
| DK-03 | Random Read IOPS | ❌ | N | 4K sem cache | F36 |
| DK-04 | Random Write IOPS | ❌ | N | 4K sem cache | F36 |
| DK-05 | Sequential Read | ✅ | N | Teste rápido | — |
| DK-06 | Sequential Write | ❌ | N | Teste rápido | F36 |
| DK-07 | Disk Latency | ❌ | N | PDH `Avg. Disk sec/Read/Write` | F36 |
| DK-08 | Queue Depth | ❌ | N | PDH `Current Disk Queue Length` | F36 |
| DK-09 | Active Time | ❌ | N | PDH `% Idle Time` | F36 |
| DK-10 | Disk Temperature | ✅ | N | `MSFT_StorageReliabilityCounter` | — |
| DK-11 | SSD Health | ✅ | N | Idem (Wear) | — |
| DK-12 | SMART Status | ✅ | N | Idem | — |
| DK-13 | NVMe Link Speed | ❌ | N | cfgmgr32 | F36 |
| DK-14 | NVMe Link Width | ❌ | N | cfgmgr32 | F36 |
| DK-15 | TRIM Status | ✅ | N | fsutil | — |
| DK-16 | Storage Driver | ❌ | N | Serviço do driver do controlador | F36 |

### A.7 Sistema (24)

| ID | Métrica | Hoje | Alvo | Fonte alvo | Fase |
|---|---|---|---|---|---|
| SY-01 | Windows Version | ✅ | N | Registro | — |
| SY-02 | Windows Edition | ✅ | N | Registro | — |
| SY-03 | Windows Architecture | ✅ | N | Runtime | F29 (ARM64) |
| SY-04 | Boot Time | ❌ | N | Evento 100 Diagnostics-Performance | F36 |
| SY-05 | Running Processes | ✅ | N | — | — |
| SY-06 | Background Processes | ✅ | N | `processes.json` | — |
| SY-07 | Services | 🟡 | N | Todos, tipo de início × padrão | F36 |
| SY-08 | Startup Programs | ✅ | N | — | — |
| SY-09 | Scheduled Tasks | 🟡 | N | Tarefas de terceiros e gatilhos | F36 |
| SY-10 | CPU Background Load | ✅ | N | Guardian | — |
| SY-11 | RAM Background Usage | ✅ | N | — | — |
| SY-12 | Disk Background Activity | ❌ | N | PDH `Process(*)\IO` | F36 |
| SY-13 | Windows Power Plan | ✅ | N | — | — |
| SY-14 | Game Mode | ✅ | N | — | — |
| SY-15 | HAGS | ✅ | N | — | — |
| SY-16 | VBS | 🟡 | N | `Win32_DeviceGuard` (estado em execução) | F36 |
| SY-17 | Memory Integrity | ✅ | N | — | — |
| SY-18 | Hyper-V | 🟡 | N | `HypervisorPresent` + recursos | F36 |
| SY-19 | Core Isolation | ✅ | N | — | — |
| SY-20 | Windows Defender | ✅ | N | — | — |
| SY-21 | Firewall | ❌ | N | `MSFT_NetFirewallProfile` | F36 |
| SY-22 | Windows Update | 🟡 | N | Pendentes + reinício pendente | F36 |
| SY-23 | Driver Health | 🟡 | N | `ConfigManagerErrorCode` + TDR/WHEA/idade | F36 |
| SY-24 | System Uptime | ✅ | N | — | — |

### A.8 Rede (10)

| ID | Métrica | Hoje | Alvo | Fonte alvo | Fase |
|---|---|---|---|---|---|
| NW-01 | Ping | ✅ | N | ICMP | — |
| NW-02 | Jitter | ✅ | N | ICMP | — |
| NW-03 | Packet Loss | ✅ | N | ICMP | — |
| NW-04 | Bufferbloat | ✅ | N | Nota A–F (F37.3) | F37 |
| NW-05 | DNS Latency | ✅ | N | — | — |
| NW-06 | Game Server Ping | ✅ | N | 12 jogos (F37.4) | F37 |
| NW-07 | Link Speed | ✅ | N | — | — |
| NW-08 | NIC RSS / Buffers | ✅ | N | — | — |
| NW-09 | Wi-Fi Signal / Channel / Band | ❌ | N | WLAN API | F37 |
| NW-10 | Route / Hop Loss | ❌ | N | Traceroute ICMP | F37 |

**Contagem alvo:** N = 116 garantidas · N condicionais = 7 (N* = depende dos marcadores do jogo; N/D = PMC; N/B = ADLX
ou ponte) · B = 13 (com D de reserva). Total coberto = 136/136. Meta da seção 2.1: ≥ 116 `native` em toda máquina e
até 123 onde as fontes condicionais existem.

---

## Apêndice B — Matriz do laboratório

| ID | Máquina | Por que | Obrigatória para |
|---|---|---|---|
| LAB-1 | VM Windows 11 25H2 limpa (Hyper-V) + snapshots | Reversão, reparo, edições | Todas |
| LAB-2 | Seu desktop (7600X + RTX 4070) depois de P-02 | AMD + NVIDIA, DDR5 | F26, F35, F36 |
| LAB-3 | Desktop Intel 12ª–14ª + GPU AMD (RX 6000+) | Híbrido P/E, ADLX | F28, F36 |
| LAB-4 | Notebook com dGPU (MUX/Optimus) | Notebook, tomada × bateria | F27 |
| LAB-5 | Notebook só iGPU (Iris Xe / Radeon 780M) | iGPU, RAM compartilhada | F27, F28 |
| LAB-6 | PC fraco (4 núcleos, 8 GB, SATA) | Bloat, Guardian, standby | F26, F30 |
| LAB-7 (desejável) | Qualquer PC com Intel Arc | IGCL | F36 |
| LAB-8 (desejável) | Windows 10 22H2 e ARM64 (Snapdragon X) | F29 | F29 |

Sem acesso a uma máquina: usar beta testers com `--laboratorio` + envio dos resultados (opt-in), registrando a origem.

---

## Apêndice C — Matriz de jogos e anti-cheat

| Jogo | Anti-cheat | Preset | Cenário de benchmark | Marcadores de latência |
|---|---|---|---|---|
| Counter-Strike 2 | VAC (+ FACEIT opcional) | Arquivo | Demo fixa | Reflex |
| Fortnite | EAC / BattlEye | Arquivo | Replay | Reflex |
| Valorant | Vanguard | Guia (verificar arquivo) | Range | Reflex |
| Rainbow Six Siege | BattlEye | Arquivo | Benchmark embutido | Reflex |
| Apex Legends | EAC | Arquivo | Firing range | Reflex |
| Call of Duty (título atual) | Ricochet | Beta por título | Benchmark embutido (quando houver) | Reflex |
| Battlefield (título atual) | Javelin | Guia | — | Reflex |
| Marvel Rivals | NetEase | Arquivo (verificar) | Treino | Reflex |
| PUBG | BattlEye | Arquivo (verificar) | Replay | Reflex |
| Rocket League | EAC | Arquivo | Replay | — |
| Overwatch 2 | Blizzard | Guia | Treino | Reflex |
| League of Legends | Vanguard | Guia | Replay | — |
| Dota 2 | VAC | Arquivo (verificar) | Replay | — |
| Benchmarks sintéticos (SotTR, Cyberpunk, F1) | — | — | Embutido | Reflex (alguns) |

Regra: testes de anti-cheat só com contas secundárias (P-09) e sem nenhum ajuste que toque o processo do jogo.

---

## Apêndice D — Modelo de registro de validação

Cada linha em `docs/VALIDACAO.md`:

```
| Data | Fase/ID | Máquina (LAB-x) | Windows (build) | Passos executados | Resultado | Evidência (arquivo/print) | Observações |
| 2027-01-15 | F35.10 | LAB-2 | 26200.9974 | compare-capframex.ps1, CS2 demo, 5 rodadas | ok (Δ 0,2%) | lab/LAB-2/2027-01-15/ | — |
```

Um resultado "problema" abre um BUG-xx novo na seção 5 deste documento.
