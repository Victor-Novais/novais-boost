# Progresso da Parte 4

Atualizado em 03/12/2026 14:44 (Bahia) · Branch `parte4-f36` · Último commit: `9d9780b` (BUG-17)

Fase atual F27 — Notebook de primeira classe · Próxima ação — implementar F27.10–F27.12 (bateria, perfis tomada/bateria e recomendações do fabricante) no branch `parte4-f27`; F27.13 fica ⛔ P-03.

## Fases

| Fase | Estado | Branch | Commits | CI | Pendências ⛔ |
|---|---|---|---|---|---|
| F34 | ✅C | `parte4-f34` | 13 | [47101209739](https://github.com/Victor-Novais/novais-boost/actions/runs/47101209739) | Portão V (P-01) |
| F35 | ✅C | `parte4-f35` | 14 | verde (47104738016) | Portão V (P-01), jogo real e CapFrameX (P-03) |
| F36 | ✅C | `parte4-f36` | `01c6ba8`, `9d9780b` | — | Portão V/AMD/Intel/PMC real: P-01/P-03; `main` contém o merge `fb9553c`, ausente no branch de trabalho; sem merge por orientação |
| F26 | ✅C | `parte4-f26` | `aba39e1` | — | Execução A/B, VM e anti-cheat: P-01/P-02/P-03/P-09 |
| F38 | ✅C | `parte4-f38` | `afdd7e2` | — | Medição em três máquinas e CI Windows: portão V |
| F27 | 🛠 em andamento | `parte4-f27` | `913de21`, `ac3ac5c` | — | F27.10–F27.12 pendentes; F27.13 ⛔ P-03 |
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

## F36 — tarefas concluídas (código)

| ID | Estado | Commit | Observação |
|---|---|---|---|
| F36.1 / F36.3 | ok | `da3da00` | PDH por núcleo, P×E, clocks, limite, C-states e contadores do sistema |
| F36.2 | ok | `01c6ba8` | Threads do processo em primeiro plano por tempo de CPU |
| F36.4 | ok (declared) | `01c6ba8` | PMC não é ativado sem perfil seguro por CPU/VBS; CP-19/20 têm motivo bilíngue |
| F36.5 | ok | `01c6ba8` | Energy/Power Meter PDH opcional; ausência vira indisponível |
| F36.6 / F36.11 / F36.13 / F36.17 | ok (bridge) | `01c6ba8` | HWiNFO Shared Memory e LHM WMI somente leitura, com fallback declarado |
| F36.7 / F36.9 / F36.10 | ok | `c16d5d3`, `01c6ba8` | NVML completo; fronteiras/fakes ADLX e IGCL sem DLL/driver empacotado |
| F36.8 | ok | `01c6ba8` | DXGI `QueryVideoMemoryInfo` e PDH GPU Engine |
| F36.12 / BUG-16 | ok | `e7a19b0`, `01c6ba8` | Commit, compressão, rank, CL nominal, page faults e paginação |
| F36.14 | ok | `01c6ba8` | Teste sequencial/4K temporário, PCIe NVMe e driver do controlador |
| F36.15 | ok | `01c6ba8` | Boot, serviços × padrão, tarefas de terceiros, VBS, Hyper-V, firewall, updates, reinício e dispositivos |
| F36.16 | ok | `01c6ba8` | 15 regras novas com teste de disparo/não disparo |
| BUG-17 | ok | `9d9780b` | Presets com `/` e `\\`, App portátil fora do Windows e ajuda com markup seguro |

Métricas: **117 native, 15 bridge e 4 declared** de 136. CP-19/20 ficam declaradas por segurança; NW-09/10 pertencem à F37.

## Números

| Data | Fase | Avisos | Testes Core/App | Cobertura Core/App (local/CI) | Mutação | Métricas native | `--doctor` |
|---|---|---:|---|---|---:|---:|---:|
| 03/12/2026 | F36 código | 0 | 624 / 270 | 93,47% / 77,16% (última medida registrada) | 83,57% | 117 / 136 | 1,422 s (F33) |

* A suíte local terminou com 270 App aprovados e 9 testes Windows pulados por plataforma; a CI Windows continua sendo a referência do portão V.

Build validado em Release com `-warnaserror`. O próximo trabalho é F27.10–F27.12 no branch já criado; F27.13 permanece ⛔ P-03.
