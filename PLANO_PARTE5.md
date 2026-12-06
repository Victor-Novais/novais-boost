# NOVAIS boost — Plano de Ação da Parte 5: produto final 9,5

Versão 1 · 05/12/2026 · Ponto de partida: `main` em `0f2ccfa`.

A Parte 4 (`PLANO_9_5.md`) deixou o produto pronto em código, com média 7,8 nas 26 áreas e 2 áreas em 9,5. Esta Parte 5
leva o NOVAIS boost ao produto final. Ela tem três objetivos:

1. **Fechar o que é código** e ainda segura nota: a GUI no Windows 10, os 778 textos fixos, os 16 ajustes sem fonte,
   a paridade da GUI e a dívida de testes.
2. **Ampliar o que o produto mede**, de 136 para 162 métricas: monitor, shaders, live, estabilidade de hardware,
   segundo plano, CPU X3D e híbrida, rede, áudio, energia e o índice de ganho medido.
3. **Transformar a validação do usuário em rotina de um comando.** Quando P-01, P-03, P-09 e P-05 acontecerem, os
   resultados entram sozinhos na auditoria e a nota sobe sem trabalho manual.

Referência visual do roteiro: artefato "Caminho ao 9,5" (05/12/2026).

## Sumário

0. Como usar este documento
1. Ponto de partida
2. Meta e o que significa "produto final"
3. Ganho: o que prometer e o que não prometer
4. Regras de execução
5. Trilhas e pendências do usuário
6. Roadmap e ordem das fases
7. Fases detalhadas (F41 a F50)
8. Critério de 9,5 por área (o que muda em relação à Parte 4)
9. Riscos
10. Governança e acompanhamento
- Apêndice A: as 26 métricas novas
- Apêndice B: projeção da nota por passo

---

## 0. Como usar este documento

- Leia junto com `AGENTS.md` (regras permanentes) e `PLANO_9_5.md` (seções 3, 5, 9 e apêndices). Em conflito, vale o
  `AGENTS.md`; depois, este arquivo.
- Cada fase tem ID (`F41`…`F50`), tarefas numeradas (`F41.1`…), entregas e critério de pronto.
- Status vigente fica na tabela **P5.2** do `PLANO_DE_ACAO.md` e no `docs/PROGRESSO.md`.
- `✅C` significa pronto em código, com CI verde. `✅` só quando o portão V da fase passou em VM ou máquina real.
- Itens marcados **(verificar)** precisam de confirmação na fonte oficial antes do código. Sem confirmação, entram
  atrás de detecção, como `declared` ou `experimental`, com a URL e o motivo em `docs/DECISOES.md`.

## 1. Ponto de partida

Números de 05/12/2026, medidos no Windows 11 do desenvolvedor e na auditoria regerada (`docs/AUDITORIA.md`).

| Indicador | Valor |
|---|---|
| Avisos do build | 0 |
| Testes | 1.361 (902 Core + 459 App), verdes em pt-BR |
| Cobertura | Core 92,29% · App 77,1% (local) |
| Mutação do Core | 81,91% (CI 47332134280) |
| Métricas | 136: 119 `native`, 15 `bridge`, 2 `declared` |
| Regras de diagnóstico · reparos | 68 · 15 |
| Ajustes | 73: 57 com fonte oficial, 0 `measured` |
| Textos fixos no código | 778 em 57 arquivos (baseline do `HardcodedTextTests`) |
| Média das 26 áreas | 7,8 (antes da Parte 4: 6,2) |
| Áreas em 9,5 | A14 Desktop, A21 Engenharia |
| Critérios pendentes | 42: 3 com parte em código, o resto depende de P-xx |

Problemas conhecidos que entram na F41:

