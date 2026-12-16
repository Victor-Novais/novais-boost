# Changelog

## Não lançado

- F66.1–F66.4: publicação versionada das imagens API/painel/backup no GHCR sem `latest`, go-live assistido comando a comando, aposentadoria do receptor Drive e atualização das pendências P-13/P-14/P-16–P-18. Produção segue desativada até a F67 com o usuário.
- F65.1–F65.6: checklist OWASP ASVS 5.0.0 L1, recuperação administrativa, gates pnpm/NuGet/Trivy, CSP e cabeçalhos no Caddy, política beta para a API própria e ponta a ponta isolada da CI com varredura de dados persistidos. A configuração real continua pendente de P-13/P-14/P-16–P-18.
- F64.1–F64.6: alertas operacionais, sessões no PostgreSQL, backups `age`/`rclone`, rollback, scripts `-WhatIf` e perfis Cloudflare/Tailscale. Caddy restringe rotas por host; no Tailscale, Funnel publica só a API e o painel fica na tailnet. Guia completo em `server/docs/OPERACAO.md`; integrações PostgreSQL e teste HTTP do Caddy aguardam CI da fase.
- F63.1–F63.8: análise autenticada de ajustes, diagnósticos, ganho, erros, versões e achados; administração de códigos beta, instalações, retenção e webhook; CSV e `audit.json` agregado. A evidência de campo é importada separada do laboratório, não altera nota nem promove ajustes. CI verde: 24 testes unitários, 51 integrações PostgreSQL, cobertura do servidor ≥85%, p95 <300 ms com 10 mil itens, painel/Playwright/axe, matriz do app e mutação 83,07%. [PR #51](https://github.com/Victor-Novais/novais-boost/pull/51); [servidor](https://github.com/Victor-Novais/novais-boost/actions/runs/49819391159); [app](https://github.com/Victor-Novais/novais-boost/actions/runs/49819391195).
- F62.1–F62.7: painel React 19 privado com login em duas etapas (Argon2id + TOTP), sessão HttpOnly, CSRF, encerramento de sessão e filtros na URL. Visão geral, Execuções, detalhes e PCs consultam endpoints administrativos autenticados, paginados e documentados no OpenAPI. A Visão geral destaca atividade e envios atrasados, escolha do usuário; 10 mil registros sintéticos aparecem apenas nos testes. CI passou com integração PostgreSQL, Playwright/axe em desktop/celular, LCP <2,5 s e interação <200 ms.
- F61.1–F61.7: o app envia relatórios ao servidor próprio com token de instalação protegido por DPAPI; fila de 30 dias com backoff e retomada pelo Guardian; `--beta-status --testar` consulta `/health`. Erros e base coletiva usam o servidor do convite com consentimentos separados. O antigo Apps Script não recebe mais chamadas. Build Release sem avisos; 1.083 Core + 773 App + 27 Contracts passaram em pt-BR e en-US; auditoria 7,9; PR e CI verdes.
- F60.1–F60.6: PostgreSQL com migrations e 16 tabelas, ingestão idempotente e projeção transacional dos relatórios redigidos, quatro visões materializadas, retenção de 12 meses configurável, CLI `novais-server` e consultas de execuções por cursor. CI com PostgreSQL passou a 87,54% de cobertura por linhas e teste de 10 mil execuções (p95 <300 ms); imagens API, painel e backup também foram construídas. Nenhum servidor de produção foi iniciado.
- F59.1–F59.8: API beta com saúde/prontidão, cadastro e token por instalação, ingestão redigida e idempotente de relatórios, erros e resultados coletivos, exclusão de dados, proteção de corpo/quota e erros `problem+json`. O contrato OpenAPI 3.1 é gerado no build, versionado e comparado na CI; `server/docs/API.md` descreve rotas, autenticação, limites e privacidade.
- Beta automático: a release oficial embute o servidor (segredos `NOVAIS_SERVER_URL` e `NOVAIS_BETA_CODE` da CI). O consentimento é pedido uma única vez, no terminal e na GUI; builds sem segredo podem importar um convite. Após autorização, os relatórios redigidos vão ao servidor próprio.
- Versão 3.0.0-beta.1. A atualização entende o sufixo de beta (3.0.0-beta.1 é anterior a 3.0.0).
- BUG-32: PCs pessoais deixam de ser tratados como gerenciados por causa das inscrições que o próprio Windows cria; antes, nenhum ajuste era aplicado nesses PCs.
- BUG-33: ajuste bloqueado por PC gerenciado aparece com o motivo "PC gerenciado", e não "hardware incompatível".
- BUG-34: o relatório não apaga mais o nome do produto quando o PC tem um nome parecido.
- BUG-35: testes do relatório da prova não leem mais a pasta real do usuário.
- F57.1: `docs/BETA_TESTADOR.md` guia a preparação do PC, verificação do executável/hash, ponto de restauração, comandos de leitura, consentimento e envio individual, reversão e pedido de exclusão. README e checklist de lançamento apontam para o guia; distribuição continua bloqueada por P-05/P-12/P-13.
- F57.2: `docs/PRIVACIDADE.md` agora tem a seção explícita “Programa beta”, cobrindo consentimento por destino, conteúdo e redação, pseudonimização, fila de sete dias, receptores e exclusão. Um teste Core protege as palavras-chave obrigatórias.
- F57.3: a auditoria inclui verificações de relatório com 12 seções, ausência de rede sem consentimento, redator com relatório sujo, fluxo de aplicação com fakes, recusa de host físico e texto da política. P-01 continua como evidência externa pendente.
- F57.4: Parte 6 concluída em código, com CI verde, mutação 83,04%, testes nos dois idiomas, cobertura acima dos limites e auditoria 7,9. P-12/P-13 continuam como passos do usuário; nenhum receptor foi implantado nem convite enviado.
- F56.1: a planilha de índice ganha a aba `Ajustes`, com linha por tweak e execução, resultado e motivo tipado. Resultados ausentes ficam explícitos como `unknown`; mensagens de exceção não são copiadas para a planilha, e a exclusão por ID remove as linhas das duas abas.
- F56.2: `scripts/beta-analise.ps1` lê os CSVs das abas `Execuções`/`Ajustes` ou JSONs exportados em `dados/` e gera `docs/BETA.md` com falhas, “já estava”, GN-01 agregado por classe ampla e feedback explícito sobre falso positivo. A análise omite nomes, IDs de instalação e comentários; os arquivos de exemplo são marcados como fictícios.
- F56.3: quando o mesmo ajuste falha em duas ou mais instalações diferentes, a análise atribui o próximo `BUG-xx` disponível apenas no relatório `docs/BETA.md`. Falhas repetidas em uma única instalação não cruzam o limite, e nenhum issue ou catálogo é alterado.
- F56.4: `lab-ingest.ps1` valida JSON beta como evidência A/B parcial de P-03 e registra somente hash, horário, rodadas, IDs de ajustes e GN-01/IC 95%, sem identificadores do testador ou caminho de origem. Essa evidência fica separada do kit P-03 completo e não promove ajustes.
- F55.1–F55.6: receptor beta Apps Script e alternativa Worker/D1 validam convite, consentimento, schema e limite diário; relatórios redigidos usam fila local com revisão exata e expiração em sete dias. Exclusão é por ID e não toca dados de outras instalações. O código do convite é segredo de configuração e não foi implantado. Idioma de interface agora é isolado por fluxo de execução para evitar interferência entre tarefas paralelas.
- F54.1–F54.4: `--teste-aplicacao` falha fechado fora de Hyper-V, Windows Sandbox, VMware ou VirtualBox reconhecido; em VM, verifica níveis e ajustes individuais com reversão, e gera relatórios JSON/Markdown/HTML redigidos. `kit-vm.ps1` arquiva os relatórios com hashes e `lab-ingest.ps1` só conta evidência completa para a parcela VM de A11/A13; o restante de P-01 e os três PCs físicos seguem pendentes.
- F53.1–F53.4: primeiro uso pede um nome de PC escolhido pelo testador e cria um GUID aleatório local; convite beta estrito importa endpoint HTTPS e código sem ativar envio. Consentimento é opt-in, vinculado ao destino e revogável. Configurações permite renomear sem trocar o ID e pedir exclusão após confirmação explícita; teste de transporte usa receptor falso.
- F52.1–F52.6: relatório local de execução com 12 seções em JSON, Markdown e HTML, redação de dados pessoais e saída integrada a otimização, aplicação, reparos, GUI e prova A/B. A tela de resultado da GUI abre o HTML; depois da aplicação, o testador pode deixar nota 1–5 e comentário de até 500 caracteres ou pular. Prévia mantém-se sem escrita do sistema e `--json` sem prompts.
- F51.1–F51.5: resultados tipados por ajuste, com leitura antes/esperado/depois, exclusões com motivo, relatório `--otimizar` schema 2 e compatibilidade de leitura com JSON da Parte 5. O menu mostra o estado verificado; relatórios informam percentual e IDs sem resultado, sem contar falha como sucesso.
- Métricas: 23 fontes escritas como frases em inglês (SY-07 a GN-03) ganham `sourceText` em pt-BR e en-US no `data/metrics.json`. `--metricas`, o JSON (`sourceText`) e `--explicar` mostram a fonte no idioma do usuário; o campo `source` técnico não muda. Um teste exige tradução para toda fonte em forma de frase.
- F50.2: a ingestão de evidência retira um ajuste dos níveis se qualquer classe tiver rodadas piores, mesmo que outras classes mostrem ganho. O catálogo recebe `individualOnly`; a decisão grava o SHA-256 e o ID do ajuste com backup e escrita atômica. A validação do schema agora exige tipos e valores exatos. Não há dados reais em `lab/`; nenhuma alteração foi feita nos catálogos do produto.
- F49: a auditoria agora conta 105 regras de diagnóstico, valida 162 métricas com estado/fonte, paridade de chaves/placeholders e as 14 telas embutidas. Foram acrescentadas fixtures executáveis de atribuição de picos a processo e rede; SH-01 permanece `declared` até validar a fonte ETW em P-03. O checklist v3.0 e a ordem dos P-xx foram atualizados sem publicar.
- F47.4–F47.5: o diagnóstico apresenta “Problemas encontrados” em terminal, GUI, HTML e JSON com a mesma ordenação, ações e estado de medição. Resultados A/B exibem GN-01/GN-02; percentuais e intervalos ficam ocultos quando o índice é instável ou o IC cruza zero. README, manuais, GUI e textos do produto agora têm teste contra percentuais de ganho sem medição local ou evidência coletiva qualificada.
- F47.3 / GN-03: lê o resumo anônimo da base coletiva e só expõe a estimativa de 1% low do ajuste para a classe ampla correspondente quando N ≥ 30 e o limite inferior do IC de 95% é positivo. O resultado usa qualidade `Estimated` e diz que não foi medido neste PC; sem compatibilidade, amostra suficiente ou IC, não há estimativa.
- F47.2 / GN-02: mede o coeficiente de variação amostral dos índices por rodada. Acima de 3%, o resultado é instável e a interface orienta repetir; 3% exatos permanecem dentro do limite. Não altera o veredito do intervalo de confiança nem apresenta ganho como comprovado quando há instabilidade.
- F47.1 / GN-01: calcula a média geométrica por rodada de FPS médio, 1% low e latência PC invertida; o IC de 95% reamostra rodadas pareadas. O índice é medido apenas a partir de capturas locais PresentMon e não estima ganho em outros PCs.
- F46.1 / ST-01: inclui uso específico do encoder NVML e PDH VideoEncode no monitor, preserva a fonte por adaptador/engine e deixa o valor indisponível quando não há contador compatível. Uso geral da GPU via ADLX não é usado como substituto.
- F46.2 / ST-02: integração opcional e local com obs-websocket v5, senha protegida por DPAPI CurrentUser, somente `GetStats`/`GetStreamStatus`; mantém os contadores agregados separados do sinal de congestionamento da saída de transmissão.
- F46.3 / ST-03: adiciona `--obs-custo` para comparar gravação OBS local × parado em 3–5 rodadas alternadas, aquecimento descartado e IC 95% pelo mesmo bootstrap da prova A/B.
- F46.4/F46.5: adiciona regras de saturação do encoder, congestionamento da saída de rede e GPU compartilhada com prioridade normal; o perfil streamer passa a listar ST-01 a ST-03 sem exibir ganho não medido.
- F45.5 / EN-01: calcula FPS/W somente com taxa de quadros do PresentMon para um jogo catalogado e descarga positiva observada na bateria; no A/B usa a média das amostras válidas após o aquecimento. Rede elétrica, leituras ausentes ou inconsistentes deixam o valor indisponível.
- F45.4 / AU-01: consulta o formato compartilhado e os períodos padrão/exclusivo dos endpoints WASAPI de saída e captura; taxas diferentes só geram aviso informativo com software de streaming ativo e não são apresentadas como latência.
- F45.3 / NW-11 e NW-12: consulta a contagem de mapeamentos UPnP visíveis ao Windows; STUN público só após consentimento explícito e endpoint não é gravado na telemetria. Captura WLAN local filtra evento 14041 durante processo de jogo conhecido; não inicia varreduras, salva ETL ou atribui causalidade.
- F45.2 / CP-22: mede a fração da captura ocupada pela thread de jogo mais ativa a partir de intervalos CSwitch completos; avisa acima de 90% de um processador lógico, identifica a incerteza sobre a thread principal e evita atribuir perda de FPS sem medição.
- F45.1 / CP-21: a captura explícita ETW mostra a distribuição de trocas de contexto de executáveis de jogos conhecidos em CPU Sets híbridos ou no CCD X3D com maior L3. Atribuição ambígua fica indisponível; alertas exigem pelo menos 100 trocas e mais de 5% fora do conjunto preferido. Não altera afinidade nem afirma perda de desempenho.
- F44.5: Modo Reparar detecta travamento de jogo registrado depois do backup mais recente e oferece uma reversão simulada do grupo mais recente; aplicar segue com revisão e confirmação explícitas.
- F44.4: adiciona timer, suporte MSI por dispositivo, CPMinCores/EcoQoS e uma pista de processo para cada pico de frametime. CPU/I/O são amostrados por processo a cada 250 ms; a associação é temporal, não causal.
- F44: a CI de PR passa a executar Stryker no Core e bloquear mutação abaixo de 83%; os testes incluem `FrameAttribution` e `CrashAfterAdjustment`.
- F44.3: HW-01 a HW-03 contam WHEA, reinícios de vídeo e falhas/hangs por executável de jogo nos últimos 30 dias. LiveKernelReports ficam separados por evidência e somente WATCHDOG contribui para a regra de TDR; textos pt-BR/en-US e fixtures cobrem formatos de evento.
- F43.5: diagnóstico ordena `refresh-rate` no topo quando a taxa atual fica abaixo do máximo reportado; os demais achados seguem a penalidade do score. A leitura de fallback do `netsh` reconhece rótulos dos dois idiomas do Windows; o estado do Guardian, a remoção de perfis e as recomendações de notebook têm texto em pt-BR/en-US.
- F43.4: `--explicar display.vrr` orienta a conferência de VRR nos painéis NVIDIA, AMD e Intel com fontes oficiais e sem escrever no driver.
- F43.3: `display.refresh_max` usa a maior taxa anunciada pelo driver na resolução atual; guarda o modo anterior, exige confirmação da imagem e reverte por timer em 15 s. Testes usam fakes e não chamam a API nativa.
- F43.2: diagnósticos de taxa máxima, VRR somente com capacidade confirmada, modos Composed Flip/MPO observados na captura; sinais de cabo e MPO são informativos, sem afirmar limite físico nem causa de travadas.
- F43.1: catálogo de métricas de monitor chega a 141 entradas e o smoke de CI F28 valida esse total atualizado. DS-01 mede modos publicados pelo driver; DS-02 fica declarada; DS-03/05 usam somente capturas PresentMon; DS-04 informa a tecnologia de conexão sem estimar largura de banda.
- F42.6: `Strings.T` aceita argumentos de formatação anuláveis; os 215 casts e coalescências redundantes foram removidos sem alterar a formatação de valor nulo. Teste explícito confirma placeholder vazio; auditoria local mede 92,56% Core, 80,35% App e Stryker 84,09%.
- F42.3/F42.4: Jogos, Guardian, Cronogramas, Benchmark, Backups, Rede e Configurações agora renderizam dentro da janela. Capturas de tela usam entrada vazia, não aceitam uma escolha por acidente e mantêm os fluxos de mutação protegidos pelas confirmações existentes. Todas as 14 telas têm título de menu localizado e nomes de automação.
- BUG-31 restaura a execução da medição F38 e confere os totais de CPUs e GPUs usando os catálogos testados.
- BUG-30 mantém a leitura de atualizações do diagnóstico no cache local. Um estado que o Windows não retornou fica indisponível na telemetria.
- BUG-28: corrigida a consulta DXGI de orçamento de VRAM que podia fechar o monitor. BUG-29: a ponte HWiNFO rejeita registros incompletos antes de ler os valores.
- F41.6 / A21: `mutation.yml` atualiza `docs/audit-evidence.json` no branch de evidência após alcançar 83%. O PR semanal depende da permissão de criação de PRs do GitHub Actions. O script tem `-WhatIf` e testa a nota, o mínimo, log ausente e preservação dos outros campos. Os limites da CI subiram para 90% no Core, 75% na App e 83% na mutação.
- F41.5 / A22: confrontados com fonte oficial os 16 ajustes antes sem fonte; 11 receberam URL, cinco sem confirmação do valor ficaram experimentais e individuais. O catálogo não desativa mais `RemoteRegistry`, Modo de Jogo usa apenas `AutoGameModeEnabled`, e os serviços Xbox desativados podem voltar a `Manual`.
- F41.4 / BUG-25: Stryker também mede `Distribution`, `Community`, `GuidedSetup`, `Explain` e `DiagnosticHtml`; testes de borda elevam a mutação do Core para 84,28%, e o workflow falha abaixo de 83%.
- F41.3 / BUG-24: `Program.Run` recebe o idioma da execução, limita a mudança ao escopo do comando e restaura o idioma do chamador; os testes podem forçar `pt-BR` ou `en-US` sem ler o locale do Windows.
- F41.2 / BUG-23: os quatro fluxos App passaram a injetar leitores USB/registro, estado de reinício e operações de arquivo simulados; a CI executa esses testes também no Linux.
- F41.1 / BUG-22: a GUI agora usa a política de `WindowsSupport` compartilhada com o terminal; Windows 10 e builds antigas ficam somente para leitura, com Aplicar e Reverter desabilitados e o motivo visível.
- F40: `scripts/audit.ps1` mede avisos, testes, cobertura, métricas, regras e fontes e gera `docs/AUDITORIA.md` com a nota das 26 áreas, a evidência de cada critério e o P-xx que falta (nota média 6,2 → 7,8; 2 áreas em 9,5).
- F40: testes de fuzzing dos parsers (Wi-Fi, manifesto, configurações, evidência, CSV do PresentMon) e testes das três regras do diagnóstico que não tinham teste.

- F32.8: a base coletiva só promove um ajuste a `measured` com N ≥ 30, intervalo acima de zero e nenhuma rodada pior (`worse` no `/v1/evidence`).
- F32.7: `/v1/summary` e a página `backend/public/index.html` mostram agregados por classe de hardware (fabricantes, nunca modelos); testes locais do Worker rodam na CI.
- F32.5: teste que impede texto visível em português novo no código (baseline de 778 literais, que só desce) e teste de paridade de chaves e marcadores entre `pt-BR` e `en-US`.
- F32.6: `docs/REVISAO_EN.md` lista as 650 chaves para a revisão do inglês (P-10); `scripts/i18n-review.ps1` atualiza a tabela.

- F31: `scripts/release-assets.ps1` gera SHA256, `latest.json`, SBOM CycloneDX e os manifestos do winget e do Scoop; o workflow `release.yml` monta a release (só com tag e exe assinado).
- F31: `build.ps1` assina com o PFX de um segredo da CI e, sem o segredo, avisa e segue sem assinar. Build determinístico.
- F31: `settings.json` aceita `updates.manifestUrl` (https) para apontar a atualização para outra hospedagem. A atualização devolve o exe anterior se a troca falhar.
- F31: o instalador (`bootstrap.ps1`) prefere a release assinada da mesma versão, conferindo SHA256 e assinatura, e compila só se ela não existir.
- F31: `scripts/reputation.ps1` confere o VirusTotal (meta de no máximo 1 detecção). Roteiro em `docs/DISTRIBUICAO.md`. Nada foi publicado: ⛔ P-04, P-05, P-06, P-11.

- F39.1: assistente do primeiro uso (`--assistente` repete): diagnóstico, plano recomendado, revisão, aplicar e provar em no máximo 3 decisões; botão "Começar guiado" na janela.
- F39.2: `--explicar [id]` explica qualquer ajuste, reparo ou métrica (o que faz, fonte oficial, evidência, risco, o que altera e como desfazer). 28 ajustes ganharam fonte oficial.
- F39.3: a janela mostra Hardware, Modo Reparar, Métricas, Entrada e Explicar; as telas que pedem teste em andamento abrem no terminal com um clique.
- F39.4: nenhum estado depende só de cor: palavra e glifo em diagnóstico, latência de DPC/ISR e comparação antes × depois; nomes para leitores de tela na janela.
- F39.5: `docs/MANUAL.md` e `docs/MANUAL.en.md`, com teste que exige cada comando e cada tela.
- F39.6: o relatório HTML da prova abre com cartão-resumo e link para os resultados públicos; `--diagnostico --html` grava o diagnóstico em HTML autocontido.
- Ajuda: os argumentos de `--jogo`, `--analisar-csv` e `--aplicar` apareciam com `<<` e `>>`.

- Q1: os ajustes experimentais ficam em Ajustes individuais, inclusive quando há resultado positivo na prova local.
- Q2: testes de retomada da prova A/B e de leitura pela ponte de sensores. A cobertura mínima da App passou a 72% na CI.
- BUG-21: a ponte de sensores distingue limite PPT de potência da CPU e temperatura da VRAM de hotspot da GPU.

- F29: Windows 10 22H2 roda os modos de leitura com aviso de fim de suporte; menu e aplicação seguem exigindo Windows 11 (P-08).
- F29: todo ajuste e reparo declara `compat.os` (Windows 10/11 e build mínima). Recall, Widgets, otimizações de jogos em janela,
  resolução de timer e Copilot ficam restritos ao Windows 11; a checagem vem antes da de hardware.
- F29: PC gerenciado por domínio, Entra ID ou MDM fica somente leitura, com a explicação no menu.
- F29: aviso informativo de antivírus de terceiros no diagnóstico.
- F29: build experimental `win-arm64` na CI; NVML, NVAPI, ADLX e IGCL ficam indisponíveis fora de x64. `--doctor` marca ARM64 e
  Windows 10 22H2 em amarelo.
- F29: `scripts/vm-matrix.ps1` executa uma célula da matriz de Windows e grava o resultado em JSON.

- BUG-20: o teste do aviso de hardware desconhecido não depende mais da largura do console nem do idioma do sistema.

- F28: topologia real de CPU por grupos de afinidade, perfis adicionais e catálogo de 633 processadores AMD, Intel e Qualcomm. O diagnóstico mostra a família e a fonte da identificação.
- F28: 550 IDs PCI distinguem GPUs integradas e dedicadas e registram suporte a HAGS, ReBAR e AV1 quando documentado.
- F28: PCs fora do catálogo mantêm o diagnóstico completo e podem aplicar os ajustes do nível 1. O `--doctor --json` inclui os modelos de CPU e os IDs PCI de GPU para ajudar a completar o catálogo.
- F28: o monitor pode ler sensores Radeon e Intel pelos drivers com ADLX 2.0 ou IGCL 1.1. A reversão dos ajustes Radeon foi testada com adaptadores simulados e a escrita aguarda a validação física do P-03.
- F28: o menu de jogos mostra a matriz de anti-cheat por edição com fontes e data. A simulação inclui avisos de conflito, e a revisão mensal lista entradas que precisam ser conferidas.

- F36: telemetria nativa de CPU, GPU, RAM, armazenamento e sistema (117/136 métricas `native`), orçamento DXGI de VRAM,
  teste rápido de disco, diagnóstico de serviços/VBS/Hyper-V/Firewall/Windows Update/dispositivos, pontes somente leitura
  HWiNFO/LHM e fakes ADLX/IGCL. CP-19/20 ficam `declared` até haver perfil PMU validado em Windows. BUG-17 corrige
  presets com contas em qualquer separador de caminho, testes App fora do Windows e markup da ajuda.
- F27: `--monitor` mostra fonte, carga, descarga, autonomia, status, desgaste e ciclos da bateria; o CSV registra essas
  leituras auxiliares. O Guardian reage a AC/bateria com reversão automática e fica fechado quando a fonte é desconhecida.
  Modos de fabricante continuam somente recomendação. A validação em dois notebooks permanece pendente (P-03).
- F35: colunas completas do PresentMon 2.6 (BUG-14), variância, distribuição, pacing, quadros perdidos e gerados, fila de
  render, latência decomposta, polling USB por `bInterval`, agendamento e migração por ETW, `--analisar-csv`,
  `compare-capframex.ps1` e relatório v2. 73 métricas `native`. BUG-15: uma amostra lenta não desliga mais a telemetria.
- F37: Wi-Fi completo (NW-09), traceroute por salto com o trecho do problema (NW-10), nota de bufferbloat por download e upload,
  servidores dos 12 jogos, rede medida durante a captura e alinhada com as travadas, e `--entrada`. 119 métricas `native`.
- F30: `--otimizar` e `--jogo` com simulação por padrão, guias de 12 jogos com versão validada, assistentes de BIOS e de driver,
  dicas de DPC/ISR por driver, 29 políticas individuais de privacidade, 15 reparos (8 novos) e limpeza do cache de shader só com
  os jogos fechados. `BcdAction` aceita valores válidos. Validação em jogo real e na VM pendente (P-01, P-03, P-09).
- F34: catálogo de 136 métricas, motor de telemetria, `--metricas`, `--monitor` com CSV e seção Telemetria no diagnóstico
  e no benchmark. 59 métricas `native`.
- Portão V: o `vm-smoke.ps1` para com mensagem clara (código 2) quando o executável é anterior à F33.
- F33: diagnóstico e `--doctor` compartilham os vestígios de otimizadores, o diagnóstico guarda histórico e omite PCIe de GPUs integradas.
- F33: benchmark mostra as duas definições de low FPS e classifica travadas. O build de desenvolvimento reutiliza o PresentMon em cache.
- Validação da F33: o resumo de vestígios nomeia só otimizadores conhecidos e conta afinidades e reparos, o histórico ignora variações de leitura nos detalhes e o `--doctor` deixa claro que lista só antivírus de terceiros.
- F33: proteção de acesso ao ajuste de áudio, testes de retomada de reversão e analisadores no build. A CI publica cobertura e mutação.
- BUG-13 informa como aviso quando as mitigações do processador foram desativadas. O vestígio permanece no resumo dos otimizadores sem descontar pontos duas vezes.
- F33 acrescenta testes de revisão, backup e reversão com adaptadores simulados. O smoke test do Windows Sandbox verifica os relatórios JSON, o histórico e o SHA256 do PresentMon.
- F19 entrada, áudio, rede, armazenamento e streaming
- F23 manutenção v2 e notificações (B8)
- F18 debloat completo
- Core independente do separador de caminho (testes rodam fora do Windows)
- Plano: backlog das fases parciais, portão de validação, F23 e prompt da F18
- F17 Guardian v2 (parcial)
- F16 GPU dos três fabricantes (parcial)
- F15 configuração dentro dos jogos (parcial)
- F14 modo reparar
- F13 diagnóstico profundo
- F12 benchmark v2: prova estatística
- F11 correções de precisão
- Plano: Parte 2 do roadmap (F11 a F22) e prompt da F11
- F3 a F10: latência, perfis, Guardian, cronogramas, benchmark, jogos, rede e lançamento
- F2 otimização universal (níveis 1 e 2)
- F0 fundação e F1 diagnóstico

- F44.1: `SH-01` entra como `declared`; a documentação pública de ETW/DxgKrnl consultada não define um evento estável que associe criação/compilação de pipeline a um frame. Picos de frametime sem essa evidência não recebem causa.
- F44.2: `SH-02` inventaria bytes e idade das pastas convencionais de cache; Modo Reparar move-as para backup reversível e bloqueia a restauração se houver arquivos novos em conflito.
