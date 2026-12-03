# Progresso da Parte 4

Atualizado em 03/12/2026 08:39 (Bahia) · Branch `parte4-f34` · Último commit registrado pela tarefa F34.4

Fase atual F34 — Catálogo de métricas e motor de telemetria · Próxima ação — fechamento da F34 (cobertura, CI, documentação).

## Fases

| Fase | Estado | Branch | Commits | CI | Pendências ⛔ |
|---|---|---|---|---|---|
| F34 | 🛠 em andamento | `parte4-f34` | — | — | Portão V (P-01) |
| F35 | ⏳ | — | — | — | — |
| F36 | ⏳ | — | — | — | — |
| F26 | ⏳ | — | — | — | — |
| F38 | ⏳ | — | — | — | — |
| F27 | ⏳ | — | — | — | — |
| F28 | ⏳ | — | — | — | — |
| F29 | ⏳ | — | — | — | — |
| F30 | ⏳ | — | — | — | — |
| F37 | ⏳ | — | — | — | — |
| F39 | ⏳ | — | — | — | — |
| F31 | ⏳ | — | — | — | — |
| F32 | ⏳ | — | — | — | — |
| F40 | ⏳ | — | — | — | — |

## F34 — tarefas

| ID | Estado | Commit | Observação |
|---|---|---|---|
| F34.1 | ok | `b606130` | 136 entradas bilíngues. Build com 0 avisos e 560 / 232 testes aprovados. |
| F34.2 | ok | `ce7bec6` | Validação dos IDs, ring buffer, percentis, origem e qualidade, dimensões e CSV. Build com 0 avisos e 567 / 232 testes aprovados. |
| F34.3 | ok | `cee60eb` | Isolamento de falhas, custo previsto de CPU e tempo, medição do tempo por amostra e relógio monotônico. Build com 0 avisos e 567 / 236 testes aprovados. |
| F34.4 | ok | `F34.4 Ler os contadores de desempenho por PDH` | Migração do diagnóstico de latência e do teste de CPU. 4 métricas native. Build com 0 avisos e 567 / 239 testes aprovados. |
| F34.5 | ok | `F34.5 F34.8` | Hardware, PresentMon, ETW, Guardian, rede, DNS, servidores, polling, teste rápido, inicialização e Defender publicam `MetricSample`. Ausência vira `Unavailable`, nunca zero. |
| F34.6 | ok | `F34.6` | `--metricas` com tabela por área e JSON (estado, coletor, fonte, motivo). Neste PC: 59 native, 0 bridge, 77 declared (43,4%). |
| F34.7 | ok | `F34.7` | `--monitor` ao vivo (PDH, memória, NVML), `--segundos`, `--csv` com cada leitura; 600 s simulados sem crescimento das séries. Corrigido: `Console.KeyAvailable` com entrada redirecionada. |
| F34.8 | ok | `F34.5 F34.8` | `MetricCollectors` + `MetricCatalogIsComplete`: 59 `native`, cada uma com coletor registrado; paridade do PDH na App. 573 / 240 testes. |
| F34.9 | ok | `F34.9` | Seção `telemetry` no JSON do diagnóstico (CLI e arquivo salvo) e tabela "Telemetria" no HTML do benchmark, com a fonte de cada valor. O diagnóstico não tem HTML: fica para a F39. |

## Números

| Data | Fase | Avisos | Testes Core/App | Cobertura Core/App (local/CI) | Mutação | Métricas native | `--doctor` |
|---|---|---:|---|---|---:|---:|---:|
| 03/12/2026 | Partida F34 | 0 | 555 / 232 | 92,48% / 75,24% (local), ≥ 92,48% / ≥ 70,35% (CI F33) | 83,57% | 53 / 136 (inventário anterior) | 1,422 s (F33) |

O build e os testes foram repetidos no commit `5d8ee31`. As demais medidas na linha de partida vêm do fechamento da F33 e do inventário informado no roteiro.