| ID | Problema | Origem |
|---|---|---|
| BUG-22 | A GUI (`src/NovaisBoost.Gui`) não confere a versão do Windows: no Windows 10 só os 5 ajustes `compat.os: win11` ficam bloqueados; os outros aplicariam. | Revalidação 04/12 |
| BUG-23 | 4 testes do App dependem do Windows sem `[WindowsFact]`: `ProofWaitsForRebootBeforeCapturingAfter`, `InputCommandIsReadOnlyAndReturnsJsonWithFindings`, `EmbeddedScreensRenderAsPlainText…`, `UpdateKeepsTheCurrentExe…`. | Revalidação 04/12 |
| BUG-24 | Forçando `en-US`, 1 teste do Core e 3 do App falham porque `Program.Run` restaura o idioma do Windows no meio do teste. | F40 |
| BUG-25 | Mutação caiu de 83,57% para 81,91% com o código das F30 a F32. | Revalidação 04/12 |

## 2. Meta e o que significa "produto final"

**Meta:** 9,5 nas 26 áreas, pela régua da seção 9 do `PLANO_9_5.md`, mais os critérios novos da seção 8 deste plano.

O produto final é a versão **3.0** que:

- mede 162 métricas, cada uma com estado (`native`, `bridge` ou `declared`) e fonte visível;
- acha os problemas de configuração que mais custam desempenho e diz, em português claro, quanto cada um custa;
- corrige só com backup, dry-run e reversão testada;
- prova o ganho no próprio PC com o índice de ganho (GN-01) e intervalo de confiança de 95%;
- tem GUI e terminal com as mesmas telas e os mesmos bloqueios;
- é publicado assinado, com SHA256, SBOM e winget;
- tem 0 textos fixos no código e inglês revisado.

**O que este plano não promete:** que o agente chegue sozinho a 9,5. O código fecha 2 dos 42 critérios e a média fica
em 7,8; o terceiro critério de código (80% dos ajustes medidos) depende do laboratório. O resto da subida vem dos P-xx,
e a F48 deixa cada um a um comando de distância. O Apêndice B mostra a conta.

## 3. Ganho: o que prometer e o que não prometer

Ganhos de "10.000%" não existem em otimização de software: seria um jogo a 100 FPS passar a 10.100 FPS. O que o software
controla é a configuração. Quando ela está errada, o ganho é grande; quando está certa, sobra pouco além do ruído.

| Problema encontrado | Faixa típica (estimativa de testes públicos) | Métrica que prova |
|---|---|---|
| Monitor de alta taxa rodando a 60 Hz | +100 a +300% em quadros exibidos | DS-01 |
| Jogo na GPU integrada com dGPU disponível | +50 a +300% de FPS | GP-01, diagnóstico |
| Notebook na bateria ou em modo economia | +20 a +60% de FPS | Guardian, EN-01 |
| RAM sem XMP/EXPO ou em canal único | +5 a +25% em jogos presos à CPU | RM-06, RM-13 |
| GPU no link PCIe errado | +3 a +20% | GP-19, GP-20 |
| Limitação térmica ou de potência | +5 a +30% no 1% low | CP-11, GP-11 |
| Programas pesados em segundo plano | +3 a +15% no 1% low | SY-28 |
| Wi-Fi congestionado ou bufferbloat | −20 a −80% no jitter | NW-04, NW-12 |
| PC já bem configurado | 0 a +3% (ruído) | GN-02 |

Regras de comunicação que o código deve seguir (F47):

1. O app nunca mostra um percentual de ganho que não foi medido nesse PC.
2. Ganho com IC 95% cruzando zero aparece como **"sem ganho comprovado"**.
3. O relatório ordena os problemas pelo custo estimado, do maior para o menor.
4. A estimativa por classe de PC (GN-03) só aparece com N ≥ 30 na base coletiva.

## 4. Regras de execução

Valem todas as regras do `AGENTS.md` e da seção 3 do `PLANO_9_5.md`. Em resumo, e com o que muda:

1. **Nenhum ajuste real na máquina de desenvolvimento** (regra 7). Leitura é permitida. Escrita só com fakes nos
   testes, em VM ou no laboratório.
