# Métricas do NOVAIS boost

## F43 — monitor e apresentação

| ID | Fonte | Leitura e limite |
|---|---|---|
| DS-01 | `EnumDisplaySettings` | Hz atual e maior modo que o driver anuncia na resolução atual; a segunda dimensão é `maximum`. Não é uma leitura de taxa variável nem prova do limite físico do cabo. |
| DS-02 | NVIDIA NVAPI / AMD ADL / Intel IGCL | `declared`: sem integração que confirme VRR ativo. Capacidade e configuração global do Windows não provam uso durante o jogo. |
| DS-03 | PresentMon `PresentMode` | Modo mais frequente na captura; indisponível sem modo reconhecido no CSV. |
| DS-04 | `QueryDisplayConfig.outputTechnology` | Tipo de conexão reportado pelo Windows. A largura de banda do cabo/link não é exposta e não é estimada. |
| DS-05 | PresentMon `Hardware_Composed_Independent_Flip` | Percentual dos quadros da captura com observação explícita desse modo; indisponível sem modos. Isso observa uma apresentação compatível com MPO, não capacidade DXGI. |

## F44 — shaders

| ID | Fonte | Leitura e limite |
|---|---|---|
| SH-01 | ETW/DxgKrnl | `declared`: a documentação pública consultada não define um evento estável que ligue criação/compilação de PSO ao frame. Picos de frametime não são rotulados como compilação de shader por coocorrência genérica de atividade GPU. |
| SH-02 | Metadados de arquivos em `LocalAppData` | `native`: inventaria as pastas convencionais Windows DirectX, NVIDIA e AMD que existem e podem ser lidas. Mostra bytes e idade do arquivo mais antigo; pastas personalizadas ou de outros locais não entram. `--monitor` refaz a leitura a cada minuto. |

## F44 — estabilidade

| ID | Fonte | Leitura e limite |
|---|---|---|
| HW-01 | WHEA-Logger, IDs 17, 19 e 47 | Contagem de eventos corrigidos no log System nos últimos 30 dias. Indica que o Windows registrou o erro, mas não identifica por si só o componente físico. |
| HW-02 | Display 4101 e WER LiveKernelReports | Lê reinícios registrados, dumps recentes e WATCHDOG em dimensões separadas; arquivos genéricos de outros componentes não viram TDR e evidências possivelmente duplicadas não são somadas. Caminho padrão ou local redirecionado local no registro. |
| HW-03 | Application Error 1000 / Application Hang 1002 | Conta falhas por executável de jogo detectado nos últimos 30 dias. Caminho exato é preferido; nome é aceito só se único. Uma falha depois de um ajuste não prova causalidade. |

## F44 — timer, interrupções, energia e processos

| ID | Fonte | Leitura e limite |
|---|---|---|
| SY-25 | `NtQueryTimerResolution` | Consulta somente leitura, em milissegundos, do intervalo atual reportado pelo Windows. A função `ntdll` usada não tem contrato Win32 público; a métrica é best-effort, não define um alvo recomendado e não altera resolução. |
| SY-26 | Registro PnP `MSISupported` | Mostra por dispositivo o bit de suporte MSI declarado pelo driver. Isso não comprova qual modo de interrupção o Windows alocou em execução. Valor ausente fica indisponível. |
| SY-27 | Esquema ativo e `GetProcessInformation(ProcessPowerThrottling)` | Informa `CPMinCores` AC/DC configurado e quantos processos consultáveis declaram EcoQoS. Core parking é uma política mínima de núcleos disponíveis, não o número de núcleos estacionados naquele instante; processos protegidos ou inacessíveis podem não entrar na contagem. |
| SY-28 | `Process.TotalProcessorTime` + `GetProcessIoCounters` durante PresentMon | Para cada quadro acima do limiar de travada, registra o processo com maior atividade observada numa janela de ±0,5 s. A coleta por polling ocorre a cada 250 ms e exclui o jogo capturado. É uma pista temporal, não prova causal; se não houver amostra legível, o processo fica indisponível. |

