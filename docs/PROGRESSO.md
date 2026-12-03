# Progresso da Parte 4

Atualizado em 03/12/2026 (Bahia) · Branch `parte4-f38` · F36 e F26 fechadas no histórico local; F38 em validação

Fase atual F36 — CPU, GPU, RAM, disco e sistema · Próxima ação — F36.15 (sistema: boot, serviços, tarefas, VBS, Hyper-V, firewall, reinício pendente, dispositivos com erro em DeepInfo), depois F36.14 teste rápido (escrita/4K, NVMe PCIe, driver), F36.17 pontes HWiNFO/LHM, F36.4 PMC, F36.9/10 ADLX/IGCL, F36.16 regras.

## Fases

| Fase | Estado | Branch | Commits | CI | Pendências ⛔ |
|---|---|---|---|---|---|
| F34 | ✅C | `parte4-f34` | 13 | [47101209739](https://github.com/Victor-Novais/novais-boost/actions/runs/47101209739) | Portão V (P-01) |
| F35 | ✅C | `parte4-f35` | 14 | verde (47104738016) | Portão V (P-01), jogo real e CapFrameX (P-03) |
| F36 | ✅C | `parte4-f36` | `01c6ba8` | local verde | P-01..P-11; P-03 e CI Windows ainda pendentes |
| F26 | ✅C | `parte4-f26` | `aba39e1` | local verde | P-01/P-03/P-09 e execução A/B real pendentes |
| F38 | ✅C | `parte4-f38` | `afdd7e2` | build verde | Medir monitor/Guardian em sessão Windows; três máquinas e CI ainda pendentes |
| F27 | 🛠 em andamento | `parte4-f27` | — | build verde; testes Core F27 verdes | P-03: dois notebooks reais; A/B ainda pendente |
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

## F34 concluída (código)

| Medida | Antes | Depois |
|---|---:|---:|
| Testes Core / App | 555 / 232 | 575 / 265 |
| Cobertura Core / App local | 92,48% / 75,24% | 93,06% / 76,65% |
| Cobertura App na CI (windows-2022) | 70,35% | 71,81% (antes dos testes extras) |
| Métricas native | 53 (inventário) | 59 (catálogo, verificado por teste) |
| Avisos | 0 | 0 |

Portão V da F34: roteiro em `docs/LANCAMENTO.md` (precisa de P-01). Teste de 10 min do `--monitor` real neste PC: 1ª rodada achou o BUG-15 (PDH parou aos 97 s); depois da correção, pdh/memory/nvml ativos até o fim (~570 leituras cada) e memória privada estável em 55,2 MB de 300 s a 590 s.

## F35 — tarefas

| ID | Estado | Commit | Observação |
|---|---|---|---|
| BUG-14 | ok | `4e05b59` | `--track_pc_latency` e `--track_frame_type` não eram passados ao PresentMon 2.6 |
| F35.1 | ok | `4e05b59` | Colunas do PresentMon 2.6 (nomes confirmados no `CsvOutput.cpp` da v2.6.0) |
| F35.2 | ok | `0500018` `cd5ecad` | Desvio padrão, CV, histograma e curva de percentis |
| F35.3 | ok | `cd5ecad` | Frame pacing |
| F35.4 | ok | `cd5ecad` | Quadros perdidos e gerados |
| F35.5 | ok | `cd5ecad` | Fila de render |
| F35.6 | ok | `cd5ecad` (barra no HTML fica na F35.11) | Decomposição da latência |
| F35.7 | ok | `F35.7` | Polling do teclado por bInterval |
| F35.8 | ok | `7f8dedb` | Latência de agendamento e migração |
| F35.9 | ok | `7f8dedb` (por driver; controlador individual não separável) | Latência de interrupção USB |
| F35.10 | ok (comparação real ⛔ P-03) | `F35.10` | Comparação com CapFrameX |
| F35.11 | ok | `F35.11` | Relatório v2 |

## F35 concluída (código)

| Medida | Antes | Depois |
|---|---:|---:|
| Testes Core / App | 575 / 265 | 598 / 270 |
| Cobertura Core / App local | 93,06% / 76,65% | 93,47% / 77,16% |
| Métricas native | 59 | 73 (Frames 13/13, Latência 12/12) |
| Regras novas | — | render-queue-deep, frames-dropped, frame-pacing-uneven |
| Bugs | — | BUG-14 (opções do PresentMon), BUG-15 (telemetria desligada por amostra lenta), CSS com vírgula no HTML v2 |

Pendências ⛔: portão V (P-01); captura com Reflex, frame generation e comparação com CapFrameX em jogo real (P-03).

## F36 — feito até agora

| ID | Estado | Commit | Observação |
|---|---|---|---|
| F36.1 / F36.3 | ok | `da3da00` | PDH por núcleo, P×E, clocks, limite, C-states |
| F36.8 (GP-18) | ok | `da3da00` | Motores da GPU por PDH; GP-14 (DXGI) pendente |
| F36.14 (DK-07..09, SY-12) | parcial | `da3da00` | Teste rápido de escrita/4K, NVMe PCIe e driver pendentes |
| F36.7 | ok | `c16d5d3` | NVML completo |
| F36.12 / BUG-16 | parcial | `e7a19b0` | Commit, comprimida, rank, CL; timings ficam para a ponte |

Métricas native: 99 de 136 (eram 73 no fim da F35).

## F36 — retomada

| ID | Estado | Commit | Observação |
|---|---|---|---|
| F36.15 | pendente | — | Boot, serviços, tarefas, VBS, Hyper-V, firewall, updates, reinício e dispositivos |
| F36.14 | pendente | — | Teste rápido completo, PCIe de NVMe e driver do controlador |
| F36.8 | pendente | — | Orçamento de VRAM por DXGI |
| F36.2 | pendente | — | Threads do jogo |
| F36.5 | pendente | — | Energy Meter/Power Meter |
| F36.17 / F36.6 / F36.11 / F36.13 | pendente | — | Pontes HWiNFO/LHM, limites e sensores avançados |
| F36.4 | pendente | — | PMC por ETW; sem suporte fica `declared` |
| F36.9 | pendente | — | ADLX AMD, telemetria primeiro |
| F36.10 | pendente | — | IGCL Intel Arc, somente leitura |
| F36.16 | pendente | — | Pelo menos 15 regras com teste de disparo e não disparo |

## Números

| Data | Fase | Avisos | Testes Core/App | Cobertura Core/App (local/CI) | Mutação | Métricas native | `--doctor` |
|---|---|---:|---|---|---:|---:|---:|
| 03/12/2026 | Partida F36 | 0 | 617 / 197* | 93,47% / 77,16% (última medida registrada) | 83,57% | 99 / 136 | 1,422 s (F33) |

\* No ambiente Linux desta retomada, os testes de App que usam WinRT/PackageManager e a fixture legada continuam dependentes da CI Windows; a confirmação final é feita em Windows.

O build e os testes foram repetidos no commit `5d8ee31`. As demais medidas na linha de partida vêm do fechamento da F33 e do inventário informado no roteiro.