2. Todo ajuste ou reparo novo é dado em `data/` com `detect`, `apply` e `revert` testados, `compat.os` e `evidence`
   honesto. **Nunca `measured` sem medição real.**
3. Toda métrica nova entra primeiro em `data/metrics.json`, depois ganha coletor, depois teste com fixture.
4. Sem driver de kernel, sem injeção, sem ler ou escrever memória de processo de jogo, sem hook de API em jogo. Fontes
   permitidas: APIs públicas do Windows, ETW, PDH, WMI, Event Log, registro (leitura), NVML/ADLX/IGCL, PresentMon,
   pontes HWiNFO/LHM e obs-websocket local com opt-in.
5. Textos novos em `data/i18n/pt-BR.json` e `en-US.json` via `Strings.T`. O baseline de textos fixos só pode cair.
6. Definição de pronto de cada tarefa: 0 avisos com `-warnaserror`, testes de caminho feliz, falha e dado ausente,
   log da ação, docs (README, `docs/METRICAS.md`, `docs/LANCAMENTO.md`, CHANGELOG) e status na P5.2.
7. Fechamento de fase: testes verdes em pt-BR e en-US, Core ≥ 90%, App ≥ 75% na CI, mutação ≥ 83%, budgets da F38
   verdes.
8. Um branch por fase (`parte5-fXX`) a partir da `main` atualizada, PR com CI verde, merge com `--merge
   --delete-branch`. Sem push direto na `main`, sem `--force`.
9. Decisão ambígua: a opção mais segura para o usuário, registrada em `docs/DECISOES.md`, sem parar para perguntar.

## 5. Trilhas e pendências do usuário

| Trilha | Quem | Conteúdo |
|---|---|---|
| C — Código | Agente | F41 a F49 e a parte de código da F50 |
| L — Laboratório | Você | Rodar os kits da F48 em VM e PCs reais |
| P — Produto | Você | Certificado, contas, decisões, publicação |

Pendências na ordem do que mais destrava (de `docs/AUDITORIA.md`):

| Ordem | ID | O que é | Critérios | Tempo | Kit que a F48 entrega |
|---:|---|---|---:|---|---|
| 1 | P-01 | VM Windows 11 limpa com Hyper-V e Sandbox | 11 | 1–2 h | `scripts/kit-vm.ps1` |
| 2 | P-03 | Notebook dGPU, notebook iGPU, Radeon, Arc, PC de 8 GB | 16 | 1–3 dias | `scripts/kit-lab.ps1` |
| 3 | P-09 | Contas de teste e 12 jogos reais | 4 | 1–2 h por jogo | `scripts/kit-jogos.ps1` |
| 4 | P-05 | Certificado de assinatura e release v3.0 | 4 | 1–5 dias | `docs/RELEASE_3.0.md` |
| 5 | P-06 / P-11 | Hospedagem, winget, domínio e e-mail | 1 | 1–2 h | manifestos prontos |
| 6 | P-07 | Cloudflare Worker + D1 | 1 | 1–2 h | `backend/DEPLOY.md` |
| 7 | P-08 | Decisão sobre o Windows 10 | 1 | 15 min | — |
| 8 | P-10 | Revisão do inglês | 1 | 2–4 h | `docs/REVISAO_EN.md` |
| 9 | P-02 / P-04 | PC de laboratório limpo; modelo de negócio | — | 30–60 min | — |

O agente **não para** por nenhuma delas. Tudo que depende de P-xx fica `⛔ (P-xx)` na P5.2, no `docs/PROGRESSO.md` e no
`docs/PENDENCIAS_USUARIO.md`, com o comando exato para rodar.

## 6. Roadmap e ordem das fases

