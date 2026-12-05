# Revisão do inglês (P-10)

Gerado por `scripts/i18n-review.ps1`. Corrija o texto em `data/i18n/en-US.json` (a coluna *Inglês* mostra o valor atual) e mantenha os marcadores como `{0}` e `{1}`.
O manual em inglês está em [MANUAL.en.md](MANUAL.en.md).

| Chave | Português | Inglês |
|---|---|---|
| `a11y.better` | melhor | better |
| `a11y.critical` | CRÍTICO | CRITICAL |
| `a11y.info` | INFO | INFO |
| `a11y.ok` | OK | OK |
| `a11y.warning` | ATENÇÃO | WARNING |
| `a11y.worse` | pior | worse |
| `analyze.missingFile` | Informe um CSV do PresentMon que exista depois de --analisar-csv. | Give an existing PresentMon CSV after --analisar-csv. |
| `anticheat.Capable` | compatibilidade com {0} | {0} capability |
| `anticheat.Conditional` | {0} conforme o modo, a conta ou o PC | {0} depending on mode, account, or PC |
| `anticheat.Hvci` | HVCI | HVCI |
| `anticheat.Iommu` | IOMMU | IOMMU |
| `anticheat.Required` | {0} obrigatório | {0} required |
| `anticheat.requirements` | Requisitos publicados de anti-cheat | Published anti-cheat requirements |
| `anticheat.review` | Esta entrada precisa de revisão. Consulte a fonte: {0} | This entry is due for review. Check the source: {0} |
| `anticheat.rule` | {0} · {1} · {2} · {3} · conferido em {4:d} | {0} · {1} · {2} · {3} · checked {4:d} |
| `anticheat.SecureBoot` | Secure Boot | Secure Boot |
| `anticheat.Tournament` | {0} em torneios | {0} in tournaments |
| `anticheat.Tpm2` | TPM 2.0 | TPM 2.0 |
| `anticheat.tweakWarning` | Este ajuste pode conflitar com os requisitos de {0}. Mantenha as proteções exigidas pelo jogo. | This tweak may conflict with the requirements for {0}. Keep the protections required by the game enabled. |
| `anticheat.unknown` | sem requisito de segurança confirmado para esta versão | no security requirement confirmed for this release |
| `anticheat.Vbs` | VBS | VBS |
| `antivirus.advice` | Se um ajuste falhar, confira o histórico do antivírus. Nunca desligue o antivírus: se confiar no NOVAIS boost, adicione uma exceção só para a pasta do programa. | If a tweak fails, check the antivirus history. Never turn the antivirus off: if you trust NOVAIS boost, add an exception only for the program folder. |
| `antivirus.detail` | Alguns antivírus bloqueiam alterações no registro e nos serviços ou acusam falso positivo em otimizadores. Um ajuste bloqueado aparece como falha e não muda nada. | Some antivirus products block registry and service changes or flag optimizers as false positives. A blocked tweak shows up as a failure and changes nothing. |
| `antivirus.title` | Antivírus de terceiros: {0} | Third-party antivirus: {0} |
| `benchmark.invalidStutterMinimum` | benchmark.stutterMinimumMs precisa ser um número finito maior ou igual a zero. | benchmark.stutterMinimumMs must be a finite non-negative number. |
| `benchmark.low01Average` | 0,1% low (média) | 0.1% low (average) |
| `benchmark.low01Percentile` | 0,1% low (percentil) | 0.1% low (percentile) |
| `benchmark.low1Average` | 1% low (média) | 1% low (average) |
| `benchmark.low1Percentile` | 1% low (percentil) | 1% low (percentile) |
| `benchmark.metricUnavailable` | A captura não contém essa métrica. | The capture does not contain this metric. |
| `benchmark.mild` | Travadas leves | Mild stutters |
| `benchmark.moderate` | Travadas médias | Moderate stutters |
| `benchmark.severe` | Travadas graves | Severe stutters |
| `benchmark.stutters` | Travadas por gravidade · {0} leves · {1} médias · {2} graves | Stutters by severity · {0} mild · {1} moderate · {2} severe |
| `benchmark.stuttersAfter` | Depois | After |
| `benchmark.stuttersBefore` | Antes | Before |
| `bios.guide.above4g` | Above 4G Decoding | Above 4G Decoding |
| `bios.guide.cstates` | Estados de repouso da CPU | CPU idle states |
| `bios.guide.example` | Os caminhos são exemplos por família. Confirme no manual do modelo e da versão de BIOS. Registre o estado atual antes de qualquer mudança manual. | These are example paths for the board family. Check the manual for your model and BIOS version. Record the current setting before making manual changes. |
| `bios.guide.igpu` | Gráficos integrados | Integrated graphics |
| `bios.guide.memory` | Perfil de memória EXPO/XMP | EXPO/XMP memory profile |
| `bios.guide.pbo` | Precision Boost Overdrive | Precision Boost Overdrive |
| `bios.guide.rebar` | Resizable BAR | Resizable BAR |
| `bios.guide.setting` | {0} · {1} | {0} · {1} |
| `bios.guide.title` | Assistente de BIOS para {0} ({1}) | BIOS guide for {0} ({1}) |
| `bufferbloat.directions` | Download: nota {0} (+{1:0} ms) · Upload: nota {2} (+{3:0} ms, {4:0} Mbps). A nota geral é a pior das duas. | Download: grade {0} (+{1:0} ms) · Upload: grade {2} (+{3:0} ms, {4:0} Mbps). The overall grade is the worse of the two. |
| `bufferbloat.underUpload` | Internet sob upload | Internet under upload |
| `bufferbloat.uploadRunning` | Medindo internet sob upload... | Measuring the internet under upload... |
| `capture.lossDetail` | Pacotes de teste se perderam enquanto você jogava. | Test packets were lost while you played. |
| `capture.lossTitle` | Perda de {0:0.#}% de pacotes durante a captura | {0:0.#}% packet loss during the capture |
| `capture.network` |   rede durante a captura: ping {0:0} ms · jitter {1:0.0} ms · perda {2:0.#}% · máximo {3:0} ms |   network during the capture: ping {0:0} ms · jitter {1:0.0} ms · loss {2:0.#}% · max {3:0} ms |
| `capture.networkAdvice` | A causa provável é a rede, não o PC. Use cabo, feche downloads e rode o teste de rota (menu Rede). | The likely cause is the network, not the PC. Use a cable, close downloads and run the route test (Network menu). |
| `capture.networkDetail` | O ping teve {0} pico(s) ou perda durante a captura, na mesma hora das travadas. | Ping had {0} spike(s) or losses during the capture, at the same time as the stutters. |
| `capture.networkTitle` | {0} de {1} travadas coincidem com picos de ping | {0} of {1} stutters match ping spikes |
| `cli.analyzeHelp` | Calcula FPS, lows, distribuição, pacing e latência de um CSV do PresentMon, sem administrador. | Computes FPS, lows, distribution, pacing and latency from a PresentMon CSV, without administrator rights. |
| `cli.doctorHelp` | Verifica a instalação e o ambiente do PC sem precisar de administrador. | Checks the installation and the PC environment without administrator rights. |
| `cli.explainHelp` | Explica um ajuste, reparo ou métrica: o que faz, fonte oficial, evidência, risco e como desfazer. Sem id, lista tudo. | Explains a tweak, repair or metric: what it does, official source, evidence, risk and how to undo it. Without an id, lists everything. |
| `cli.guidedHelp` | Refaz o assistente do primeiro uso: diagnóstico, plano recomendado, aplicar e provar, em no máximo 3 decisões. | Repeats the first-run assistant: diagnosis, recommended plan, apply and prove, in at most 3 decisions. |
| `cli.htmlHelp` | Com --diagnostico, grava também um relatório HTML compartilhável. | With --diagnostico, also writes a shareable HTML report. |
| `cli.htmlSaved` | Relatório HTML salvo em {0} | HTML report saved to {0} |
| `cli.inputHelp` | Relatório de entrada: polling do teclado e do mouse, controladores USB compartilhados e aceleração do mouse, sem administrador. | Input report: keyboard and mouse polling, shared USB controllers and mouse acceleration, without administrator rights. |
| `cli.jsonHelp` | Emite somente JSON em --doctor, --diagnostico, --simular, --reparar, --metricas ou --analisar-csv. | Outputs only JSON with --doctor, --diagnostico, --simular, --reparar, --metricas or --analisar-csv. |
| `cli.jsonUsage` | Use --json com um único modo: --doctor, --diagnostico, --simular, --reparar, --metricas ou --analisar-csv. | Use --json with one mode: --doctor, --diagnostico, --simular, --reparar, --metricas or --analisar-csv. |
| `cli.labHelp` | Prepara um plano A/B repetível do laboratório; somente leitura, sem aplicar ajustes. | Prepares a repeatable lab A/B plan; read-only, no tweaks are applied. |
| `cli.metricsHelp` | Lista as 136 métricas, o estado de cada uma (native, bridge ou declared) e a cobertura, sem administrador. | Lists the 136 metrics, the state of each one (native, bridge or declared) and the coverage, without administrator rights. |
| `cli.monitorHelp` | Painel ao vivo das métricas que o app lê sozinho, sem administrador. --csv grava cada leitura. | Live panel of the metrics the app reads itself, without administrator rights. --csv records every reading. |
| `cli.readOnlyConflict` | Escolha um único modo somente leitura. | Choose a single read-only mode. |
| `cli.tcpUnreadable` | O estado atual de {0} não pôde ser lido. | The current state of {0} could not be read. |
| `cli.windowsRequired` | O NOVAIS boost requer Windows 11. No Windows 10 22H2 funcionam só os modos de leitura (--doctor, --diagnostico, --metricas, --monitor, --simular, --reparar e --analisar-csv). | NOVAIS boost requires Windows 11. On Windows 10 22H2 only the read-only modes run (--doctor, --diagnostico, --metricas, --monitor, --simular, --reparar and --analisar-csv). |
| `compatibility.cacheTopologyAsymmetric` | Os CCDs têm caches L3 de tamanhos diferentes. Mantenha o plano Equilibrado para o Windows direcionar o jogo ao CCD adequado. | The CCDs have different L3 cache sizes. Keep the Balanced plan so Windows can schedule the game on the appropriate CCD. |
| `compatibility.cacheTopologyUnknown` | A topologia L3 desta CPU não pôde ser confirmada. Para manter a distribuição do Windows, este ajuste fica bloqueado. | This CPU's L3 topology could not be confirmed. This tweak is blocked so Windows can keep scheduling work safely. |
| `compatibility.gpuHags` | requer uma GPU com suporte confirmado a HAGS | requires a GPU with confirmed HAGS support |
| `compatibility.osEdition` | Requer uma edição compatível do Windows ({0}). | Requires a supported Windows edition ({0}). |
| `compatibility.osMinBuild` | requer o Windows build {0} ou mais novo (este PC: {1}) | requires Windows build {0} or newer (this PC: {1}) |
| `compatibility.osUnknown` | versão do Windows não identificada | Windows version not identified |
| `compatibility.osWindows10Only` | disponível só no Windows 10 | available only on Windows 10 |
| `compatibility.osWindows11Only` | disponível só no Windows 11 | available only on Windows 11 |
| `config.invalidJson` | JSON inválido ou com chaves duplicadas. | JSON is invalid or contains duplicate keys. |
| `config.invalidValue` | O formato da chave {0} não aceita o valor informado. | The {0} key does not accept this value in the current format. |
| `config.jsonScalar` | A chave {0} espera um valor JSON simples. | The {0} key requires a simple JSON value. |
| `config.singleLine` | A chave {0} espera um valor em uma única linha. | The {0} key requires a single-line value. |
| `device.targets` | Dispositivos: {0}. | Devices: {0}. |
| `diagnostic.f36.boot.advice` | Use o evento 100 para localizar a etapa lenta e revise inicialização, armazenamento e atualizações pendentes. | Use event 100 to locate the slow stage and review startup, storage, and pending updates. |
| `diagnostic.f36.boot.title` | Inicialização lenta | Slow boot |
| `diagnostic.f36.cstate.advice` | Identifique o driver no relatório ETW antes de mudar energia; não desative C-states automaticamente. | Identify the driver in the ETW report before changing power; do not disable C-states automatically. |
| `diagnostic.f36.cstate.title` | C-states profundos coincidem com latência DPC | Deep C-states coincide with DPC latency |
| `diagnostic.f36.device.advice` | Abra o Gerenciador de Dispositivos, anote o código e reinstale somente o driver oficial correspondente. | Open Device Manager, note the code, and reinstall only the matching official driver. |
| `diagnostic.f36.device.title` | Dispositivo com erro | Device error |
| `diagnostic.f36.disk-queue.advice` | Observe a atividade por processo, saúde do disco e paginação antes de mover ou limpar qualquer arquivo. | Inspect per-process activity, disk health, and paging before moving or deleting files. |
| `diagnostic.f36.disk-queue.title` | Fila do disco elevada | High disk queue |
| `diagnostic.f36.e-core.advice` | Revise o plano e a afinidade somente após medir; o NOVAIS não toca processos protegidos por anti-cheat. | Review the power plan and affinity only after measuring; NOVAIS never touches anti-cheat protected processes. |
| `diagnostic.f36.e-core.title` | Jogo concentrado nos E-cores | Game concentrated on E-cores |
| `diagnostic.f36.firewall.advice` | Reative o perfil no Windows Security; o NOVAIS não desativa o Defender nem o firewall. | Re-enable the profile in Windows Security; NOVAIS never disables Defender or the firewall. |
| `diagnostic.f36.firewall.title` | Firewall do Windows desabilitado | Windows Firewall disabled |
| `diagnostic.f36.gpu-power.advice` | Confira fonte, cabos separados e limite oficial da placa; não faça overclock automático. | Check the PSU, separate power cables, and the board's official limit; do not overclock automatically. |
| `diagnostic.f36.gpu-power.title` | GPU limitada por potência com folga térmica | GPU power-limited with thermal headroom |
| `diagnostic.f36.hard-faults.advice` | Investigue pressão de RAM e o disco de paginação; mantenha a paginação gerenciada pelo Windows. | Investigate RAM pressure and the paging disk; keep paging system-managed. |
| `diagnostic.f36.hard-faults.title` | Hard faults elevados | High hard faults |
| `diagnostic.f36.nvme.advice` | Confira o slot M.2, o compartilhamento de linhas no manual da placa-mãe e o dissipador; não force uma geração ou largura por software. | Check the M.2 slot, lane sharing in the motherboard manual, and the heatsink; do not force a generation or width in software. |
| `diagnostic.f36.nvme.title` | Link PCIe do NVMe reduzido | Reduced NVMe PCIe link |
| `diagnostic.f36.page-faults.advice` | Feche consumidores de memória e observe a série durante o jogo; não desligue o arquivo de paginação. | Close memory consumers and watch the series during the game; never disable the paging file. |
| `diagnostic.f36.page-faults.title` | Muitos page faults durante a leitura | High page faults |
| `diagnostic.f36.ram-rank.advice` | Confirme no manual e no part number se os módulos são compatíveis; não misture kits sem validar estabilidade. | Confirm compatibility in the manual and part numbers; do not mix kits without stability testing. |
| `diagnostic.f36.ram-rank.title` | Módulos de RAM com ranks mistos | Mixed RAM module ranks |
| `diagnostic.f36.restart.advice` | Salve o trabalho e reinicie pelo Windows para concluir a operação pendente. | Save your work and restart Windows to finish the pending operation. |
| `diagnostic.f36.restart.title` | Reinicialização pendente | Restart pending |
| `diagnostic.f36.storage-driver.advice` | Atualize o chipset/controlador apenas pelo fabricante da placa-mãe ou do notebook e crie backup antes de qualquer alteração. | Update the chipset/controller only from the motherboard or laptop vendor and back up before any change. |
| `diagnostic.f36.storage-driver.title` | Driver do controlador de armazenamento não identificado | Storage controller driver not identified |
| `diagnostic.f36.updates.advice` | Abra o Windows Update, confira a origem e reinicie quando for conveniente; não bloqueie atualizações de segurança. | Open Windows Update, verify the source, and restart when convenient; do not block security updates. |
| `diagnostic.f36.updates.title` | Atualizações do Windows pendentes | Windows updates pending |
| `diagnostic.f36.vram.advice` | Reduza texturas ou feche consumidores de GPU; o orçamento é dinâmico e não deve ser forçado. | Lower textures or close GPU consumers; the budget is dynamic and must not be forced. |
| `diagnostic.f36.vram.title` | VRAM acima do orçamento | VRAM over budget |
| `diagnostic.mitigationsAdvice` | Revise o item no Modo Reparar para restaurar a proteção padrão do Windows. Reinicie o PC depois de aplicar o reparo. | Review this item in Repair Mode to restore the Windows default protections. Restart the PC after applying the repair. |
| `diagnostic.mitigationsDetail` | A configuração do Windows desativa mitigações contra Spectre v2 ou Meltdown. Essas proteções ajudam a impedir que um programa leia dados de outros processos explorando falhas do processador. | The Windows configuration disables mitigations for Spectre v2 or Meltdown. These protections help prevent a program from reading data from other processes by exploiting processor flaws. |
| `diagnostic.mitigationsTitle` | Proteções do processador desligadas | Processor protections are disabled |
| `diagnosticHtml.findings` | {0} problema(s) encontrado(s) | {0} problem(s) found |
| `diagnosticHtml.none` | Nenhum problema encontrado. | No problems found. |
| `diagnosticHtml.privacy` | Autocontido: sem scripts, sem internet e sem nome, e-mail, IP ou nome do PC. | Self-contained: no scripts, no internet and no name, e-mail, IP or PC name. |
| `diagnosticHtml.score` | Nota de saúde | Health score |
| `diagnosticHtml.title` | Diagnóstico do PC | PC diagnostic |
| `doctor.adlx` | ADLX | ADLX |
| `doctor.admin` | Administrador | Administrator |
| `doctor.adminNo` | Processo sem elevação. | Non-elevated process. |
| `doctor.adminYes` | Processo elevado. | Elevated process. |
| `doctor.antivirus` | Antivírus de terceiros | Third-party antivirus |
| `doctor.architecture` | Arquitetura | Architecture |
| `doctor.arm64` | {0} (experimental: NVIDIA NVML/NVAPI, ADLX e IGCL ficam indisponíveis) | {0} (experimental: NVIDIA NVML/NVAPI, ADLX and IGCL are unavailable) |
| `doctor.check` | Verificação | Check |
| `doctor.disk` | Unidade {0} | Drive {0} |
| `doctor.diskDetail` | {0:N1} GiB livres | {0:N1} GiB free |
| `doctor.domain` | Domínio do Windows | Windows domain |
| `doctor.found` | Detectado. | Detected. |
| `doctor.green` | OK | OK |
| `doctor.loaded` | Biblioteca carregada. | Library loaded. |
| `doctor.mdm` | Gerenciamento MDM | MDM enrollment |
| `doctor.memoryLists` | Listas de memória (standby) | Memory lists (standby) |
| `doctor.memoryListsDetail` | Livre {0:N0} MiB · Standby {1:N0} MiB | Free {0:N0} MiB · Standby {1:N0} MiB |
| `doctor.none` | Nenhum detectado. | None detected. |
| `doctor.noRows` | A consulta retornou sem registros. | The query returned no rows. |
| `doctor.notApplicable` | Nenhuma GPU deste fabricante detectada. | No GPU from this vendor detected. |
| `doctor.noThirdPartyAntivirus` | Nenhum antivírus de terceiros (o Microsoft Defender não entra nesta lista). | No third-party antivirus (Microsoft Defender is not listed here). |
| `doctor.nvapi` | NVAPI | NVAPI |
| `doctor.nvml` | NVML | NVML |
| `doctor.optimizers` | Outros otimizadores | Other optimizers |
| `doctor.perfMemoryUnused` | Não é usada pelo app; os contadores de desempenho podem estar lentos ou corrompidos. Se preciso, consulte lodctr /R ou winmgmt /resyncperf. | The app does not use this query; performance counters may be slow or corrupted. If needed, look up lodctr /R or winmgmt /resyncperf. |
| `doctor.presentmon` | PresentMon | PresentMon |
| `doctor.presentmonInvalid` | SHA256 diferente do esperado. | SHA256 did not match. |
| `doctor.presentmonMissing` | Binário do pacote ausente. | Bundled binary is missing. |
| `doctor.presentmonValid` | SHA256 confere com o binário do pacote. | SHA256 matches the bundled binary. |
| `doctor.red` | FALHA | FAILED |
| `doctor.responded` | respondeu | responded |
| `doctor.result` | Resultado | Result |
| `doctor.status` | Estado | Status |
| `doctor.title` | Autodiagnóstico do NOVAIS boost | NOVAIS boost self-check |
| `doctor.unavailable` | Indisponível. | Unavailable. |
| `doctor.windows` | Windows | Windows |
| `doctor.windowsDetail` | {0} · versão {1} · edição {2} · build {3} | {0} · release {1} · edition {2} · build {3} |
| `doctor.wmiDetail` | {0} ms · {1} | {0} ms · {1} |
| `doctor.yellow` | ATENÇÃO | WARNING |
| `driverHint.acpi` | BIOS e energia: compare tomada e bateria e confira as notas do firmware da placa | BIOS and power: compare AC and battery and check the board firmware release notes |
| `driverHint.amdkmdag` | driver de vídeo AMD: veja a nota de versão para travadas e timeouts desta GPU | AMD graphics driver: check the release notes for stutter and timeouts on this GPU |
| `driverHint.amdppm` | energia do processador AMD: confira o pacote de chipset e compare o plano Equilibrado | AMD CPU power: check the chipset package and compare the Balanced plan |
| `driverHint.atikmdag` | driver de vídeo AMD antigo: confirme a última versão para a série legada | legacy AMD graphics driver: confirm the last supported version for this series |
| `driverHint.dxgkrnl` | núcleo gráfico DirectX: compare a mesma captura com um overlay por vez | DirectX graphics kernel: compare the same capture with one overlay at a time |
| `driverHint.dxgmms2` | gerência de memória gráfica: confira pressão de VRAM na mesma cena | graphics memory management: check VRAM pressure in the same scene |
| `driverHint.e1d` | Ethernet Intel: compare outro cabo ou porta com a mesma carga | Intel Ethernet: compare another cable or port under the same load |
| `driverHint.e2f` | Ethernet Intel de 2,5 Gb/s: confira erros de link e o driver OEM | Intel 2.5 Gb/s Ethernet: check link errors and the OEM driver |
| `driverHint.fltmgr` | filtros de arquivos: correlacione a E/S com os filtros em execução sem mudar a proteção do PC | file system filters: correlate I/O with loaded filters while keeping PC protections in place |
| `driverHint.hdaudbus` | barramento HD Audio: compare a saída da placa-mãe com a saída HDMI | HD Audio bus: compare the motherboard output with HDMI output |
| `driverHint.iastor` | Intel RST: use a versão do fabricante do PC para o controlador e o modo de armazenamento atuais | Intel RST: use the PC vendor's version for the current controller and storage mode |
| `driverHint.igdkmd` | driver de vídeo Intel: compare a versão recomendada pelo fabricante do PC | Intel graphics driver: compare the version recommended by the PC vendor |
| `driverHint.intelppm` | energia do processador Intel: compare o plano Equilibrado e os limites térmicos | Intel CPU power: compare the Balanced plan and thermal limits |
| `driverHint.killer` | rede Killer: compare a mesma carga com a priorização opcional desativada pelo próprio painel | Killer networking: compare the same load with optional prioritization off in its own panel |
| `driverHint.ndis` | rede: compare o adaptador em cabo e Wi-Fi e revise os filtros de rede | networking: compare Ethernet and Wi-Fi and review network filters |
| `driverHint.netio` | pilha de rede: compare o mesmo fluxo e confira filtros pelo Gerenciador de Dispositivos | network stack: compare the same traffic and check its filters in Device Manager |
| `driverHint.netwlv` | Wi-Fi Intel legado: confira o pacote que ainda lista o modelo do adaptador | legacy Intel Wi-Fi: check the package that still lists the adapter model |
| `driverHint.netwtw` | Wi-Fi Intel: anote o modelo e compare o driver OEM com o indicado pela Intel | Intel Wi-Fi: record the adapter model and compare the OEM and Intel drivers |
| `driverHint.ntoskrnl` | kernel do Windows: use a pilha ETW para procurar o driver que acionou o trabalho | Windows kernel: use the ETW stack to identify the driver that triggered the work |
| `driverHint.nvlddmkm` | driver de vídeo NVIDIA: compare uma instalação limpa oficial com a versão atual | NVIDIA graphics driver: compare an official clean install with the current version |
| `driverHint.portcls` | driver de áudio: compare a mesma carga com os realces de áudio opcionais desmarcados | audio driver: compare the same load with optional audio enhancements unchecked |
| `driverHint.rt640x64` | Ethernet Realtek: confira a versão indicada para o controlador da placa-mãe | Realtek Ethernet: check the version recommended for the board controller |
| `driverHint.rtwlan` | Wi-Fi Realtek: compare a rota por cabo antes de atribuir o pico ao driver | Realtek Wi-Fi: compare the wired route before attributing the spike to the driver |
| `driverHint.storahci` | disco SATA: confira erros de conexão e a versão do chipset deixando o modo SATA atual | SATA storage: check connection errors and the chipset version while keeping the current SATA mode |
| `driverHint.stornvme` | SSD NVMe: compare a latência do dispositivo e confira o firmware do modelo | NVMe SSD: compare device latency and check the model firmware |
| `driverHint.storport` | disco: confira o miniport, a fila de E/S e a versão de firmware do SSD | storage: check the miniport, I/O queue, and SSD firmware version |
| `driverHint.tcpip` | pilha TCP/IP: repita a medição com a sessão de VPN desconectada, quando permitido | TCP/IP stack: repeat the measurement with the VPN session disconnected when allowed |
| `driverHint.usbhub3` | hub USB: compare a conexão direta com a conexão através do hub | USB hub: compare a direct connection with the connection through the hub |
| `driverHint.usbport` | controlador USB legado: teste um periférico por vez em outra porta | legacy USB controller: test one peripheral at a time on a different port |
| `driverHint.usbxhci` | controlador USB xHCI: compare uma porta ligada a outro controlador | USB xHCI controller: compare a port attached to a different controller |
| `driverHint.wdf01000` | framework de drivers: correlacione a pilha do evento antes de atribuir a latência a um periférico | driver framework: correlate the event stack before attributing latency to a device |
| `drivers.guide.checkModel` | Confirme a versão compatível com este modelo e sistema no site do fabricante. | Confirm the compatible version for this model and system on the vendor page. |
| `drivers.guide.cleanInstall` | Guia de instalação limpa manual: {0} | Manual clean install guide: {0} |
| `drivers.guide.download` | Seleção oficial de drivers: {0} | Official driver selection: {0} |
| `drivers.guide.installed` | {0} · Driver instalado {1} (Win32_VideoController) | {0} · Installed driver {1} (Win32_VideoController) |
| `drivers.guide.newer` | Posterior à referência {0} ({1:d}) | Later than reference {0} ({1:d}) |
| `drivers.guide.older` | Anterior à referência {0} ({1:d}) | Earlier than reference {0} ({1:d}) |
| `drivers.guide.same` | Igual à referência {0} ({1:d}) | Matches reference {0} ({1:d}) |
| `drivers.guide.unknown` | indisponível | unavailable |
| `drivers.hintSource` | Fonte da orientação para {0}: {1} | Guidance source for {0}: {1} |
| `explain.antiCheat` | pode conflitar com {0} | may conflict with {0} |
| `explain.anyPc` | qualquer PC com Windows 10 ou 11 | any PC with Windows 10 or 11 |
| `explain.didYouMean` | Você quis dizer: {0}? | Did you mean: {0}? |
| `explain.evidence.bridge` | lida de uma ferramenta que você já usa (HWiNFO ou LibreHardwareMonitor) | read from a tool you already run (HWiNFO or LibreHardwareMonitor) |
| `explain.evidence.declared` | ainda sem fonte segura | no safe source yet |
| `explain.evidence.documented` | documentada: descrita na documentação oficial, sem medição própria do NOVAIS boost | documented: described in official documentation, without NOVAIS boost's own measurement |
| `explain.evidence.experimental` | experimental: fora dos níveis, só em ajustes individuais | experimental: kept out of the levels, individual tweaks only |
| `explain.evidence.measured` | medida: comprovada em teste A/B | measured: proven in an A/B test |
| `explain.evidence.native` | o app mede sozinho | the app measures it itself |
| `explain.field.category` | Categoria | Category |
| `explain.field.collector` | Medida por | Measured by |
| `explain.field.compat` | Compatível com | Works on |
| `explain.field.evidence` | Evidência | Evidence |
| `explain.field.kind` | Tipo | Type |
| `explain.field.local` | Neste PC | On this PC |
| `explain.field.reads` | Lê de | Reads from |
| `explain.field.reason` | Por que não é medida | Why it is not measured |
| `explain.field.reboot` | Pede reinício | Needs a restart |
| `explain.field.risk` | Risco | Risk |
| `explain.field.source` | Fonte oficial | Official source |
| `explain.field.touches` | Mexe em | Changes |
| `explain.field.undo` | Como desfazer | How to undo |
| `explain.field.unit` | Unidade | Unit |
| `explain.field.what` | O que faz | What it does |
| `explain.field.whenEmpty` | Quando fica sem leitura | When it has no reading |
| `explain.hw.desktop` | só desktop | desktop only |
| `explain.hw.gpu-amd` | GPU AMD | AMD GPU |
| `explain.hw.gpu-hags` | GPU com agendamento por hardware (HAGS) | GPU with hardware scheduling (HAGS) |
| `explain.hw.gpu-nvidia` | GPU NVIDIA | NVIDIA GPU |
| `explain.hw.laptop-ac-only` | notebook só na tomada | laptop on AC power only |
| `explain.hw.not-dual-ccd-x3d` | fora Ryzen X3D de 2 CCDs | except dual-CCD Ryzen X3D |
| `explain.hw.not-home` | não funciona no Windows Home | not on Windows Home |
| `explain.hw.ram-32gb` | 32 GB de RAM ou mais | 32 GB of RAM or more |
| `explain.kind.metric` | Métrica | Metric |
| `explain.kind.repair` | Reparo | Repair |
| `explain.kind.tweak` | Ajuste | Tweak |
| `explain.listTitle` | Use --explicar <id> com um destes ids: | Use --explicar <id> with one of these ids: |
| `explain.localResult` | {0}: FPS médio {1:+0.0;-0.0;0.0}%, 1% low {2:+0.0;-0.0;0.0}% em {3} ({4}) | {0}: average FPS {1:+0.0;-0.0;0.0}%, 1% low {2:+0.0;-0.0;0.0}% in {3} ({4}) |
| `explain.metricWhat` | Métrica de {0}: {1}, em {2}. | {0} metric: {1}, in {2}. |
| `explain.no` | não | no |
| `explain.noSource` | Este ajuste ainda não tem fonte oficial registrada no catálogo. | This tweak has no official source registered in the catalog yet. |
| `explain.osBuild` | {0} (build {1} ou mais nova) | {0} (build {1} or newer) |
| `explain.reversal.metric` | Não altera nada: é só leitura. | Changes nothing: read-only. |
| `explain.reversal.repair` | Menu Reverter tudo ou --reverter-tudo --confirmar. O reparo também faz backup: dá para voltar ao valor que estava antes dele. | Undo everything menu or --reverter-tudo --confirmar. The repair also makes a backup: you can go back to the value it had before. |
| `explain.reversal.tweak` | Menu Reverter tudo ou --reverter-tudo --confirmar. O backup feito antes de aplicar guarda o valor anterior de cada item acima e o restaura. | Undo everything menu or --reverter-tudo --confirmar. The backup made before applying keeps the previous value of each item above and restores it. |
| `explain.unknown` | Não existe ajuste, reparo ou métrica com o id "{0}". | There is no tweak, repair or metric with the id "{0}". |
| `explain.yes` | sim | yes |
| `f41.fastStartupDescription` | Desativa a Inicialização Rápida para que o desligamento não hiberne a sessão do kernel. A inicialização seguinte pode demorar mais. | Disables Fast Startup so shutdown does not hibernate the kernel session. The next startup may take longer. |
| `f41.gameModeDescription` | Ativa o Modo de Jogo do Windows para a conta atual. | Enables Windows Game Mode for the current account. |
| `f41.memoryCompressionDescription` | Experimento individual: desativa a compressão de memória. A Microsoft documenta o controle, mas o efeito de desempenho não foi comprovado. Exige SysMain ligado para aplicar. | Individual experiment: disables memory compression. Microsoft documents this control, but its performance effect has not been proven. Requires SysMain to be running. |
| `f41.mpoDescription` | Experimento individual para investigar piscadas ou travadas em janelas de vídeo: usa um valor de registro sem documentação oficial. Não há ganho de desempenho comprovado e a chave pode não ter efeito em versões recentes do Windows 11. | Individual experiment for investigating flicker or stutter in video windows: uses a registry value with no official documentation. No performance gain has been proven, and the key may have no effect on recent Windows 11 versions. |
| `f41.nvidiaPowerDescription` | Experimento individual. A documentação NVIDIA descreve a opção do Painel, mas não confirma o ID numérico gravado pelo NOVAIS boost. O efeito e qualquer ganho não foram comprovados. | Individual experiment. NVIDIA documentation describes the Control Panel option but does not confirm the numeric ID NOVAIS boost writes. Its effect and any performance gain are unproven. |
| `f41.nvidiaTextureDescription` | Experimento individual. A documentação NVIDIA descreve os modos de filtragem, mas não confirma o ID numérico gravado pelo NOVAIS boost. Pode mudar a imagem; ganho não comprovado. | Individual experiment. NVIDIA documentation describes texture filtering modes but does not confirm the numeric ID NOVAIS boost writes. It may change image quality; any performance gain is unproven. |
| `f41.prioritySeparationDescription` | Experimento individual: o valor Win32PrioritySeparation 0x26 não foi confirmado em documentação oficial. O efeito e qualquer ganho de desempenho são desconhecidos. | Individual experiment: the Win32PrioritySeparation value 0x26 is not confirmed by official documentation. Its effect and any performance gain are unknown. |
| `f41.searchIndexDescription` | Desativa o índice do Windows Search. A Microsoft recomenda manter o serviço WSearch em execução e com inicialização automática atrasada; use apenas se aceitar perder resultados indexados. | Disables the Windows Search index. Microsoft recommends keeping the WSearch service running with Automatic (Delayed Start); use this only if you accept losing indexed results. |
| `f41.sysmainDescription` | Desativa o SysMain. A documentação da Microsoft diz que o serviço mantém e melhora o desempenho, sem recomendar desativá-lo; o impacto neste PC não foi medido. | Disables SysMain. Microsoft documentation says the service maintains and improves performance and does not recommend disabling it; the impact on this PC has not been measured. |
| `f41.telemetryServicesRisk` | Médio. DiagTrack deixa de executar diagnósticos que dependem dele; dmwappushservice é necessário para sincronização MDM/Intune em PCs gerenciados. | Medium. DiagTrack diagnostics that depend on the service stop; dmwappushservice is required for MDM/Intune sync on managed PCs. |
| `f41.telemetryTasksDescription` | Experimento individual: desativa seis tarefas agendadas associadas a compatibilidade, diagnóstico e telemetria. Não há ganho de desempenho comprovado; essas tarefas podem ajudar no diagnóstico e na preparação de atualizações. | Individual experiment: disables six scheduled tasks related to compatibility, diagnostics, and telemetry. No performance gain is proven; these tasks may help with diagnostics and update readiness. |
| `f41.unusedServicesDescription` | Experimento individual baseado em orientação específica de Windows IoT; não há recomendação equivalente confirmada para Windows de consumidor. Desativa Fax, Mapas offline e Modo de demonstração de loja. | Individual experiment based on guidance specific to Windows IoT; no equivalent recommendation has been confirmed for consumer Windows. Disables Fax, offline maps, and retail demo activity. |
| `f41.unusedServicesRisk` | Médio. Fax, gerenciamento de mapas offline e atividade de demonstração de loja deixam de funcionar. | Medium. Fax, offline maps management, and retail demo activity stop working. |
| `f41.xboxServicesDescription` | Coloca os serviços Xbox de login, jogos salvos, rede e controles em Manual, o padrão documentado para inicialização sob demanda. A Xbox Game Bar não é removida. | Sets the Xbox sign-in, game save, networking, and accessory services to Manual, the documented on-demand startup setting. Xbox Game Bar is not removed. |
| `formFactor.auto` | Automático | Automatic |
| `formFactor.desktop` | Desktop | Desktop |
| `formFactor.desktopBlocked` | requer desktop: o tipo de PC não foi identificado | requires a desktop: the PC type could not be identified |
| `formFactor.label` | Tipo de PC | PC type |
| `formFactor.laptop` | Notebook | Laptop |
| `formFactor.overrideIgnored` | O tipo Desktop configurado foi ignorado porque o computador foi identificado como notebook. | The Desktop setting was ignored because the computer was identified as a laptop. |
| `formFactor.unknown` | não identificado | unidentified |
| `frames.droppedAdvice` | Sem V-Sync, isso é esperado acima da taxa do monitor. Com V-Sync ou VRR, confira o limite de FPS e o modo de apresentação (tela cheia exclusiva ou Independent Flip). | Without V-Sync this is expected above the monitor refresh rate. With V-Sync or VRR, check the FPS cap and the present mode (exclusive fullscreen or Independent Flip). |
| `frames.droppedDetail` | {0} quadro(s) foram renderizados e descartados antes de aparecer. | {0} frame(s) were rendered and discarded before being shown. |
| `frames.droppedTitle` | {0:0.#}% dos quadros não chegaram à tela | {0:0.#}% of the frames never reached the screen |
| `frames.insights` |   desvio {0:0.00} ms · CV {1:0.0}% · pacing {2:0.00} ms · perdidos {3} · fila {4} |   std dev {0:0.00} ms · CV {1:0.0}% · pacing {2:0.00} ms · dropped {3} · queue {4} |
| `frames.latency` |   latência: jogo {0:0.0} → fila {1:0.0} → GPU {2:0.0} → tela {3:0.0} = {4:0.0} ms |   latency: game {0:0.0} → queue {1:0.0} → GPU {2:0.0} → display {3:0.0} = {4:0.0} ms |
| `frames.pacingAdvice` | Um limite de FPS estável (no jogo ou no driver) costuma deixar o ritmo mais regular. | A steady FPS cap (in the game or in the driver) usually makes pacing more even. |
| `frames.pacingDetail` | A variação entre quadros chega a {0:0}% do tempo de quadro típico, o que aparece como movimento menos suave. | Frame-to-frame variation reaches {0:0}% of the typical frame time, which shows as less smooth motion. |
| `frames.pacingTitle` | Ritmo de quadros irregular ({0:0.0} ms) | Uneven frame pacing ({0:0.0} ms) |
| `frames.queueAdvice` | Ative o Reflex ou o Anti-Lag no jogo, ou limite o FPS um pouco abaixo do máximo para a GPU não ficar 100% ocupada. | Turn on Reflex or Anti-Lag in the game, or cap FPS slightly below the maximum so the GPU is not 100% busy. |
| `frames.queueDetail` | Cada quadro espera em média {0:0.0} ms entre o início na CPU e o início na GPU. Fila funda soma latência de entrada. | Each frame waits {0:0.0} ms on average between starting on the CPU and starting on the GPU. A deep queue adds input latency. |
| `frames.queueTitle` | Fila de render alta: {0:0.0} quadros esperando a GPU | Deep render queue: {0:0.0} frames waiting for the GPU |
| `guardian.powerAc` | Tomada conectada: perfil de jogo retomado. | AC connected: game profile resumed. |
| `guardian.powerBattery` | Tomada removida: plano de jogo restaurado e EcoQoS econômico aplicado. | AC disconnected: game plan restored and economical EcoQoS applied. |
| `guardian.powerUnknown` | Fonte de energia não confirmada: o perfil de jogo não foi alterado. | Power source could not be confirmed: the game profile was not changed. |
| `gui.analyzing` | Analisando o PC... | Analyzing the PC... |
| `gui.applied` | {0} ajuste(s) aplicados, {1} falharam (e foram desfeitos). | {0} tweak(s) applied, {1} failed (and were rolled back). |
| `gui.apply` | 4 · Aplicar | 4 · Apply |
| `gui.changes` | Alterações que serão feitas (simulação, nada foi alterado ainda): | Changes that will be made (simulation, nothing changed yet): |
| `gui.confirmApply` | Criar ponto de restauração, fazer backup e aplicar? | Create a restore point, back up and apply? |
| `gui.diagnose` | 1 · Diagnosticar | 1 · Diagnose |
| `gui.diagnoseFirst` | Faça o diagnóstico primeiro. | Run the diagnosis first. |
| `gui.error` | Erro: {0} | Error: {0} |
| `gui.experimental` | experimental · efeito não comprovado | experimental · effect not proven |
| `gui.findings` | {0} ponto(s) de atenção | {0} issue(s) found |
| `gui.guided` | Começar guiado | Start guided |
| `gui.guidedHint` | {0} ajuste(s) recomendado(s). Revise acima e clique em Aplicar; depois, em Provar. | {0} recommended tweak(s). Review above and click Apply; then click Prove. |
| `gui.level` | nível {0} | level {0} |
| `gui.loadingTweaks` | Simulando os ajustes recomendados... | Simulating the recommended tweaks... |
| `gui.needsAdmin` | Aplicar precisa de administrador. Reabrir como administrador? | Applying needs administrator rights. Reopen as administrator? |
| `gui.no` | Não | No |
| `gui.noFindings` | Nenhum problema encontrado. | No problems found. |
| `gui.nothingToDo` | Nada a fazer: os ajustes recomendados já estão aplicados. | Nothing to do: the recommended tweaks are already applied. |
| `gui.openTerminal` | Abrir o terminal | Open the terminal |
| `gui.prove` | 5 · Provar | 5 · Prove |
| `gui.proveHint` | Provar ajustes mede antes × depois com estatística. Abre no terminal. | Prove tweaks measures before × after with statistics. Opens in the terminal. |
| `gui.reboot` | Reinicie o PC para concluir os ajustes que precisam de reinício. | Restart the PC to finish the tweaks that need a restart. |
| `gui.recommended` | 2 · Recomendado para o seu PC | 2 · Recommended for your PC |
| `gui.revertAll` | Reverter tudo | Revert everything |
| `gui.reverted` | Reversão concluída. Reinicie o PC. | Revert finished. Restart the PC. |
| `gui.review` | 3 · Revisar | 3 · Review |
| `gui.score` | Nota de saúde: {0}/100 | Health score: {0}/100 |
| `gui.screen.explain` | Explicar | Explain |
| `gui.screen.input` | Entrada | Input |
| `gui.screen.metrics` | Métricas | Metrics |
| `gui.screen.terminalOnly` | "{0}" pede um teste em andamento ou respostas digitadas, por isso abre no aplicativo de terminal. | "{0}" needs a running test or typed answers, so it opens in the terminal app. |
| `gui.selected` | {0} ajuste(s) selecionado(s) | {0} tweak(s) selected |
| `gui.subtitle` | Mais FPS · Menos latência · Otimizador para Windows 11 | More FPS · Less latency · Windows 11 optimizer |
| `gui.title` | NOVAIS boost | NOVAIS boost |
| `gui.yes` | Sim | Yes |
| `guided.alreadyApplied` | {0} ajuste(s) já estavam aplicados. | {0} tweak(s) were already applied. |
| `guided.applyAsk` | Aplicar os {0} ajustes do plano recomendado, com ponto de restauração e backup? | Apply the {0} tweaks of the recommended plan, with a restore point and backup? |
| `guided.automatic` | automático | automatic |
| `guided.decision` | você decide | you decide |
| `guided.done` | Pronto. Para desfazer tudo: menu Backups ou --reverter-tudo --confirmar. Para repetir este assistente: --assistente. | Done. To undo everything: Backups menu or --reverter-tudo --confirmar. To repeat this assistant: --assistente. |
| `guided.intro` | Vou te levar do diagnóstico até a prova do resultado. Você decide só {0} coisas; o resto é mostrado na tela. | I will take you from the diagnosis to proof of the result. You decide only {0} things; the rest is shown on screen. |
| `guided.nothingToDo` | Nada a fazer: o plano recomendado já está aplicado. | Nothing to do: the recommended plan is already applied. |
| `guided.proveAsk` | Provar agora com um teste antes × depois? (leva alguns minutos) | Prove it now with a before × after test? (takes a few minutes) |
| `guided.proveLater` | Sem problema. Para provar depois: menu Benchmark > Provar ajustes. | No problem. To prove it later: Benchmark menu > Prove tweaks. |
| `guided.step.apply` | Aplicar com ponto de restauração e backup | Apply with a restore point and backup |
| `guided.step.diagnosis` | Diagnóstico do seu PC | Diagnosis of your PC |
| `guided.step.prove` | Provar o resultado com um teste antes × depois | Prove the result with a before × after test |
| `guided.step.recommendation` | Plano recomendado (nível seguro, vale para qualquer PC) | Recommended plan (safe level, fits any PC) |
| `guided.step.review` | Revisar o que vai mudar, item por item | Review what will change, item by item |
| `guided.step.terms` | Aceitar o termo de uso | Accept the terms of use |
| `guided.title` | Primeiro uso guiado | Guided first run |
| `guides.apex` | Compare Reflex e as opções de vídeo no Campo de Treinamento. Ajuste a meta de FPS para uma taxa que o PC consiga manter. | Compare Reflex and video settings in the Firing Range. Set an FPS target your PC can sustain. |
| `guides.cod` | Beta para Black Ops 7. Confirme o título no launcher, aguarde a compilação de shaders e compare o limite e a qualidade no benchmark quando disponível. | Black Ops 7 beta guide. Confirm the title in the launcher, wait for shaders to finish compiling, and compare caps and quality in the benchmark when available. |
| `guides.cs2` | Em Vídeo > Vídeo avançado, ajuste Reflex em uma GPU compatível. Compare o 1% low e a latência no mesmo trecho de uma demo. | Under Video > Advanced Video, set Reflex on a supported GPU. Compare 1% low and latency in the same demo segment. |
| `guides.dota2` | Compare as opções do menu Vídeo no mesmo replay. Registre a versão, a API e a qualidade escolhida. | Compare Video settings in the same replay. Record the game version, API, and quality setting. |
| `guides.fortnite` | Em Vídeo, ajuste o limite de FPS. Compare o modo Desempenho com o modo de renderização atual usando o mesmo replay. | Set the frame cap under Video. Compare Performance Mode with your current rendering mode using the same replay. |
| `guides.lol` | Reduza efeitos e sombras no menu Vídeo conforme o guia da Riot e compare o 1% low no mesmo replay. | Lower effects and shadows in the Video menu as described by Riot and compare 1% low in the same replay. |
| `guides.marvel-rivals` | Compare as opções de otimização e qualidade disponíveis no menu do jogo com a mesma cena de treino. | Compare the optimization and quality options in the game menu using the same practice scene. |
| `guides.overwatch` | Escolha a API e o limite de FPS em Vídeo. Compare as opções disponíveis no Campo de Treinamento após reiniciar o jogo, se necessário. | Choose the graphics API and FPS cap under Video. Compare the available options in the Practice Range after restarting the game if needed. |
| `guides.presetUnavailable` | Presets de arquivo exigem uma versão do jogo verificada no laboratório. Use o guia para a versão atual. | File presets need a game version verified in the lab. Follow the guide for your current version. |
| `guides.pubg` | Use o menu Gráficos para os controles disponíveis na sua versão. Compare com a mesma câmera e trecho de replay. | Use the Graphics menu controls available in your version. Compare the same camera and replay segment. |
| `guides.r6` | Compare o limite do menu de vídeo e a qualidade gráfica no benchmark do jogo. Registre a edição e a API de renderização. | Compare the Video menu frame cap and graphics quality in the game benchmark. Record the edition and rendering API. |
| `guides.rocket-league` | Abra Configurações > Vídeo > Quadros por segundo e compare a taxa selecionada durante o mesmo replay. | Open Settings > Video > Frames Per Second and compare the chosen rate during the same replay. |
| `guides.source` | Fonte: {0} | Source: {0} |
| `guides.valorant` | Em Vídeo > Qualidade de gráficos, compare a renderização multithread quando a opção aparecer. Use o mesmo treino para comparar FPS e latência. | Under Video > Graphics Quality, compare multithreaded rendering when the option is available. Use the same practice drill to compare FPS and latency. |
| `hardware.safeOnly` | CPU ou GPU sem identificação no catálogo. A otimização fica no nível 1. Se quiser ajudar a incluir o perfil, gere um relatório com --doctor --json, revise o conteúdo e compartilhe com o suporte. | The CPU or GPU could not be identified in the catalog. Optimization is limited to level 1. To help add a profile, run --doctor --json, review the report, and share it with support. |
| `hardwareCard.title` | Este PC | This PC |
| `hardwareCard.unavailable` | Indisponível | Unavailable |
| `history.added` | Novo · {0} | New · {0} |
| `history.changed` | Alterado · {0} ({1}) → {2} ({3}) | Changed · {0} ({1}) → {2} ({3}) |
| `history.removed` | Resolvido · {0} | Resolved · {0} |
| `history.saved` | Histórico de diagnóstico atualizado. | Diagnostic history updated. |
| `history.summary` | Desde o último diagnóstico · nota {0} → {1} ({2:+0;-0;0}) | Since the last diagnostic · score {0} → {1} ({2:+0;-0;0}) |
| `history.unavailable` | Não foi possível atualizar o histórico do diagnóstico. {0} | Could not update diagnostic history. {0} |
| `input.accelAdvice` | Em jogo competitivo, desligue Aprimorar precisão do ponteiro (ajuste "Desligar a aceleração do mouse"). | For competitive play, turn off Enhance pointer precision (the "Turn off mouse acceleration" tweak). |
| `input.accelDetail` | O Windows aplica uma curva de aceleração (MouseSpeed {0}): a mesma mão move o cursor distâncias diferentes. | Windows applies an acceleration curve (MouseSpeed {0}): the same hand movement moves the cursor different distances. |
| `input.accelOff` | Aprimorar precisão do ponteiro (aceleração): desligado | Enhance pointer precision (acceleration): off |
| `input.accelOn` | Aprimorar precisão do ponteiro (aceleração): LIGADO | Enhance pointer precision (acceleration): ON |
| `input.accelTitle` | Aceleração do mouse ligada | Mouse acceleration is on |
| `input.accelUnknown` | Não foi possível ler a aceleração do mouse. | Could not read the mouse acceleration. |
| `input.device` | Dispositivo USB | USB device |
| `input.healthy` | Nada fora do esperado na entrada. | Nothing unusual on the input side. |
| `input.interval` | Consulta pedida (bInterval) | Requested polling (bInterval) |
| `input.intervalHint` | Lido do descritor USB pelo hub, sem driver. É o ritmo em que o Windows consulta o aparelho; o teste abaixo mede o que o mouse realmente entrega. | Read from the USB descriptor through the hub, without a driver. It is how often Windows polls the device; the test below measures what the mouse actually delivers. |
| `input.measuredAdvice` | Troque de porta USB, tire hubs e extensões e confira o modo de economia de energia USB. | Change USB port, remove hubs and extensions and check the USB power saving mode. |
| `input.measuredDetail` | O Windows recebeu menos relatos do que o mouse anuncia. | Windows received fewer reports than the mouse announces. |
| `input.measuredTitle` | O mouse entrega {0:0} Hz mas pede {1:0} Hz | The mouse delivers {0:0} Hz but asks for {1:0} Hz |
| `input.noUsb` | Nenhum teclado ou mouse USB foi lido pelo hub (Bluetooth, receptor ou PC sem USB). | No USB keyboard or mouse was read from the hub (Bluetooth, receiver or no USB). |
| `input.pollingAdvice` | Suba a taxa de polling no software do mouse (500 ou 1000 Hz) e use a porta USB direta da placa-mãe. | Raise the polling rate in the mouse software (500 or 1000 Hz) and use a USB port directly on the motherboard. |
| `input.pollingDetail` | Cada relato do mouse chega com até {0:0.#} ms de atraso. | Each mouse report arrives up to {0:0.#} ms late. |
| `input.pollingTitle` | {0} pede só {1:0} Hz | {0} asks for only {1:0} Hz |
| `input.sharedAdvice` | Ligue o mouse em outra porta, de preferência de um controlador diferente (portas da traseira costumam ter mais de um). | Plug the mouse into another port, preferably on a different controller (rear ports often have more than one). |
| `input.sharedDetail` | Controlador: {0}. Câmeras e capturas disputam a banda e as interrupções. | Controller: {0}. Cameras and capture cards compete for bandwidth and interrupts. |
| `input.sharedTitle` | Mouse ou teclado no mesmo controlador USB que {0} | Mouse or keyboard on the same USB controller as {0} |
| `input.speed` | Velocidade | Speed |
| `input.title` | Entrada: teclado e mouse | Input: keyboard and mouse |
| `kernel.scheduling` | Agendamento: uma thread pronta espera {0:0} µs (mediana) e {1:0} µs (p99) para rodar · {2:N0} trocas de núcleo por segundo. | Scheduling: a ready thread waits {0:0} µs (median) and {1:0} µs (p99) to run · {2:N0} core changes per second. |
| `kernel.usb` | Controlador USB ({0}): DPC/ISR mais longa de {1:0} µs. | USB controller ({0}): longest DPC/ISR of {1:0} µs. |
| `lab.badRounds` | Use --rodadas com um número de 3 a 5. | Use --rodadas with a number from 3 to 5. |
| `lab.blocked` | Execução real e promoção para measured aguardam P-01 (VM) e P-03 (hardware). Nenhum ajuste foi aplicado. | Real execution and measured promotion await P-01 (VM) and P-03 (hardware). No tweak was applied. |
| `lab.missingGroup` | Informe --grupo com o grupo de ajustes a testar. | Pass --grupo with the tweak group to test. |
| `lab.missingScenario` | Informe --laboratorio com o ID de um cenário. | Pass --laboratorio with a scenario ID. |
| `lab.unknownScenario` | Cenário não encontrado: {0}. | Scenario not found: {0}. |
| `maintenance.shaderCleaned` | Driver de vídeo mudou: cache de shader antigo removido (os jogos recompilam na primeira partida). | The video driver changed: the old shader cache was removed (games rebuild it on the first match). |
| `maintenance.shaderPostponed` | Driver de vídeo mudou, mas {0} está aberto. O cache de shader fica para a próxima execução, com o jogo fechado. | The video driver changed, but {0} is open. The shader cache waits for the next run, with the game closed. |
| `managed.domain` | domínio do Active Directory | Active Directory domain |
| `managed.entra` | Microsoft Entra ID | Microsoft Entra ID |
| `managed.mdm` | MDM (como o Intune) | MDM (such as Intune) |
| `managed.readOnly` | PC gerenciado por uma organização ({0}). As políticas da empresa podem desfazer ou brigar com os ajustes, então o NOVAIS boost fica somente leitura: diagnóstico, métricas e simulação funcionam, nada é aplicado. Fale com o administrador de TI. | PC managed by an organization ({0}). Company policies may undo or fight the tweaks, so NOVAIS boost stays read-only: diagnosis, metrics and preview work, nothing is applied. Contact your IT administrator. |
| `memory.firmwareUnavailable` | Não foi possível ler a tabela SMBIOS do firmware. | The firmware SMBIOS table could not be read. |
| `memory.guardianListsError` | Guardian: listas de memória indisponíveis. Limpeza de standby suspensa quando a leitura falhar. {0} | Guardian: memory lists unavailable. Standby cleanup is suspended when the read fails. {0} |
| `memory.listsError` | Não foi possível ler as listas de memória ({0}). | Could not read the memory lists ({0}). |
| `memory.perfUnavailable` | Os contadores de desempenho não responderam. Confira o --doctor e tente de novo. | Performance counters did not respond. Check --doctor and try again. |
| `memory.unreadableAdvice` | Execute --doctor para verificar o WMI e confira o perfil XMP/EXPO na BIOS. | Run --doctor to check WMI and verify the XMP/EXPO profile in the BIOS. |
| `memory.unreadableDetail` | O WMI e o SMBIOS não forneceram dados suficientes sobre a velocidade da RAM. | WMI and SMBIOS did not provide enough information about memory speed. |
| `memory.unreadableTitle` | Não foi possível verificar XMP/EXPO (memory-unreadable) | Could not check XMP/EXPO (memory-unreadable) |
| `menu.backups` | Reverter / Backups | Revert / Backups |
| `menu.benchmark` | Benchmark antes/depois | Benchmark before/after |
| `menu.diagnostic` | Diagnóstico completo | Full diagnosis |
| `menu.exit` | Sair | Exit |
| `menu.games` | Jogos & Streaming | Games & Streaming |
| `menu.guardian` | Process Guardian | Process Guardian |
| `menu.hardware` | Perfil do meu Hardware | My hardware profile |
| `menu.invalid` | Escolha uma opção de 0 a {0}. | Pick an option from 0 to {0}. |
| `menu.network` | Rede & Latência | Network & Latency |
| `menu.repair` | Modo Reparar | Repair mode |
| `menu.schedules` | Cronogramas | Schedules |
| `menu.settings` | Configurações | Settings |
| `menu.universal` | Otimização Universal | Universal optimization |
| `metrics.area` | Área | Area |
| `metrics.area.cpu` | CPU | CPU |
| `metrics.area.frames` | Frames | Frames |
| `metrics.area.gpu` | GPU | GPU |
| `metrics.area.latency` | Latência | Latency |
| `metrics.area.memory` | Memória | Memory |
| `metrics.area.network` | Rede | Network |
| `metrics.area.storage` | Armazenamento | Storage |
| `metrics.area.system` | Sistema | System |
| `metrics.coverage` | Cobertura | Coverage |
| `metrics.legend` | native: o app mede sozinho · bridge: lê o HWiNFO ou o LibreHardwareMonitor quando você já usa um deles · declared: sem fonte segura ainda, com o motivo. | native: the app measures it itself · bridge: reads HWiNFO or LibreHardwareMonitor when you already run one · declared: no safe source yet, with the reason. |
| `metrics.name` | Métrica | Metric |
| `metrics.sensorsHint` | Sensores avançados: abra o HWiNFO e ative Shared Memory Support (a edição gratuita limita a 12 horas), ou execute o LibreHardwareMonitor com o servidor WMI. O NOVAIS apenas lê; não instala nem altera essas ferramentas. | Advanced sensors: open HWiNFO and enable Shared Memory Support (the free edition limits it to 12 hours), or run LibreHardwareMonitor with its WMI server. NOVAIS only reads; it does not install or change either tool. |
| `metrics.source` | Fonte ou motivo | Source or reason |
| `metrics.state` | Estado | State |
| `metrics.title` | Métricas do NOVAIS boost | NOVAIS boost metrics |
| `metrics.total` | Total | Total |
| `monitor.badCsv` | Informe o arquivo depois de --csv. | Give the file name after --csv. |
| `monitor.badDuration` | Use --segundos com um número inteiro de 1 a 86400. | Use --segundos with a whole number from 1 to 86400. |
| `monitor.battery.charge` | Carga | Charge |
| `monitor.battery.cycles` | Ciclos | Cycles |
| `monitor.battery.discharge` | Descarga | Discharge |
| `monitor.battery.runtime` | Autonomia estimada | Estimated runtime |
| `monitor.battery.source` | Fonte | Power source |
| `monitor.battery.sourceApi` | Fonte do dado | Data source |
| `monitor.battery.status` | Status (WMI) | Status (WMI) |
| `monitor.battery.title` | Bateria em tempo real | Live battery |
| `monitor.battery.wear` | Desgaste estimado | Estimated wear |
| `monitor.csvSaved` | Leituras gravadas em {0}. | Readings saved to {0}. |
| `monitor.hint` | Atualiza a cada segundo. Pressione qualquer tecla para sair. | Refreshes every second. Press any key to exit. |
| `monitor.max` | Máx. | Max |
| `monitor.mean` | Média | Mean |
| `monitor.min` | Mín. | Min |
| `monitor.no` | não | no |
| `monitor.noJson` | O --monitor não tem saída JSON. Use --csv para gravar as leituras. | --monitor has no JSON output. Use --csv to record the readings. |
| `monitor.noSources` | Nenhuma fonte de leitura ficou disponível neste PC. | No reading source is available on this PC. |
| `monitor.now` | Agora | Now |
| `monitor.yes` | sim | yes |
| `notebook.battery.label` | Bateria | Battery |
| `notebook.graphics.label` | GPU híbrida/MUX | Hybrid GPU/MUX |
| `notebook.graphics.value` | painel interno: {0} · fonte: {1} | internal panel: {0} · source: {1} |
| `notebook.manufacturer.label` | Modo do fabricante | Manufacturer mode |
| `notebook.power.ac` | tomada | AC power |
| `notebook.power.battery` | bateria | battery |
| `notebook.power.label` | Fonte de energia | Power source |
| `notebook.power.unknown` | indisponível | unavailable |
| `optimization.gameHelp` | Abre o guia e revisa um preset compatível. --vrr confirma VRR no monitor. | Open the guide and preview a compatible preset. --vrr confirms VRR on the display. |
| `optimization.help` | Diagnostica e simula recomendações. --confirmar aplica com backup e grava o relatório. | Diagnose and preview recommendations. --confirmar applies them with a backup and saves the report. |
| `optimization.missingGame` | Informe um ID depois de --jogo. | Specify a game ID after --jogo. |
| `optimization.preview` | Diagnóstico inicial {0}/100. Simulação dos ajustes pendentes. | Initial diagnostic score {0}/100. Preview of pending tweaks. |
| `optimization.proof` | Use Provar ajustes ou o laboratório para medir a diferença de desempenho na mesma cena. | Use Prove tweaks or the lab to measure the performance difference in the same scene. |
| `optimization.reboot` | Reinicie para concluir. Rode --diagnostico depois de entrar no Windows e use Provar ajustes para medir desempenho. | Restart to finish. Run --diagnostico after signing in to Windows and use Prove tweaks to measure performance. |
| `optimization.report` | Relatório de otimização salvo em {0}. | Optimization report saved to {0}. |
| `optimization.unknownGame` | Jogo sem guia para o ID {0}. | No guide for game ID {0}. |
| `optimizer.affinityCount` | afinidade de interrupções forçada em {0} dispositivo(s) | forced interrupt affinity on {0} device(s) |
| `optimizer.readTimeout` | Tempo limite para leitura do reparo. | Repair check timed out. |
| `optimizer.repairCount` | {0} alteração(ões) reconhecida(s) pelo Modo Reparar | {0} change(s) recognized by Repair Mode |
| `optimizer.review` | Veja as origens listadas e revise as alterações no Modo Reparar. | Check the listed sources and review the changes in Repair Mode. |
| `optimizer.traces` | Vestígios de outros otimizadores: {0} | Traces of other optimizers: {0} |
| `privacy-app-account.name` | Privacidade dos apps: bloquear acesso a informações da conta | App privacy: deny access to account information |
| `privacy-app-calendar.name` | Privacidade dos apps: bloquear acesso a calendário | App privacy: deny access to calendar |
| `privacy-app-call-history.name` | Privacidade dos apps: bloquear acesso a histórico de chamadas | App privacy: deny access to call history |
| `privacy-app-camera.name` | Privacidade dos apps: bloquear acesso a câmera | App privacy: deny access to camera |
| `privacy-app-contacts.name` | Privacidade dos apps: bloquear acesso a contatos | App privacy: deny access to contacts |
| `privacy-app-device-sync.name` | Privacidade dos apps: bloquear acesso a sincronização com dispositivos | App privacy: deny access to device synchronization |
| `privacy-app-diagnostic-info.name` | Privacidade dos apps: bloquear acesso a diagnóstico de outros apps | App privacy: deny access to other apps' diagnostic information |
| `privacy-app-email.name` | Privacidade dos apps: bloquear acesso a e-mail | App privacy: deny access to email |
| `privacy-app-eye-tracking.name` | Privacidade dos apps: bloquear acesso a rastreamento ocular | App privacy: deny access to eye tracking |
| `privacy-app-location.name` | Privacidade dos apps: bloquear acesso a localização | App privacy: deny access to location |
| `privacy-app-messaging.name` | Privacidade dos apps: bloquear acesso a mensagens | App privacy: deny access to messages |
| `privacy-app-microphone.name` | Privacidade dos apps: bloquear acesso a microfone | App privacy: deny access to microphone |
| `privacy-app-motion.name` | Privacidade dos apps: bloquear acesso a sensores de movimento | App privacy: deny access to motion sensors |
| `privacy-app-notifications.name` | Privacidade dos apps: bloquear acesso a notificações | App privacy: deny access to notifications |
| `privacy-app-phone.name` | Privacidade dos apps: bloquear acesso a ligações telefônicas | App privacy: deny access to phone calls |
| `privacy-app-radios.name` | Privacidade dos apps: bloquear acesso a rádios | App privacy: deny access to radios |
| `privacy-app-tasks.name` | Privacidade dos apps: bloquear acesso a tarefas pessoais | App privacy: deny access to personal tasks |
| `privacy-app-trusted-devices.name` | Privacidade dos apps: bloquear acesso a dispositivos confiáveis | App privacy: deny access to trusted devices |
| `privacy-app-voice-locked.name` | Privacidade dos apps: bloquear acesso a ativação por voz com tela bloqueada | App privacy: deny access to voice activation while locked |
| `privacy-app-voice.name` | Privacidade dos apps: bloquear acesso a ativação por voz | App privacy: deny access to voice activation |
| `privacy-clipboard-history.name` | Bloquear histórico da área de transferência | Disable clipboard history |
| `privacy-clipboard-sync.name` | Bloquear sincronização da área de transferência | Disable cross-device clipboard |
| `privacy-cloud-search.name` | Desabilitar resultados da nuvem na Pesquisa | Disable cloud results in Windows Search |
| `privacy-edge-feedback.name` | Ocultar solicitação de feedback do Edge | Disable Edge feedback requests |
| `privacy-edge-first-run.name` | Ocultar a tela inicial de configuração do Edge | Hide Edge first-run setup |
| `privacy-edge-recommendations.name` | Ocultar recomendações do Edge | Disable Edge recommendations |
| `privacy-search-highlights.name` | Desabilitar destaques da Pesquisa | Disable Search highlights |
| `privacy-spotlight-third-party.name` | Desabilitar sugestões de terceiros no Spotlight | Disable third-party Spotlight suggestions |
| `privacy-spotlight.name` | Desabilitar o Windows Spotlight | Disable Windows Spotlight |
| `privacy.policy.description` | Aplica a política documentada de negação padrão para apps do Windows. Feche e reabra os apps afetados depois de alterar a política. | Applies the documented default denial policy for Windows apps. Close and reopen affected apps after changing the policy. |
| `privacy.policy.review` | Política oficial: {0} | Official policy: {0} |
| `privacy.policy.risk` | Apps que precisam da permissão podem perder funções. Políticas específicas por pacote podem ter prioridade. | Apps that need this permission may lose functionality. Package-specific policies can take precedence. |
| `privacy.setting.description` | Define a política documentada para o recurso indicado. Feche e reabra o aplicativo afetado para conferir o resultado. | Sets the documented policy for the named feature. Close and reopen the affected app to check the result. |
| `privacy.setting.risk` | O recurso fica restrito enquanto a política estiver aplicada. Restaure o backup para voltar à preferência anterior. | The feature stays restricted while the policy is applied. Restore the backup to return to the earlier preference. |
| `profile.cpu.amd_ai300.advice.detail` | O modelo exato define a combinação de núcleos. Mantenha BIOS e drivers do fabricante e não force afinidade por nome de CPU. | The exact model determines the core mix. Keep firmware and drivers from the system manufacturer and do not force affinity based on the CPU name. |
| `profile.cpu.amd_ai300.advice.title` | Núcleos Zen 5 e Zen 5c | Zen 5 and Zen 5c cores |
| `profile.cpu.amd_ai300.name` | AMD Ryzen AI 300 | AMD Ryzen AI 300 |
| `profile.cpu.amd_apu.advice.detail` | Confira a configuração de canais e a memória reservada para gráficos na documentação da placa-mãe; o NOVAIS boost não altera esses valores. | Check memory channel configuration and graphics reservation in the motherboard documentation; NOVAIS boost does not change these settings. |
| `profile.cpu.amd_apu.advice.title` | A memória do sistema também alimenta a GPU | System memory also feeds the GPU |
| `profile.cpu.amd_apu.name` | AMD Ryzen com gráficos Radeon integrados | AMD Ryzen with integrated Radeon graphics |
| `profile.cpu.amd_mobile.advice.detail` | Em notebooks, use BIOS e drivers do fabricante do equipamento, que podem incluir ajustes específicos do modelo. | On laptops, prefer firmware and drivers from the system manufacturer, which may include model-specific customizations. |
| `profile.cpu.amd_mobile.advice.title` | Priorize o suporte do fabricante | Prefer OEM support |
| `profile.cpu.amd_mobile.name` | AMD Ryzen para notebook | AMD Ryzen mobile |
| `profile.cpu.amd.bios` | Consulte a lista de CPUs e a BIOS validada pelo fabricante da placa-mãe; não aplique overclock automático. | Check the motherboard vendor CPU list and validated BIOS; do not apply automatic overclocking. |
| `profile.cpu.arm.bios` | Consulte o fabricante do dispositivo para firmware e drivers ARM64 específicos do modelo. | Check the device manufacturer for model-specific ARM64 firmware and drivers. |
| `profile.cpu.family` | Família da CPU | CPU family |
| `profile.cpu.intel_ultra_mobile.advice.detail` | Core Ultra 100 e 200 usam plataformas e topologias diferentes. Confirme as informações do modelo e do fabricante antes de ajustar firmware ou energia. | Core Ultra 100 and 200 use different platforms and topologies. Confirm model and system-vendor guidance before changing firmware or power settings. |
| `profile.cpu.intel_ultra_mobile.advice.title` | Use o suporte da plataforma | Use platform-specific support |
| `profile.cpu.intel_ultra_mobile.name` | Intel Core Ultra para notebook | Intel Core Ultra mobile |
| `profile.cpu.intel.bios` | Consulte a página de suporte do fabricante do computador ou da placa-mãe para BIOS, firmware e configurações compatíveis. | Check the system or motherboard vendor support page for compatible BIOS, firmware, and settings. |
| `profile.cpu.intel6_11.advice.detail` | Confirme o modelo completo e a plataforma antes de seguir uma recomendação de BIOS ou memória. | Confirm the full model and platform before following BIOS or memory guidance. |
| `profile.cpu.intel6_11.advice.title` | Geração e sufixo variam | Generation and suffix vary |
| `profile.cpu.intel6_11.name` | Intel Core 6ª–11ª geração | Intel Core 6th–11th generation |
| `profile.cpu.oem.bios` | Consulte as atualizações de firmware do fabricante do notebook. | Check for firmware updates from the laptop manufacturer. |
| `profile.cpu.snapdragon_x.advice.detail` | Use drivers e firmware fornecidos pelo fabricante do dispositivo. Recursos indisponíveis na arquitetura ARM64 devem permanecer explicitamente indisponíveis. | Use drivers and firmware supplied by the device manufacturer. Features unavailable on ARM64 must remain explicitly unavailable. |
| `profile.cpu.snapdragon_x.advice.title` | Plataforma ARM64 | ARM64 platform |
| `profile.cpu.snapdragon_x.name` | Qualcomm Snapdragon X | Qualcomm Snapdragon X |
| `profile.cpu.zen1_3.advice.detail` | Consulte a lista de CPUs e a versão mínima de BIOS do fabricante da placa-mãe antes de atualizar ou trocar o processador. | Check the motherboard vendor CPU list and minimum BIOS version before updating firmware or changing the processor. |
| `profile.cpu.zen1_3.advice.title` | Confirme o suporte da placa-mãe | Check motherboard support |
| `profile.cpu.zen1_3.name` | AMD Ryzen Zen 1–3 | AMD Ryzen Zen 1–3 |
| `repair.boot-integrity.description` | Remove testsigning, nointegritychecks e disableelamdrivers da inicialização (BCD). Esses itens aceitam drivers sem assinatura e desligam o antimalware de inicialização (ELAM). Anti-cheats como Vanguard e FACEIT recusam o jogo com eles ligados. Se você desenvolve drivers e ligou o modo de teste de propósito, não aplique. | Removes testsigning, nointegritychecks and disableelamdrivers from the boot configuration (BCD). They allow unsigned drivers and turn off the early-launch antimalware (ELAM). Anti-cheats such as Vanguard and FACEIT refuse to run the game with them on. If you develop drivers and turned test mode on on purpose, do not apply. |
| `repair.boot-integrity.name` | Verificações de segurança da inicialização desligadas | Boot security checks turned off |
| `repair.boot-limits.description` | Remove numproc, maxproc, onecpu, truncatememory e removememory da inicialização (BCD). São opções de depuração que o Windows documenta e que "guias de FPS" e o msconfig deixam ativas: limitam os núcleos ou a RAM que o Windows enxerga. | Removes numproc, maxproc, onecpu, truncatememory and removememory from the boot configuration (BCD). They are debugging options documented by Microsoft that "FPS guides" and msconfig leave on: they limit the cores or RAM Windows can see. |
| `repair.boot-limits.name` | Limites de núcleos e memória na inicialização | Core and memory limits at boot |
| `repair.dep.description` | Quando o nx está em AlwaysOff, a DEP fica desligada para todos os programas. Remover o valor volta ao padrão do Windows (OptIn). OptIn, OptOut e AlwaysOn são escolhas válidas e ficam como estão. | When nx is AlwaysOff, DEP is off for every program. Removing the value returns to the Windows default (OptIn). OptIn, OptOut and AlwaysOn are valid choices and are left alone. |
| `repair.dep.name` | Proteção contra execução de dados (DEP) desligada | Data Execution Prevention (DEP) turned off |
| `repair.firewall-policies.description` | Remove as políticas EnableFirewall dos perfis de domínio e padrão (privado) quando estão em 0. Origem comum: "debloaters" e guias de "internet mais rápida". Em PC de empresa, não aplique. | Removes the EnableFirewall policies of the domain and standard (private) profiles when they are 0. Common source: "debloaters" and "faster internet" guides. On a company PC, do not apply. |
| `repair.firewall-policies.name` | Firewall do Windows desligado por política | Windows Firewall turned off by policy |
| `repair.risk.now` | Baixo. Volta ao padrão do Windows. | Low. Returns to the Windows default. |
| `repair.risk.reboot` | Baixo. Volta ao padrão do Windows; reinicie o PC. | Low. Returns to the Windows default; restart the PC. |
| `repair.scheduled-maintenance.description` | Liga de novo a otimização semanal de unidades (retrim do SSD) e as quatro tarefas de manutenção do Microsoft Defender. Otimizadores desligam essas tarefas para "ganhar FPS", mas elas rodam fora do jogo e mantêm o SSD e a proteção em dia. Tarefas que não existem neste Windows são ignoradas. | Turns back on the weekly drive optimization (SSD retrim) and the four Microsoft Defender maintenance tasks. Optimizers turn these tasks off to "gain FPS", but they run outside the game and keep the SSD and protection up to date. Tasks that do not exist on this Windows are ignored. |
| `repair.scheduled-maintenance.name` | Manutenção agendada do Windows desativada | Scheduled Windows maintenance turned off |
| `repair.security-center-hidden.description` | Remove as políticas que escondem o ícone, calam os avisos e bloqueiam as telas de vírus e firewall da Segurança do Windows. Sem elas você volta a ver quando a proteção falha. Em PC de empresa, não aplique. | Removes the policies that hide the tray icon, silence notifications and lock the virus and firewall pages of Windows Security. Without them you see again when protection fails. On a company PC, do not apply. |
| `repair.security-center-hidden.name` | Segurança do Windows escondida por política | Windows Security hidden by policy |
| `repair.smartscreen-policy.description` | Remove a política EnableSmartScreen quando ela está em 0, o que desliga a verificação de programas baixados. Origem comum: "debloaters". Em PC de empresa essa política pode ter sido posta pelo TI: nesse caso, não aplique. | Removes the EnableSmartScreen policy when it is 0, which turns off the check of downloaded programs. Common source: "debloaters". On a company PC IT may have set it: in that case, do not apply. |
| `repair.smartscreen-policy.name` | SmartScreen desligado por política | SmartScreen turned off by policy |
| `repair.uac.description` | Liga de novo o UAC (EnableLUA = 1). Com ele desligado, nenhum programa pede permissão para virar administrador e os apps da Microsoft Store deixam de funcionar. Exige reiniciar o PC. | Turns UAC back on (EnableLUA = 1). With it off, no program asks before running as administrator and Microsoft Store apps stop working. Requires a restart. |
| `repair.uac.name` | Controle de Conta de Usuário (UAC) desligado | User Account Control (UAC) turned off |
| `report.after` | Depois | After |
| `report.before` | Antes | Before |
| `report.cv` | Coeficiente de variação (%) | Coefficient of variation (%) |
| `report.distribution` | Distribuição dos tempos de quadro | Frame time distribution |
| `report.distributionHint` | % dos quadros em cada faixa, última rodada de cada lado | % of frames in each range, last round of each side |
| `report.dropped` | Quadros que não chegaram à tela (%) | Frames that never reached the screen (%) |
| `report.generated` | Quadros gerados (frame generation) | Generated frames (frame generation) |
| `report.latency` | Latência do quadro até a tela | Frame to screen latency |
| `report.latencyDisplay` | até a tela | to screen |
| `report.latencyGame` | jogo (CPU) | game (CPU) |
| `report.latencyHint` | média dos quadros exibidos, pelas colunas do PresentMon | average of displayed frames, from PresentMon columns |
| `report.latencyQueue` | fila da GPU | GPU queue |
| `report.latencyRender` | render (GPU) | render (GPU) |
| `report.pacing` | Ritmo, quadros perdidos e fila | Pacing, dropped frames and queue |
| `report.pacingValue` | Pacing (ms) | Pacing (ms) |
| `report.pcLatency` | latência do PC (Reflex) | PC latency (Reflex) |
| `report.queue` | Fila de render (quadros) | Render queue (frames) |
| `report.shareLink` | Compare com os resultados públicos de PCs parecidos | Compare with public results from similar PCs |
| `report.shareText` | Este arquivo é autocontido e não leva nome, e-mail, IP nem o nome do PC: só o hardware, os ajustes e os números. Pode enviá-lo como está. | This file is self-contained and carries no name, e-mail, IP or PC name: only the hardware, the tweaks and the numbers. You can send it as it is. |
| `report.shareTitle` | Compartilhar este resultado | Share this result |
| `report.stdDev` | Desvio padrão do tempo de quadro (ms) | Frame time standard deviation (ms) |
| `report.telemetry` | Telemetria | Telemetry |
| `report.telemetryHint` | última rodada de cada lado, com a fonte de cada valor | last round of each side, with the source of every value |
| `route.choosing` | Escolhendo o servidor mais próximo... | Choosing the closest server... |
| `route.column.address` | Endereço | Address |
| `route.column.hop` | Salto | Hop |
| `route.column.latency` | Latência | Latency |
| `route.column.loss` | Perda | Loss |
| `route.column.segment` | Trecho | Segment |
| `route.destination` | destino {0:0} ms | destination {0:0} ms |
| `route.healthy` | Nenhuma perda persistente nem salto de latência na rota. | No persistent loss or latency jump on the route. |
| `route.hops` | {0} saltos | {0} hops |
| `route.jumpDetail.home` | O aumento acontece dentro da sua rede. | The increase happens inside your network. |
| `route.jumpDetail.provider` | O aumento acontece no provedor ou no caminho até o jogo (distância ou congestionamento). | The increase happens at the provider or on the way to the game (distance or congestion). |
| `route.jumpDetail.server` | O aumento acontece só no último salto, o servidor. | The increase happens only at the last hop, the server. |
| `route.jumpTitle` | A latência sobe no salto {0} ({1}): {2:0} ms | Latency rises at hop {0} ({1}): {2:0} ms |
| `route.lossAdvice.home` | Teste com cabo no lugar do Wi-Fi, reinicie o roteador e confira cabos e a energia economizada da placa de rede. | Test with a cable instead of Wi-Fi, restart the router and check cables and the network card power saving. |
| `route.lossAdvice.provider` | Se repetir em horários diferentes, abra chamado no provedor com este relatório. Trocar o DNS não resolve perda de rota. | If it repeats at different times, open a ticket with the provider using this report. Changing DNS does not fix route loss. |
| `route.lossAdvice.server` | O problema está no servidor ou na região escolhida. Tente outro servidor do jogo. | The problem is the server or the chosen region. Try another game server. |
| `route.lossDetail.home` | A perda começa dentro da sua rede (roteador, cabo ou Wi-Fi) e continua até o servidor. | The loss starts inside your network (router, cable or Wi-Fi) and continues all the way to the server. |
| `route.lossDetail.provider` | A perda começa fora da sua casa, no provedor de internet ou na rota até o jogo, e continua até o servidor. | The loss starts outside your home, at the internet provider or on the route to the game, and continues to the server. |
| `route.lossDetail.server` | A rota está limpa até o fim, mas o próprio servidor perde pacotes. | The route is clean to the end, but the server itself drops packets. |
| `route.lossTitle` | Perda de pacotes a partir do salto {0} ({1}): {2:0}% | Packet loss starting at hop {0} ({1}): {2:0}% |
| `route.menu` | Rota até o servidor do jogo: perda e latência por salto (~1 min) | Route to the game server: loss and latency per hop (~1 min) |
| `route.noHops` | Nenhum salto respondeu ao teste. A rede pode estar bloqueando ICMP. | No hop answered the test. The network may be blocking ICMP. |
| `route.noLoss` | sem perda persistente (máx. {0:0}%) | no persistent loss (max {0:0}%) |
| `route.noTarget` | Nenhum servidor respondeu. Confira a internet e tente de novo. | No server answered. Check the internet and try again. |
| `route.persistentLoss` | perda persistente no salto {0} | persistent loss at hop {0} |
| `route.running` | Traçando a rota até {0}... | Tracing the route to {0}... |
| `route.segment.home` | sua rede | your network |
| `route.segment.provider` | provedor/rota | provider/route |
| `route.segment.server` | servidor | server |
| `route.silentAdvice` | Use o ping do jogo e o teste de servidores (menu Rede) para medir a latência de verdade. | Use the in-game ping and the server test (Network menu) to measure real latency. |
| `route.silentDetail` | Muitos servidores de jogo ignoram ICMP. Isso não é problema por si só. | Many game servers ignore ICMP. That alone is not a problem. |
| `route.silentTitle` | O servidor não respondeu ao teste de rota | The server did not answer the route test |
| `route.unresolved` | Não foi possível resolver o endereço {0}. | Could not resolve the address {0}. |
| `servers.source` | Fonte oficial: {0} | Official source: {0} |
| `settings.aboveNormal` | Acima do normal | Above normal |
| `settings.backgroundCpuSets` | Segundo plano nos E-cores / CCD sem V-Cache | Background apps on E-cores / CCD without V-Cache |
| `settings.browsers` | Limpar cache dos navegadores | Clean browser caches |
| `settings.community` | Base anônima de resultados (F21) | Anonymous results database (F21) |
| `settings.efficiency` | Modo de eficiência no segundo plano | Efficiency mode for background apps |
| `settings.errors` | Relatório de erros (só exceção e versão) | Error reports (exception and version only) |
| `settings.gameCpuSets` | Jogo fixo nos P-cores / V-Cache (experimental) | Pin the game to P-cores / V-Cache (experimental) |
| `settings.gamePriority` | Prioridade do jogo no Guardian | Game priority in the Guardian |
| `settings.high` | Alta | High |
| `settings.hint` | Número para mudar · [0] Voltar · arquivo: {0} | Number to change · [0] Back · file: {0} |
| `settings.language` | Idioma | Language |
| `settings.launchers` | Limpar cache dos launchers | Clean launcher caches |
| `settings.obsCpuSets` | OBS nos núcleos de segundo plano | OBS on the background cores |
| `settings.off` | desligado | off |
| `settings.on` | ligado | on |
| `settings.option` | Opção | Option |
| `settings.powerPlan` | Plano de energia só durante o jogo | Power plan only while gaming |
| `settings.psu` | Fonte (PSU) | Power supply (PSU) |
| `settings.psuRange` | Entre 200 e 3000 W. | Between 200 and 3000 W. |
| `settings.psuRating` | Certificação 80 Plus: | 80 Plus rating: |
| `settings.psuUnknown` | não informada | not set |
| `settings.psuWatts` | Potência da fonte em watts (0 para apagar): | Power supply wattage (0 to clear): |
| `settings.saved` | Salvo. | Saved. |
| `settings.savedHint` | O Guardian usa os valores novos na próxima vez que iniciar. | The Guardian uses the new values the next time it starts. |
| `settings.saveFailed` | Não foi possível salvar: {0} | Could not save: {0} |
| `settings.standby` | Limpar a lista standby com pouca RAM | Purge the standby list when RAM is low |
| `settings.touchProtected` | Mexer em jogos com anti-cheat de kernel | Touch games with a kernel anti-cheat |
| `settings.updates` | Procurar atualizações ao abrir | Check for updates on start |
| `settings.value` | Valor | Value |
| `settings.wifi` | Pausar a varredura Wi-Fi durante o jogo | Pause Wi-Fi scans while gaming |
| `terms.1` | O NOVAIS boost altera configurações do Windows, de drivers e de jogos para ganhar desempenho. | NOVAIS boost changes Windows, driver and game settings to gain performance. |
| `terms.2` | Antes de qualquer alteração ele cria um ponto de restauração e um backup, e tudo pode ser desfeito em Reverter / Backups. | Before any change it creates a restore point and a backup, and everything can be undone in Revert / Backups. |
| `terms.3` | Ele nunca desliga Secure Boot, TPM, a assinatura de drivers nem o Defender, não injeta nada em jogos e não faz overclock. | It never turns off Secure Boot, TPM, driver signing or Defender, never injects anything into games and never overclocks. |
| `terms.4` | Os resultados variam de PC para PC. Use Provar ajustes para medir o efeito no seu. | Results vary from PC to PC. Use Prove tweaks to measure the effect on yours. |
| `terms.5` | Você usa o programa por sua conta e risco; revise a simulação antes de confirmar cada alteração. | You use the program at your own risk; review the simulation before confirming each change. |
| `terms.6` | Nada é enviado para a internet sem você ativar (relatório de erros e base anônima são opcionais). | Nothing is sent to the internet unless you turn it on (error reports and the anonymous database are optional). |
| `terms.ask` | Você leu e aceita? | Have you read and do you accept them? |
| `terms.declined` | Sem o aceite, só os modos somente leitura funcionam: --diagnostico, --simular e --reparar. | Without accepting, only the read-only modes work: --diagnostico, --simular and --reparar. |
| `terms.interactive` | Abra o NOVAIS boost uma vez de forma interativa para aceitar o termo de uso. | Open NOVAIS boost once interactively to accept the terms of use. |
| `terms.title` | Termo de uso | Terms of use |
| `vendorGpu.adlxDescription` | Desliga Chill, Boost e Enhanced Sync e liga Radeon Anti-Lag nas placas compatíveis. | Disables Chill, Boost, and Enhanced Sync and enables Radeon Anti-Lag on supported cards. |
| `vendorGpu.adlxFeature` | Não foi possível ler ou alterar o recurso ADLX {0}. | Could not read or change the ADLX feature {0}. |
| `vendorGpu.adlxManual` | Radeon: confira Anti-Lag, Chill, Boost, Enhanced Sync e HYPR-RX no AMD Software. A aplicação pelo NOVAIS boost está indisponível. | Radeon: check Anti-Lag, Chill, Boost, Enhanced Sync, and HYPR-RX in AMD Software. Applying these settings from NOVAIS boost is unavailable. |
| `vendorGpu.adlxProfile` | AMD Radeon: ajustes competitivos | AMD Radeon competitive settings |
| `vendorGpu.adlxRisk` | Baixo. Os valores anteriores são guardados no backup. | Low. Previous settings are saved in the backup. |
| `vendorGpu.adlxUnavailable` | ADLX compatível indisponível para esta Radeon. | Compatible ADLX is unavailable for this Radeon. |
| `vendorGpu.adlxWritesPending` | A alteração de ajustes por ADLX aguarda validação em uma Radeon. | Changing ADLX settings is pending validation on a Radeon. |
| `vendorGpu.requiresRadeon` | requer uma GPU Radeon dedicada | requires a discrete Radeon GPU |
| `wifi.bandAdvice` | Conecte na banda de 5 ou 6 GHz: tem menos interferência e mais velocidade. Se o nome é o mesmo nas duas, desmembre as bandas no roteador. | Connect to the 5 or 6 GHz band: less interference and more speed. If both bands share a name, split them in the router. |
| `wifi.bandDetail` | Você está em 2,4 GHz, mas o roteador "{0}" também aparece em {1} (canal {2}). | You are on 2.4 GHz, but the router "{0}" also shows up on {1} (channel {2}). |
| `wifi.bandTitle` | A rede {0} está disponível com sinal bom ({1} dBm) | The {0} network is available with a good signal ({1} dBm) |
| `wifi.channelAdvice` | Troque o canal do roteador para um menos usado (1, 6 ou 11 em 2,4 GHz) ou passe para 5 GHz. | Switch the router to a less used channel (1, 6 or 11 on 2.4 GHz) or move to 5 GHz. |
| `wifi.channelDetail` | Há {1} redes vizinhas no mesmo canal ou em canais que se sobrepõem na banda de {0}. | {1} neighbouring networks use the same channel or overlapping channels on the {0} band. |
| `wifi.channelTitle` | Canal {0} disputado por {1} redes | Channel {0} shared by {1} networks |
| `wifi.link` | {0} · {1} · canal {2} · {3} dBm · enlace {4} Mbit/s | {0} · {1} · channel {2} · {3} dBm · link {4} Mbit/s |
| `wifi.none` | Nenhum adaptador Wi-Fi conectado. | No connected Wi-Fi adapter. |
| `wifi.title` | Wi-Fi | Wi-Fi |
| `wifi.weakAdvice` | Chegue mais perto do roteador, tire obstáculos do caminho ou use cabo de rede, que elimina esse problema. | Move closer to the router, clear obstacles or use a network cable, which removes this problem. |
| `wifi.weakDetail` | O sinal está em {0} dBm. Para jogo competitivo, o ideal é melhor que {1} dBm. | The signal is {0} dBm. For competitive play it should be better than {1} dBm. |
| `wifi.weakTitle` | Sinal Wi-Fi fraco ({0} dBm) | Weak Wi-Fi signal ({0} dBm) |
| `windows.unsupported` | Build {0} do Windows não é suportada. Atualize para o Windows 11 (ou ao menos para o Windows 10 22H2, só leitura). | Windows build {0} is not supported. Update to Windows 11 (or at least to Windows 10 22H2, read-only). |
| `windows10.readOnly` | Windows 10: a Microsoft encerrou o suporte das edições Home, Pro, Education e Enterprise em {0:d}. Diagnóstico, métricas, monitor e simulação funcionam; aplicar ajustes exige Windows 11 enquanto o suporte ao Windows 10 não for decidido. | Windows 10: Microsoft ended support for Home, Pro, Education and Enterprise on {0:d}. Diagnosis, metrics, monitor and preview work; applying tweaks requires Windows 11 until Windows 10 support is decided. |