Para não abrir outra sessão de kernel durante uma captura PresentMon, SY-28 usa contadores de processo somente leitura com polling limitado, sem ETW de Process/Disk. Os offsets do CSV são alinhados pela soma dos frametimes; o teste cobre janelas sintéticas, enquanto a validação com jogos e hardware distintos permanece em P-03.

## F45 — CPU X3D e híbrida

| ID | Fonte | Leitura e limite |
|---|---|---|
| CP-21 | ETW `CSwitch`, nome/PID de processo do parser TraceEvent, CPU Sets e topologia L3 | Proporção de entradas de contexto de executáveis conhecidos de jogos que ocorreram fora do conjunto preferido durante a captura explícita. Só habilitada para modelos X3D catalogados com CCDs assimétricos ou CPU híbrida catalogada; processador/topologia ambíguos ficam indisponíveis. Não mede tempo de CPU nem prova perda de desempenho. O alerta exige pelo menos 100 entradas e mais de 5% fora do conjunto. |
| CP-22 | ETW `CSwitch` entrada/saída por thread de processo de jogo conhecido | Soma os intervalos completos entre entrada e saída da thread, dividida pela duração da captura; fatias abertas nos limites da captura não são estimadas. Mostra a thread mais ocupada e avisa acima de 90% de um processador lógico. O evento não identifica a thread principal lógica do jogo, então o texto deixa essa incerteza explícita. |
| NW-11 | `IUPnPNAT.StaticPortMappingCollection.Count` e resposta STUN opcional | UPnP mostra somente a contagem visível à coleção do Windows neste PC, não um inventário completo do roteador. STUN só é consultado após confirmação; a interface exibe o endpoint reflexivo, mas a telemetria registra apenas se houve resposta. Isso não classifica o tipo de NAT. |
| NW-12 | Microsoft-Windows-WLAN-AutoConfig ETW, evento 14041 | Conta somente solicitações de varredura do provedor/evento exatos observadas durante processo de jogo catalogado numa captura explícita de 20 s. A observação não chama `WlanScan`, não salva ETL/SSID e não prova que a varredura causou uma travada. Sem jogo conhecido ativo, fica indisponível. O evento e as palavras-chave foram conferidos no manifesto desta instalação; P-03 valida variações de Windows e drivers. |
| AU-01 | WASAPI `IAudioClient::GetMixFormat` e `GetDevicePeriod` nos endpoints padrão `eConsole` de saída e captura | Mostra frequência, canais, bits por amostra e períodos reportados. O formato é o mix compartilhado da engine; período padrão é o intervalo da engine compartilhada e o mínimo é o período exclusivo. Não inicializa fluxo e não mede latência de áudio. Uma diferença de taxa só vira achado informativo quando um app catalogado de streaming está ativo; o engine compartilhado pode converter os formatos. |
| EN-01 | PresentMon + `CallNtPowerInformation(SystemBatteryState)` | FPS por watt = FPS médio ÷ média da potência positiva de descarga de todo o sistema. No A/B, exclui o aquecimento descartado; no monitor, usa o jogo catalogado ativo. Exige ao menos duas leituras positivas, todas em descarga confirmada. AC, taxa de carga, falhas ou lacunas ficam indisponíveis. Não usa watts da GPU nem estima a potência total. |

## F46 — streaming