| Ordem | Fase | Tema | Duração estimada | Áreas que sobem |
|---:|---|---|---|---|
| 1 | F41 | Dívida e correções (BUG-22 a BUG-25, 16 fontes) | 1 semana | A17, A21, A22 |
| 2 | F42 | Textos 100% e GUI com paridade total | 2 semanas | A19, A25 |
| 3 | F43 | Monitor e apresentação (DS-01 a DS-05) | 1,5 semana | A03, A09, A14 |
| 4 | F44 | Shaders, estabilidade e segundo plano | 2 semanas | A02, A04, A09, A10 |
| 5 | F45 | CPU X3D e híbrida, rede, áudio e energia | 2 semanas | A01, A05, A15 |
| 6 | F46 | Streaming e OBS | 1,5 semana | A06, A07 |
| 7 | F47 | Índice de ganho e relatório de problemas | 1,5 semana | A07, A08 |
| 8 | F48 | Kits de validação e ingestão automática | 1,5 semana | todas que dependem de P-xx |
| 9 | F49 | Auditoria da Parte 5 e prontidão da v3.0 | 1 semana | — |
| 10 | F50 | Fechamento com evidência (roda quando chegarem dados) | contínua | A01–A26 |

Caminho crítico: F41 → F47 → F48 → (P-01, P-03) → F50. F43 a F46 podem ir em qualquer ordem depois da F42, mas o
agente segue a ordem da tabela.

---

## 7. Fases detalhadas

### F41 — Dívida e correções (1 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F41.1 | **BUG-22:** a GUI usa `WindowsSupport.Level` (o mesmo do terminal). No Windows 10 sem a decisão P-08, só diagnóstico, simulação e leitura; botões de aplicar desabilitados com o motivo visível. | Teste de view-model com Windows 10 falso: nenhum comando de escrita habilitado |
| F41.2 | **BUG-23:** os 4 testes passam a usar abstrações com fakes; se não der, `[WindowsFact]` com comentário do motivo. | `dotnet test` verde num host Linux (job `core-linux` estendido ao App com filtro) |
| F41.3 | **BUG-24:** `Program.Run` não restaura o idioma global durante teste; injete a cultura ou isole o estado. | Suíte verde forçando `en-US` e `pt-BR` |
| F41.4 | **BUG-25:** testes que matam os mutantes sobreviventes das F30 a F32 (`Distribution`, `Community`, `GuidedSetup`, `Explain`, `DiagnosticHtml`). | Mutação ≥ 83% na CI |
| F41.5 | Fonte oficial para os 16 ajustes sem fonte. Sem página oficial que descreva o valor: o ajuste sai dos níveis e fica só em "Ajustes individuais" como `experimental`. | Critério A22 "Fonte oficial em todo ajuste" ✓ no `audit.ps1` |
| F41.6 | Job de CI semanal que roda a mutação e grava o número em `docs/audit-evidence.json` por PR automático. | `docs/audit-evidence.json` atualizado sem passo manual |

### F42 — Textos 100% e GUI com paridade total (2 semanas)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F42.1 | Extrair os 778 textos fixos para `data/i18n` em lotes por arquivo, do maior para o menor. Cada lote baixa o baseline (`NOVAIS_UPDATE_BASELINE=1`). | `hardcoded-text-baseline.json` vazio; teste exige 0 |
| F42.2 | Tradução `en-US` de cada chave nova; `scripts/i18n-review.ps1` regera `docs/REVISAO_EN.md`. | Teste de paridade e de placeholders verde |
| F42.3 | As 7 telas que hoje abrem o terminal (Jogos, Guardian, Cronogramas, Benchmark, Backups, Rede, Configurações) passam a existir dentro da janela, reaproveitando `GuiScreens`. | Teste por tela: render sem terminal, mesmos dados que o terminal |
| F42.4 | Teste de acessibilidade da GUI: nome de automação, foco por teclado e estado com palavra e glifo em todas as telas. | `AccessibilityTests` cobre as 13 telas |
| F42.5 | Critério A25 "Zero textos fixos visíveis (teste)" passa a ✓ no `audit.ps1`. | `docs/AUDITORIA.md` regerado |

