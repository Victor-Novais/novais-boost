# Decisões de engenharia

| Data | Fase | Decisão | Motivo |
|---|---|---|---|
| 03/12/2026 | F33 | Manter o aplicativo sem driver de kernel próprio | APIs do Windows e dos fabricantes reduzem dependências de segurança e compatibilidade com anti-cheat. |
| 03/12/2026 | F33 | Guardian usa AboveNormal por padrão | High é opcional. A prioridade padrão deixa espaço para áudio, streaming e tarefas do sistema. |
| 03/12/2026 | F33 | Low Latency Mode fica fora do catálogo NVIDIA | A integração exige confirmação do identificador e dos valores aplicáveis. Os jogos compatíveis têm orientação para Reflex. |
| 03/12/2026 | F33 | Overwatch 2 segue como guia | Preservar os arquivos controlados pelo jogo até existir um formato de configuração validado. |
| 03/12/2026 | BUG-01 | Vestígios genéricos não atribuem marca | Uma afinidade forçada ou um reparo sugerido pode ter origem manual. A associação com um fabricante exige um nome listado. |
| 03/12/2026 | BUG-01 | O resumo de vestígios lista nomes de otimizadores e só conta afinidades e reparos sem origem conhecida | Nomes de dispositivos e de reparos no título faziam parecer que eram programas otimizadores. O detalhe do achado continua listando cada vestígio com a origem. |
| 03/12/2026 | BUG-07 | "O que mudou" compara título e gravidade, não o detalhe | O detalhe traz leituras ao vivo (GB livres, temperaturas) e marcava mudança a cada execução. |
| 03/12/2026 | BUG-05 | As médias existentes continuam no veredito A/B e nas evidências antigas | Os percentis aparecem em métricas próprias. Arquivos antigos continuam legíveis, com percentis ausentes quando a captura não os contém. |
| 03/12/2026 | BUG-06 | Classificar gravidade pela distância ao limiar efetivo | Isso aplica a mesma escala de gravidade com medianas e mínimos configurados diferentes. |
| 03/12/2026 | BUG-07 | Histórico por contexto da conta | Diagnósticos sem elevação salvam só nota e achados em `%LOCALAPPDATA%`. Diagnósticos elevados e tarefas usam a pasta de relatórios protegida. |
| 03/12/2026 | F33.6 | CA1716 desativada em `SystemInterfaces.cs` | Preservar os nomes `Get`, `Set` e `Error` dos contratos C# existentes. |
| 03/12/2026 | F33.6 | CA1720 desativada em `TweakDefinition.cs` | `RegistryValueType.String` reflete o tipo nativo e o nome gravado no catálogo e em backups. |
| 03/12/2026 | F33.6 | CA1861 desativada nos testes | Arrays locais deixam o dado de cada cenário visível e independente. A regra continua ativa no código de produção. |
| 03/12/2026 | F33.7 | Medir todas as linhas da App e do Core instrumentadas pelo Coverlet | A CI publica o relatório mesmo quando o mínimo falha. A cobertura da App inclui os caminhos de UI e integração com Windows. |
| 03/12/2026 | F33.8 | Medir `BenchmarkSession` em `Performance.cs` | O arquivo reúne a análise de frames e as estatísticas da sessão. A seleção de arquivos é a mesma na linha de base e na medição final. |
| 03/12/2026 | F33.9 | Recusar configurações ambíguas ou valores que alteram a estrutura | JSON com chaves repetidas, números não finitos e valores que introduzem outro comando falham antes da escrita. |
| 03/12/2026 | BUG-13 | Classificar mitigações da CPU desativadas na categoria Windows | A origem é uma política do Windows, como no achado sobre HVCI. A penalidade vem do aviso próprio. O resumo de vestígios só perde pontos quando também há outro vestígio. |

## Verificação local da F33 em 03/12/2026

Linha de base da `main` em `8fcaa5c`, com .NET SDK 10.0.404. A cobertura usa as mesmas inclusões de módulo do Coverlet nos dois pontos. O Stryker.NET 5.2.0 mede os arquivos configurados em `tests/NovaisBoost.Tests/stryker-config.json`.

| Medida | Base | F33 | Meta |
|---|---:|---:|---:|
| Testes Core / App | 412 / 75 | 547 / 93 | Todos aprovados |
| Avisos na compilação Release | 0 | 0 | 0 |
| Linhas Core | 92,00% | 91,99% | ≥ 90% |
| Linhas App | 7,51% | 40,79% | ≥ 70% |
| Mutação do Core crítico | 58,05% | 83,61% | ≥ 75% |
| Primeira execução de `--doctor --json` | 5,394 s | 1,658 s | < 3 s neste PC |

Nas três repetições após a primeira execução, a mediana passou de 0,619 s para 1,561 s. A checagem final do executável registrou 1,319 s. A coleta passou a incluir os vestígios do Modo Reparar. Em ambos os relatórios finais, `SilvaBoostFps` aparece como vestígio de plano de energia. O diagnóstico repetido mostrou nota 54 e variação zero.

Os arquivos locais de medição estão em `artifacts/f33-baseline` e `artifacts/f33-after`. O `actionlint` 1.7.12 validou os workflows. A execução hospedada, seu tempo total e a validação em VM ainda pendem. A cobertura da App mantém a F33 em andamento.