| ID | Fonte | Leitura e limite |
|---|---|---|
| ST-01 | NVML `nvmlDeviceGetEncoderUtilization`; PDH `GPU Engine(*)\Utilization Percentage` | Lê utilização do engine VideoEncode. NVML retorna o percentual e a janela de amostragem. PDH filtra instâncias cujo nome termina em `engtype_VideoEncode` e soma processos por engine físico; não mistura esse valor com uso 3D. ADLX 2.0 publica uso total da GPU, sem métrica documentada específica do encoder, então não é usado como aproximação. [NVML API](https://docs.nvidia.com/deploy/nvml-api/620/pdf/NVML_API_Reference_Guide.pdf#page=138) · [PDH wildcard e consultas](https://learn.microsoft.com/en-us/windows/win32/perfctrs/creating-a-query) · [ADLX IADLXGPUMetrics](https://gpuopen.com/manuals/adlx/adlx-sdk-references/adlx-interfaces/performance-monitoring/iadlxgpumetrics/) |
| ST-02 | OBS obs-websocket v5 `GetStats` | Lê contadores cumulativos `renderSkippedFrames` e `outputSkippedFrames` após opt-in com `--monitor --obs`. A conexão usa `ws://127.0.0.1:4455`, somente leitura; a senha é protegida com DPAPI CurrentUser e nunca vai ao log. `GetStats.outputSkippedFrames` permanece agregado e não é usado para atribuir causa. A regra F46.4 consulta também `GetStreamStatus`: congestionamento ≥5% com aumento de quadros pulados na saída de transmissão é reportado como congestionamento de rede, sem inferir o que o provocou. [Protocolo oficial](https://github.com/obsproject/obs-websocket/blob/master/docs/generated/protocol.json) · [API de output do OBS](https://docs.obsproject.com/reference-outputs#obs_output_get_congestion) · [DPAPI CurrentUser](https://learn.microsoft.com/en-us/windows/win32/api/dpapi/nf-dpapi-cryptprotectdata) |
| ST-03 | PresentMon local, OBS gravando × parado, `BenchmarkSession` | O comando `--obs-custo <game-id>` descarta 10 s de aquecimento, analisa 30 s por captura, alterna a ordem das condições e compara 3–5 rodadas pelo mesmo bootstrap de 95% da prova A/B. ST-03 publica o custo medido no 1% low com IC invertido para expressar custo positivo. É gravação local; rede/stream de plataforma não entram no resultado. |

## F47 — índice de ganho

| ID | Fonte | Leitura e limite |
|---|---|---|
| GN-01 | Rodadas PresentMon pareadas no mesmo PC | Para cada rodada, calcula a média geométrica das razões depois/antes de FPS médio, 1% low e latência PC invertida. Reamostra rodadas pareadas 10.000 vezes para o IC de 95%. Índice 1 significa sem mudança; exige FPS, 1% low e latência PC válidos em todas as rodadas. Capturas sem latência PC não publicam GN-01. O histórico local salva índice e IC para relatórios do achado com ID do ajuste testado. |
| GN-02 | Índices GN-01 por rodada | Coeficiente de variação amostral entre rodadas; acima de 3% o resultado é instável e deve ser repetido. O histórico local salva o CV; o produto oculta percentual e IC do A/B até a repetição. |
| GN-03 | Base coletiva `/v1/summary` (somente após opt-in) | Mostra a variação média do 1% low de um ajuste somente para a classe ampla de fabricante CPU/GPU correspondente, com pelo menos 30 amostras daquele ajuste e limite inferior do IC de 95% acima de zero. O dado é `Estimated`, identificado como coletivo e nunca representa uma medição deste PC. |

O PresentMon do monitor abre uma sessão nomeada separada, filtra o executável de jogo ativo e não interrompe sessões de terceiros. O CSV é temporário e é removido quando o monitor termina. `SYSTEM_BATTERY_STATE.Rate` é assinado: só valor negativo com o sinal `Discharging` ativo representa descarga. A confirmação de leitura em notebooks reais permanece em P-03.

NW-11 segue o contrato STUN Binding: o endereço reflexivo é o mapeamento observado para o servidor, não um diagnóstico de NAT. O método experimental de descoberta de comportamento NAT do RFC 5780 requer servidor compatível, então o produto não anuncia “NAT aberto/estrito”. O STUN público padrão é contatado apenas após consentimento. [RFC 8489](https://www.rfc-editor.org/rfc/rfc8489) · [RFC 5780](https://www.rfc-editor.org/rfc/rfc5780) · [exemplo oficial WebRTC de servidor STUN](https://webrtc.org/getting-started/peer-connections).

NW-12 usa o evento de solicitação publicado pelo provedor WLAN local. O aplicativo não chama `WlanScan`, porque essa API inicia uma nova varredura e pode afetar a latência. Os eventos de WLAN e os campos podem variar conforme Windows e driver; a implementação filtra o ID 14041 e a máscara observada no manifesto local, sem ler payload de SSID. [WlanScan](https://learn.microsoft.com/en-us/windows/win32/api/wlanapi/nf-wlanapi-wlanscan) · [solução de problemas de WLAN](https://learn.microsoft.com/en-us/windows/win32/ndf/troubleshooting-wireless-lan-connections).

AU-01 consulta os dois endpoints padrão sem chamar `IAudioClient::Initialize`, `Start` ou `Stop`. `GetMixFormat` devolve o formato usado internamente pelo engine para fluxos compartilhados, não necessariamente o formato físico do dispositivo; `GetDevicePeriod` separa o intervalo padrão compartilhado do mínimo exclusivo. O achado de taxas diferentes é informativo para processos classificados como streaming e não atribui atraso ou perda. [Endpoint padrão](https://learn.microsoft.com/en-us/windows/desktop/api/Mmdeviceapi/nf-mmdeviceapi-immdeviceenumerator-getdefaultaudioendpoint) · [GetMixFormat](https://learn.microsoft.com/en-us/windows/win32/api/audioclient/nf-audioclient-iaudioclient-getmixformat) · [GetDevicePeriod](https://learn.microsoft.com/en-us/windows/win32/api/audioclient/nf-audioclient-iaudioclient-getdeviceperiod) · [WAVEFORMATEX](https://learn.microsoft.com/en-us/windows/win32/api/mmreg/ns-mmreg-waveformatex).

O ajuste individual `display.refresh_max` compara o modo atual com a maior taxa que o driver anuncia na mesma resolução. Ao aplicar, o backup local preserva o modo anterior, o usuário confirma a imagem em até 15 s e um timer independente restaura a taxa anterior quando não há confirmação. Não entra nos níveis nem roda nas suítes com API nativa: os testes usam `IDisplayModeSettings` fake.

`--explicar display.vrr` orienta a conferência de G-SYNC, FreeSync e Adaptive Sync usando documentação oficial. É somente leitura; DS-02 segue `declared` até existir uma integração confiável que consulte o estado ativo. No relatório, `refresh-rate` fica em primeiro quando há perda observada entre taxa atual e máxima reportada; os demais achados seguem a penalidade de score, sem estimativa de ganho em FPS.

O catálogo `data/metrics.json` tem 162 métricas em 13 áreas (143 `native`, 15 `bridge` e 4 `declared` no fechamento F49). Cada entrada tem uma fonte, um estado e, quando a leitura pode faltar, a razão de indisponibilidade. Os estados são:

- `native`: o app publica a métrica pelo motor de telemetria. `MetricCollectors` registra o coletor de cada uma, e o teste
  `MetricCatalogIsComplete` exige que o catálogo e o código listem as mesmas.
- `bridge`: leitura de uma ferramenta que o usuário já usa (HWiNFO ou LibreHardwareMonitor).
- `declared`: ainda sem fonte segura. O motivo aparece em pt-BR e en-US.

A cobertura de `--metricas` é `(native + bridge) ÷ total`, com uma casa decimal. Leituras ausentes são gravadas com qualidade
`Unavailable` e valor nulo.

A cobertura de mutação é uma medida separada da telemetria do PC. O workflow semanal `mutation.yml` mede o Core crítico e
inclui `Distribution`, `Community`, `GuidedSetup`, `Explain` e `DiagnosticHtml`; o portão exige pelo menos 83%, atualiza
`docs/audit-evidence.json` e abre ou atualiza um PR automático.

O catálogo de ajustes também separa fonte e recomendação: níveis só selecionam ajustes `documented`/`measured` com URL
oficial, enquanto valores não confirmados permanecem experimentais, individuais e sujeitos à reversão testada. A ingestão
de evidência de laboratório marca `individualOnly` se qualquer classe registrar rodada pior; isso retira o ajuste dos
níveis mesmo que outra classe tenha resultado positivo. A decisão guarda hash SHA-256 e ID para ser idempotente.

A compatibilidade do sistema operacional não é uma métrica de desempenho: a GUI e o terminal usam `WindowsSupport.Level`
para manter o Windows 10 em modo de leitura enquanto P-08 estiver pendente. A GUI desabilita Aplicar e Reverter e mantém
o motivo visível.

Os rótulos das métricas seguem o idioma da configuração durante cada chamada à CLI; `Program.Run` restaura o idioma do
processo ao retornar. Os IDs, estados, valores e fontes do catálogo não dependem do idioma. A revisão F42 confere que
`pt-BR` e `en-US` têm o mesmo conjunto de chaves e os mesmos placeholders.

Os rótulos de limite PPT e junção de memória são classificados como CP-12 e GP-07. Testes com leituras simuladas
verificam os IDs, o instante e a fonte da leitura, inclusive quando somente a segunda ponte está disponível.

| Coletor | Métricas | Quando lê |
|---|---|---|
| `hardware` | GPU (NVML, cfgmgr32), RAM (GetPerformanceInfo, SMBIOS), disco (MSFT_StorageReliabilityCounter, fsutil), sistema, rede | A cada diagnóstico |
| `presentmon` | FR-01 a FR-06, FR-08, FR-11, LT-01, LT-02, GP-17 | A cada rodada de benchmark |
| `etw-kernel` | LT-10, LT-11, CP-21, CP-22 | Na captura ETW explícita de 20 s no teste de DPC/ISR por driver |
| `guardian` | SY-05, SY-06, SY-10, SY-11, RM-21 | A cada amostra do Guardian |
| `network` | NW-01 a NW-06 | Nos testes de ping, DNS e servidores |
| `wifi-scan` | NW-12 | Na captura local WLAN de 20 s, após confirmação explícita |
| `wasapi-audio` | AU-01 | No diagnóstico somente leitura dos endpoints de áudio |
| `input` | LT-07 | No teste do mouse |
| `quick-bench` | DK-05 | No teste rápido |
| `startup` | SY-08 | Na tela de inicialização |
| `pdh` | CP-01, CP-15, CP-16, RM-17 | No `--monitor` e no teste de latência |
| `dxgi` | GP-14 | No `--monitor`, por adaptador compatível |
| `event-log` | HW-01 a HW-03 | Em cada diagnóstico detalhado; janela de 30 dias |

`GP-14` lê `Budget`, em bytes, em `IDXGIAdapter3::QueryVideoMemoryInfo` com o segmento de memória local. É o orçamento
que o Windows atribui ao processo que faz a consulta. [Documentação da DXGI](https://learn.microsoft.com/en-us/windows/win32/api/dxgi1_4/nf-dxgi1_4-idxgiadapter3-queryvideomemoryinfo).

`SY-22` combina o cache local do Windows Update e os marcadores de reinício. A leitura vale `1` se uma das fontes indicar pendência,
`0` quando ambas confirmarem ausência e `Unavailable` quando faltar uma resposta para concluir. [Consulta local do Windows Update](https://learn.microsoft.com/en-us/windows/win32/api/wuapi/nf-wuapi-iupdatesearcher-put_online).

`FR-11` (travadas por minuto) é `60 × travadas ÷ duração analisada em segundos`. `NW-04` (bufferbloat) é
`max(0, ping médio sob download − ping médio parado)`. `SY-20` lista os produtos do Windows Security Center
(`root\SecurityCenter2`), com o Microsoft Defender incluído.

## Leituras auxiliares do notebook no F27

As informações de carga, saúde e autonomia do painel `--monitor` seguem como linhas auxiliares no CSV, com IDs
`battery.power-source`, `battery.charge-percent`, `battery.discharge-watts`, `battery.estimated-runtime-minutes`,
`battery.status`, `battery.wear-percent` e `battery.cycle-count`. A fonte nativa é `CallNtPowerInformation(SystemBatteryState)`;
status, desgaste e ciclos usam `Win32_Battery` quando expostos. EN-01 usa somente as leituras válidas de descarga de todo o
sistema. Ausência vira `Unavailable`, sem estimar valores.

## Métricas acrescentadas na F36

| Métrica | Fórmula / unidade | Fonte e ausência |
|---|---|---|
| CP-03 | `100 × tempo de CPU da thread ÷ tempo de parede`, percentual por thread | `ProcessThread.TotalProcessorTime` do processo em primeiro plano; threads que desapareceram ficam ausentes |
| CP-08 | watts do contador `Power Meter\\Power` | PDH Energy/Power Meter quando o firmware expõe o objeto; ponte HWiNFO/LHM como reserva |
| CP-09/10 | temperatura de CPU e do pacote, °C | HWiNFO Shared Memory ou LHM WMI; sem sensor fica `Unavailable` |
| CP-12/13 | limite de potência e limite de corrente, % | HWiNFO/LHM; sem leitura não se grava zero |
| GP-06/07/10 | hotspot °C, temperatura de memória °C e tensão V | ADLX 2.0 quando a Radeon expõe a leitura; ponte disponível nas demais GPUs |
| GP-01/02/03/05/08/13 | atividade, clocks de GPU e VRAM, temperatura, potência e VRAM usada | IGCL 1.1 na Intel, conforme as leituras publicadas pelo driver |
| GP-14 | orçamento de memória local em bytes | `IDXGIAdapter3::QueryVideoMemoryInfo(node 0, LOCAL)`; cada adaptador tem sua dimensão |
| RM-07, RM-09..12, RM-15/16 | timings, ciclos e modo de memória, conforme unidade do catálogo | HWiNFO/LHM; sem ponte permanecem `bridge` sem valor |
| DK-01/02/06 | MB/s de leitura, escrita e escrita sequencial | arquivo temporário de 1 GiB, acesso sem cache; o arquivo é apagado em `finally` |
| DK-03/04 | IOPS de leitura/escrita aleatória de 4 KiB | operações aleatórias sem cache durante a janela do teste |
| DK-13/14 | geração e largura atuais do link PCIe | propriedades PCI do cfgmgr32; ausência de PNPDeviceID deixa o valor nulo |
| DK-16 | nome do driver do controlador | `driverquery`/`Win32_SystemDriver`; não é inferido a partir da marca do disco |
| SY-04 | milissegundos do `BootDuration` | Diagnostics-Performance, evento 100 |
| SY-07 | quantidade de serviços terceiros cujo tipo de início difere do padrão | `Win32_Service` cruzado com `data/critical-services.json` |
| SY-09 | tarefas agendadas de terceiros e habilitadas | saída CSV de `schtasks`; tarefas Microsoft são excluídas |
| SY-16/18 | estado 1/0 de VBS e presença do hypervisor | `Win32_DeviceGuard` e `Win32_ComputerSystem.HypervisorPresent` |
| SY-21 | perfis de firewall habilitados / perfis encontrados | `MSFT_NetFirewallProfile.Enabled` |
| SY-22 | estado 1 quando há update ou reinício pendente | Windows Update COM e marcadores documentados de reboot |
| SY-23 | contagem de `ConfigManagerErrorCode != 0` | `Win32_PnPEntity`; os dispositivos também ficam no diagnóstico profundo |

`GP-14` é um orçamento de memória do WDDM, não a VRAM física total. A regra de VRAM agrupa por adaptador e só
compara `GP-13 > GP-14` quando ambas as leituras existem.

## Frames e latência da F35

Colunas confirmadas em `PresentMon/CsvOutput.cpp` da tag v2.6.0. No modo padrão (sem `--v2_metrics`), a 2.6 grava
`MsBetweenPresents`, `MsCPUBusy`, `MsCPUWait`, `MsGPULatency`, `MsGPUTime`, `MsGPUBusy`, `MsGPUWait`, `MsUntilDisplayed`,
`MsAnimationError`, `MsAllInputToPhotonLatency`, `MsClickToPhotonLatency`, `AllowsTearing` e `PresentMode`. `MsPCLatency`
só aparece com `--track_pc_latency`, e `FrameType` só com `--track_frame_type`. No modo `--v2_metrics`, os nomes perdem o
prefixo `Ms` e existem `DisplayLatency` e `DisplayedTime`; o leitor aceita os dois formatos.

| Métrica | Fórmula | Unidade |
|---|---|---|
| FR-07 variância | desvio padrão amostral `√(Σ(t − média)² ÷ (N − 1))`; CV = desvio ÷ média | ms |
| FR-09 pacing | média de `|MsAnimationError|` com pelo menos 10 valores; senão, média de `|t[i] − t[i−1]|` | ms |
| FR-10 distribuição | quadros por faixa (limites de 240, 144, 120, 90, 60, 45, 30 e 20 FPS) e percentis 1 a 99,9 | ms |
| FR-12 quadros perdidos | quadros com `MsUntilDisplayed` (ou `DisplayedTime`) = NA | quadros |
| FR-13 fila de render | média de `MsGPULatency` (início do quadro na CPU até o início na GPU); em quadros = ÷ mediana do tempo de quadro | ms |
| LT-03 jogo | média de `MsCPUBusy` | ms |
| LT-04 render | média de `MsGPUTime` | ms |
| LT-05 fila da GPU | média de `max(0, MsGPULatency − MsCPUBusy)` | ms |
| LT-06 até a tela | média de `MsCPUBusy + MsUntilDisplayed` (ou `DisplayLatency`) nos quadros exibidos | ms |
| LT-08 / LT-07 polling USB | baixa e full speed: `1000 ÷ bInterval`; high e super speed: `8000 ÷ 2^(bInterval − 1)`; o endpoint de interrupção IN mais rápido do aparelho | Hz |
| NW-04 bufferbloat | maior de `max(0, ping médio sob download − ping médio parado)` e do mesmo valor sob upload; as notas vão de A+ (< 5 ms) a F (≥ 400 ms) | ms |
| NW-09 Wi-Fi | texto "padrão · banda · canal · dBm" da conexão; canal = (MHz − 2407) ÷ 5 em 2,4 GHz, (MHz − 5000) ÷ 5 em 5 GHz e (MHz − 5950) ÷ 5 em 6 GHz; sinal = RSSI do driver (ou −100 + qualidade ÷ 2) | texto |
| NW-10 rota | texto "N saltos · destino X ms · perda persistente no salto K"; perda persistente começa num salto com ≥ 10% e permanece nos seguintes que respondem e no destino; salto de latência = aumento ≥ 40 ms mantido até o destino | texto |
| LT-09 interrupção USB | maior DPC ou ISR do `USBXHCI.SYS` na gravação ETW | ms |
| LT-12 agendamento | p50 e p99 do tempo entre `ReadyThread` e o `CSwitch` que põe a thread para rodar | µs |
| CP-18 espera pronta | média do mesmo intervalo | µs |
| CP-17 migração | `CSwitch` em processador lógico diferente do anterior da mesma thread, por segundo | eventos/s |

A barra de latência soma jogo + fila + render + tela = total. O trecho "tela" é
`total − max(MsGPULatency, MsCPUBusy) − MsGPUTime`, com mínimo zero.

# Métricas de frame

## Janela da captura

O benchmark usa o CSV do PresentMon do processo escolhido. Uma rodada da prova A/B dura 60 s. A prova descarta os primeiros 10 s acumulados de cada rodada, incluindo o quadro que atinge esse limite. A captura avulsa usa a duração escolhida na tela. As fórmulas usam os quadros com tempo positivo e finito que restam na janela. Uma rodada precisa ter pelo menos 10 quadros válidos.

Considere `N` quadros, `t[i]` em milissegundos e `S` a soma dos tempos. Para um percentil, ordene a amostra do menor ao maior e use a posição `p × (N − 1)`, começando pelo índice zero. Interpole entre os dois vizinhos na proporção da parte fracionária. O P50 é a mediana.

| Métrica | Fórmula na janela válida | Unidade |
|---|---|---|
| Quadros | `N` | quadros |
| Duração analisada | `S / 1000` | s |
| FPS médio | `1000 × N / S` | FPS |
| Tempo de quadro médio | `S / N` | ms |
| Tempo de quadro P99 | percentil de ordem `0,99` dos tempos de quadro | ms |
| 1% low, média dos quadros mais lentos | `1000 / média dos max(1, piso(0,01 × N)) maiores tempos` | FPS |
| 0,1% low, média dos quadros mais lentos | `1000 / média dos max(1, piso(0,001 × N)) maiores tempos` | FPS |
| 1% low, percentil | `1000 / P99 dos tempos` | FPS |
| 0,1% low, percentil | `1000 / P99,9 dos tempos` | FPS |
| CPU e GPU ocupadas | `100 × mediana dos tempos ocupados / mediana dos tempos de quadro`, por componente. Exige pelo menos dez amostras não negativas do componente. | % |
| Latência do PC e clique à imagem | Média aritmética dos valores positivos da coluna correspondente, quando disponível. | ms |
| Travadas | Conta os quadros com tempo estritamente maior que `T = max(2 × mediana, mediana + limite absoluto)`. | quadros |

O limite absoluto padrão é 8 ms. Ele pode ser alterado em `benchmark.stutterMinimumMs` no `settings.json`. As classes são leve quando `T < t ≤ 1,5T`, média quando `1,5T < t ≤ 2T` e grave quando `t > 2T`. O total é a soma das classes.

O gráfico conserva o maior tempo em cada bloco de quadros ao reduzir a série. O teto da escala em milissegundos é `max(1, 1,2 × P99)`, calculado sobre os pontos exibidos dos dois lados. A classificação de gargalo usa GPU ocupada em pelo menos 90% para indicar GPU, e GPU e CPU abaixo de 75% para indicar limite de quadros. Sem amostra de GPU suficiente, o gargalo fica desconhecido. Nos demais casos, a indicação é CPU ou sistema.

## Exemplos dos testes

- `PercentilesUseLinearInterpolation` usa nove quadros de 5 ms e um de 25 ms. A posição do P99 é 8,91 e seu valor é 23,2 ms.
- `OnePercentLowBothDefinitions` usa 990 quadros de 5 ms, nove de 20 ms e um de 40 ms. Os dez mais lentos têm média de 22 ms, o que dá 45,45 FPS, e o P99 é 5,15 ms, o que dá 194,17 FPS. Para 0,1%, a média usa o quadro de 40 ms (25 FPS) e o P99,9 é 20,02 ms (49,95 FPS).
- `StutterUsesAbsoluteAndRelativeThresholds` usa doze quadros de 4 ms e os tempos de 9, 12, 15, 20 e 30 ms. O limiar é 12 ms. Os três últimos quadros entram nas classes leve, média e grave, respectivamente. Com mediana de 30 ms, o limiar passa a 60 ms e um quadro de 70 ms conta como leve.

## Comparação antes e depois

Cada lado usa de três a cinco rodadas. A tabela exibe a média e o desvio padrão amostral da métrica por lado. A mudança é `100 × (média depois − média antes) / média antes`. O intervalo de confiança usa os percentis interpolados 2,5 e 97,5 de 10.000 mudanças calculadas por bootstrap de rodadas inteiras.

Para FPS, uma mudança positiva é uma melhora. Para tempo de quadro, a melhora é negativa. A classificação exige mudança de pelo menos 1% e intervalo inteiramente no lado correspondente. O veredito geral usa FPS médio e 1% low pela média dos quadros mais lentos. Uma perda comprovada em qualquer um prevalece. Capturas anteriores mantêm as médias salvas e omitem percentis que não foram gravados.