### F43 — Monitor e apresentação (1,5 semana)

O erro de configuração de maior impacto é o monitor rodando abaixo da taxa máxima. Esta fase mede o caminho entre a GPU
e o olho.

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F43.1 | DS-01 a DS-05 em `data/metrics.json` e coletores (Apêndice A). | `--metricas` lista 141 métricas |
| F43.2 | Regras novas: "monitor abaixo da taxa máxima", "VRR desligado com monitor compatível", "jogo em Composed Flip", "cabo limita a taxa", "MPO com driver conhecido por stutter" **(verificar)**. | Teste de disparo e não disparo por regra |
| F43.3 | Ajuste `display.refresh_max`: ajusta a taxa ao máximo suportado pelo modo atual, com `detect/apply/revert` (`ChangeDisplaySettingsEx`, guardando o modo anterior) e confirmação com volta automática em 15 s se o usuário não confirmar. | Testes com fake de display, inclusive reversão interrompida |
| F43.4 | Guia de VRR por fabricante (NVIDIA, AMD, Intel) no `--explicar`, sem escrever no driver. | `--explicar display.vrr` com fonte oficial |
| F43.5 | Relatório e GUI mostram o monitor no topo do diagnóstico quando há perda. | Teste de ordenação por custo |

### F44 — Shaders, estabilidade e segundo plano (2 semanas)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F44.1 | SH-01: classificar picos de frametime em "compilação de shader" quando coincidem com eventos de criação de pipeline **(verificar a fonte ETW)**. Sem fonte confiável: `declared`. | Fixture de captura com picos rotulados |
| F44.2 | SH-02: tamanho e idade dos caches de shader do driver; reparo "limpar cache de shader" com backup da pasta e aviso de recompilação. | Reparo com `detect/apply/revert` testado |
| F44.3 | HW-01 a HW-03: WHEA, TDR (Event 4101, LiveKernelReports) e travamentos por executável, nos últimos 30 dias. | Regras: "erros de hardware corrigidos", "driver de vídeo reiniciando", "jogo travando após ajuste" |
| F44.4 | SY-25 a SY-28: resolução do timer, modo MSI por dispositivo (leitura), core parking e EcoQoS, atividade em segundo plano durante a captura. | Cada pico de frametime da captura ganha o processo provável |
| F44.5 | Modo Reparar: "travamentos depois de ajuste" sugere reverter o grupo aplicado mais recente, com o histórico. | Teste com histórico falso |

### F45 — CPU X3D e híbrida, rede, áudio e energia (2 semanas)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F45.1 | CP-21: em qual CCD ou tipo de núcleo as threads do jogo rodam (ETW CSwitch). Regra "jogo fora do CCD com V-Cache" e "jogo em E-core". | Fixture X3D de 2 CCDs e Intel híbrido |
| F45.2 | CP-22: saturação da thread principal. Quando > 90%, o relatório diz que o limite é uma thread e que ajustes não resolvem. | Teste de classificação |
| F45.3 | NW-11 (NAT e UPnP, leitura) e NW-12 (varreduras de Wi-Fi em segundo plano). Regra "varredura de Wi-Fi durante a partida". | Fixtures com e sem varredura; STUN opt-in, sem gravar endpoint; coleção UPnP somente leitura; ETW não inicia varredura nem salva ETL |
| F45.4 | AU-01: período e formato dos endpoints padrão de áudio via WASAPI. Regra informativa "taxa do áudio diferente entre saída e microfone" somente durante software de streaming ativo; diferença não prova atraso. | Fake de WASAPI, falha isolada de endpoint e leitura sem inicializar stream |
| F45.5 | EN-01: FPS por watt no `--monitor` e no A/B em notebook. | Coluna no relatório do A/B |

### F46 — Streaming e OBS (1,5 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F46.1 | ST-01: uso do encoder (NVML encoder, ADLX, PDH Video Encode). | Teste com fakes das três fontes |
| F46.2 | ST-02: integração com obs-websocket **local, desligada por padrão**, só leitura (estatísticas de saída e quadros perdidos por render, encoder e rede). Senha guardada com DPAPI do usuário, nunca em log. | Teste com servidor websocket falso; log sem segredo |
| F46.3 | ST-03: A/B "custo da live" (OBS gravando × parado) com o mesmo motor estatístico. | Relatório com IC |
| F46.4 | Regras: "encoder saturado", "quadros perdidos por rede", "OBS e jogo na mesma GPU sem prioridade". | Disparo e não disparo |
| F46.5 | Perfil `streamer` revisado com as novas métricas no relatório. | Teste do perfil |

### F47 — Índice de ganho e relatório de problemas (1,5 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F47.1 | GN-01: índice de ganho = média geométrica das razões depois/antes de FPS médio, 1% low e 1/latência, com IC 95% por bootstrap das rodadas. | Testes com séries sintéticas conhecidas |
| F47.2 | GN-02: coeficiente de variação entre rodadas; acima de 3%, o resultado é marcado "instável, repita". | Teste de limiar |
| F47.3 | GN-03: ganho esperado por classe de PC, lido da base coletiva só com N ≥ 30 e IC acima de zero. | Teste com base falsa |
| F47.4 | Relatório "Problemas encontrados": lista ordenada pelo custo estimado (seção 3), com a ação e o ganho medido quando houver. Terminal, GUI, HTML e JSON. | Snapshot dos quatro formatos |
| F47.5 | Texto do produto (README, manual, GUI) segue as regras de comunicação da seção 3. Teste que falha se aparecer percentual de ganho sem medição. | Teste de texto |

### F48 — Kits de validação e ingestão automática (1,5 semana)

O objetivo é que cada P-xx vire **um comando** para o usuário e que o resultado suba a nota sozinho.

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F48.1 | `scripts/kit-vm.ps1`: em uma VM limpa, roda `vm-smoke`, `vm-test`, `vm-damage`, `vm-matrix`, a build reprodutível e o teste de queda de energia; grava `lab/vm/<data>/resultado.json`. Recusa rodar fora de VM. | Teste com `-WhatIf` e detecção de VM falsa |
| F48.2 | `scripts/kit-lab.ps1`: numa máquina do laboratório, roda `--laboratorio --json`, `--monitor`, A/B por grupo de ajustes, LatencyMon e CapFrameX quando presentes, e grava `lab/<maquina>/<data>/`. Mostra o que falta antes de começar. | Teste com `-WhatIf` |
| F48.3 | `scripts/kit-jogos.ps1`: para cada jogo instalado da matriz, aplica o preset em modo de teste, pede ao usuário para abrir a partida, mede, reverte e compara byte a byte. Nunca usa a conta principal (aviso obrigatório). | Teste com jogo falso |
| F48.4 | `scripts/lab-ingest.ps1`: lê `lab/**/resultado.json`, valida o schema, atualiza `docs/audit-evidence.json` e promove ajustes a `measured` só com N, IC e zero rodadas piores. | Testes com resultados bons, ruins e corrompidos |
| F48.5 | `audit.ps1` passa a ler as evidências de `lab/` e marcar critérios P-01, P-03 e P-09 como ✓ quando o resultado existir. | Teste com evidência falsa |
| F48.6 | `docs/RELEASE_3.0.md` (P-05/P-06): passo a passo do certificado ao winget, com os comandos já prontos. `backend/DEPLOY.md` (P-07). | Revisão de links e comandos |

### F49 — Auditoria da Parte 5 e prontidão da v3.0 (1 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F49.1 | `data/audit.json`: critérios novos da seção 8 e A26 recalculada sobre 162 métricas. | `audit.ps1` verde |
| F49.2 | `docs/AUDITORIA.md` regerado, com a projeção do Apêndice B atualizada pelo estado real. | Arquivo regerado no PR |
| F49.3 | Checklist de release v3.0 em `docs/LANCAMENTO.md`, sem publicar. | Checklist completo, itens P-xx marcados |
| F49.4 | `docs/PENDENCIAS_USUARIO.md` reordenado e `docs/PROGRESSO.md` com "Parte 5 concluída em código". | — |

### F50 — Fechamento com evidência (contínua)

Roda toda vez que aparecer evidência nova em `lab/` ou um P-xx for resolvido.

| Tarefa | O que fazer |
|---|---|
| F50.1 | `lab-ingest.ps1`, `audit.ps1` e PR com as notas novas. |
| F50.2 | Ajuste com resultado pior em qualquer classe sai dos níveis (`individualOnly`), sem promoção concorrente; registra SHA-256 + ID em `docs/DECISOES.md`, com backup, escrita atômica e teste idempotente/`-WhatIf`. |
| F50.3 | Regra de diagnóstico com falso positivo no laboratório é corrigida com a fixture do caso. |
| F50.4 | Fase com portão V ok passa de `✅C` para `✅`. |

Sem evidência nova, a F50 fica `⛔ (P-xx)` e não bloqueia a condição de parada do agente.

---

## 8. Critério de 9,5 por área (o que muda)

Valem os critérios da seção 9 do `PLANO_9_5.md`. A Parte 5 acrescenta:

| Área | Critério novo |
|---|---|
| A02 1% / 0,1% low | Picos de frametime atribuídos a causa (shader, processo, rede) em ≥ 80% dos casos nas fixtures |
| A03 Latência de input | Monitor, VRR e modo de apresentação diagnosticados (DS-01 a DS-03) |
| A06 Leveza do app | Budgets da F38 verdes com o OBS integrado ligado |
| A07 Benchmark | GN-01 e GN-02 em todos os A/B |
| A08 Evidência por ajuste | Nenhum percentual de ganho exibido sem medição (teste de texto) |
| A09 Diagnóstico | ≥ 85 regras, cada uma com teste |
| A19 Instalação | GUI com as 13 telas dentro da janela |
| A25 Idioma | 0 textos fixos (teste) |
| A26 Amplitude | 162 métricas com estado; ≥ 140 `native` |

## 9. Riscos

| Risco | Efeito | Mitigação |
|---|---|---|
| Fonte ETW de shader ou de CCD não confiável | Métrica errada | `declared` até a prova em laboratório |
| Mudar taxa do monitor deixa a tela preta | Usuário sem imagem | Volta automática em 15 s sem confirmação, como no Windows |
| obs-websocket expõe senha | Vazamento | DPAPI, opt-in, nada em log, teste que procura o segredo no log |
| Extração de 778 textos quebra telas | Regressão visual | Lotes por arquivo, snapshots das telas antes e depois |
| Usuário demora nos P-xx | Nota parada em ~7,8 | Kits de um comando e ingestão automática (F48) |
| Promessa de ganho exagerada no marketing | Perda de confiança | Teste de texto da F47.5 |

## 10. Governança e acompanhamento

- Tabela **P5.2** no `PLANO_DE_ACAO.md` com F41 a F50.
- `docs/PROGRESSO.md` com a "Próxima ação" sempre atualizada (é o ponto de retomada depois de resumo de contexto).
- Bugs continuam na seção 5 do `PLANO_9_5.md` (o próximo livre depois desta versão é o BUG-26).
- KPIs a cada fase: testes, cobertura, mutação, métricas por estado, regras, reparos, textos fixos, média das 26 áreas.

---

## Apêndice A — As 26 métricas novas

Todas de leitura. Prioridade alta entra primeiro em cada fase.

| Id | Métrica | Fonte | Prioridade | Fase |
|---|---|---|---|---|
| DS-01 | Taxa de atualização ativa × máxima | QueryDisplayConfig + EDID | Alta | F43 |
| DS-02 | VRR (G-SYNC / FreeSync) ativo | DisplayConfig + NVAPI/ADLX leitura **(verificar)** | Alta | F43 |
| DS-03 | Modo de apresentação do jogo | PresentMon PresentMode | Alta | F43 |
| DS-04 | Conexão e banda do monitor | DisplayConfig OutputTechnology | Média | F43 |
| DS-05 | Multiplane Overlay ativo | DXGI CheckMultiplaneOverlaySupport | Média | F43 |
| SH-01 | Travadas por compilação de shader | PresentMon + ETW D3D **(verificar)** | Alta | F44 |
| SH-02 | Estado do cache de shaders | Pastas DXCache/NV_Cache/AMD | Média | F44 |
| HW-01 | Erros de hardware corrigidos (WHEA) | Event Log WHEA-Logger | Alta | F44 |
| HW-02 | Reinícios do driver de vídeo (TDR) | Event 4101 + LiveKernelReports | Alta | F44 |
| HW-03 | Travamentos de jogos | Application Error/Hang | Média | F44 |
| SY-25 | Resolução do timer | NtQueryTimerResolution | Média | F44 |
| SY-26 | Modo MSI por dispositivo | Registro (leitura) | Média | F44 |
| SY-27 | Core parking e EcoQoS | Power settings + PROCESS_POWER_THROTTLING | Alta | F44 |
| SY-28 | Atividade em segundo plano na partida | ETW de processos e disco | Alta | F44 |
| CP-21 | Núcleo do jogo em X3D e híbrida | ETW CSwitch + CPU Sets | Alta | F45 |
| CP-22 | Saturação da thread principal | ETW CSwitch por thread | Média | F45 |
| NW-11 | Tipo de NAT e UPnP | STUN + UPnP (leitura) | Média | F45 |
| NW-12 | Varreduras de Wi-Fi em segundo plano | WLAN AutoConfig ETW | Alta | F45 |
| AU-01 | Latência e formato do áudio | WASAPI | Baixa | F45 |
| EN-01 | FPS por watt | PresentMon + NVML/ponte | Média | F45 |
| ST-01 | Uso do encoder de vídeo | NVML/ADLX/PDH | Alta | F46 |
| ST-02 | Quadros perdidos na live | obs-websocket local, opt-in | Alta | F46 |
| ST-03 | Custo da live no 1% low | A/B do NOVAIS | Média | F46 |
| GN-01 | Índice de ganho medido | A/B com IC 95% | Alta | F47 |
| GN-02 | Estabilidade entre rodadas | Coeficiente de variação | Alta | F47 |
| GN-03 | Ganho esperado por classe de PC | Base coletiva, N ≥ 30 | Média | F47 |

## Apêndice B — Projeção da nota por passo

Recalculada na F49 com `docs/AUDITORIA.md`, os critérios atuais de `data/audit.json` e a fórmula executada por
`scripts/audit.ps1`. A média presente é 7,92 (mostrada como 7,9). As projeções pressupõem que cada evidência P-xx
seja validada; não significam que o hardware, a conta ou a release já foram testados. P-04, P-11 e P-02 são gates
externos sem critério de nota nesta auditoria.

| Passo | Quem | Critérios | Média depois |
|---|---|---:|---:|
| Estado atual após F49 | — | — | 7,92 |
| P-03 laboratório | Você | +18 | 8,55 |
| P-01 VM | Você | +11 | 9,02 |
| P-09 jogos | Você | +4 | 9,16 |
| P-05 assinatura | Você | +4 | 9,33 |
| P-06 hospedagem | Você | +1 | 9,35 |
| P-07 Worker/D1 | Você | +1 | 9,40 |
| P-08 decisão Windows 10 | Você | +1 | 9,46 |
| P-10 revisão do inglês | Você | +1 | 9,50 |
