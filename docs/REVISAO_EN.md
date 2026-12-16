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
| `applicationTest.activeBackup` | O teste foi interrompido porque já existe um backup ativo. Reverta-o antes de iniciar o teste em VM. | The test stopped because an active backup already exists. Revert it before starting the VM test. |
| `applicationTest.adjustment` | Ajuste | Adjustment |
| `applicationTest.backup` | Backup criado | Backup created |
| `applicationTest.completed` | Teste concluído: {0} de {1} ajustes individuais tiveram resultado e {2} foram revertidos sem diferença. | Test complete: {0} of {1} individual tweaks had a result and {2} were reverted without a difference. |
| `applicationTest.help` | Testa aplicação e reversão completa; só funciona em uma VM compatível e exige --confirmar para aplicar. | Tests full application and reversal; requires a supported VM and --confirmar to apply. |
| `applicationTest.incomplete` | O teste não concluiu todas as aplicações e reversões. Consulte o relatório JSON para ver os resultados. | The test did not complete every application and reversal. Check the JSON report for results. |
| `applicationTest.individualRevertedClean` | Ajustes individuais revertidos sem diferença | Individual tweaks reverted without a difference |
| `applicationTest.knownIndividual` | Resultados individuais registrados | Individual results recorded |
| `applicationTest.level.competitive` | Nível competitivo | Competitive level |
| `applicationTest.level.extreme` | Nível extremo | Extreme level |
| `applicationTest.level.safe` | Nível seguro | Safe level |
| `applicationTest.no` | Não | No |
| `applicationTest.noTestBackup` | Nenhum backup de ajuste foi criado nesta execução. | This run did not create an adjustment backup. |
| `applicationTest.preview` | Prévia: o teste de aplicação completa ainda não aplicou ajustes. Use --confirmar somente em uma VM descartável. | Preview: the complete application test has not applied any tweaks. Use --confirmar only inside a disposable VM. |
| `applicationTest.readVerified` | Leitura confirmada | Read verified |
| `applicationTest.reportSaved` | Relatórios salvos em {0} | Reports saved to {0} |
| `applicationTest.reportTitle` | Aplicação completa | Complete application test |
| `applicationTest.result` | Resultado | Result |
| `applicationTest.revertedClean` | Revertido sem diferença | Reverted without a difference |
| `applicationTest.scope` | Escopo | Scope |
| `applicationTest.scope.individual` | Ajuste individual | Individual tweak |
| `applicationTest.totalAdjustments` | Ajustes no catálogo | Catalog adjustments |
| `applicationTest.vmOnly` | --teste-aplicacao só pode rodar em uma VM Hyper-V, VMware, VirtualBox ou Sandbox detectada. Nenhuma alteração foi feita. | --teste-aplicacao only runs inside a detected Hyper-V, VMware, VirtualBox, or Sandbox VM. No changes were made. |
| `applicationTest.yes` | Sim | Yes |
| `audio.capture` | Microfone/entrada padrão | Default microphone/input |
| `audio.endpointFormat` | {0}: {1} Hz · {2} canal(is) · {3} bits/container ({4} bits válidos) · {5} · período da engine compartilhada {6} ms · mínimo exclusivo {7} ms | {0}: {1} Hz · {2} channel(s) · {3} container bits ({4} valid bits) · {5} · shared engine period {6} ms · exclusive-mode minimum {7} ms |
| `audio.format.extensible` | formato extensível | extensible format |
| `audio.format.float` | ponto flutuante IEEE | IEEE floating point |
| `audio.format.pcm` | PCM | PCM |
| `audio.mismatchAdvice` | O mecanismo de áudio compartilhado pode converter formatos; essa diferença não comprova atraso ou perda. Se houver dessincronia na transmissão, confira as mesmas taxas no Windows e no OBS. | The shared audio engine can convert formats; this difference does not prove delay or loss. If a live stream is out of sync, check that Windows and OBS use the same rates. |
| `audio.mismatchDetail` | A saída padrão reporta {0} Hz e o microfone reporta {1} Hz. | The default output reports {0} Hz and the microphone reports {1} Hz. |
| `audio.mismatchTitle` | Taxas de mixagem de áudio diferentes durante transmissão | Different audio mix rates during streaming |
| `audio.render` | Saída padrão | Default output |
| `audio.unavailable` | {0}: indisponível | {0}: unavailable |
| `benchmark.fpsPerWatt` | FPS por watt (FPS/W) | FPS per watt (FPS/W) |
| `benchmark.invalidStutterMinimum` | benchmark.stutterMinimumMs precisa ser um número finito maior ou igual a zero. | benchmark.stutterMinimumMs must be a finite non-negative number. |
| `benchmark.low01Average` | 0,1% low (média) | 0.1% low (average) |
| `benchmark.low01Percentile` | 0,1% low (percentil) | 0.1% low (percentile) |
| `benchmark.low1Average` | 1% low (média) | 1% low (average) |
| `benchmark.low1Percentile` | 1% low (percentil) | 1% low (percentile) |
| `benchmark.metricUnavailable` | A captura não contém essa métrica. | The capture does not contain this metric. |
| `benchmark.mild` | Travadas leves | Mild stutters |
| `benchmark.moderate` | Travadas médias | Moderate stutters |
| `benchmark.severe` | Travadas graves | Severe stutters |
| `benchmark.spikeAttribution` | Pico {0}: processo provável {1} · CPU {2} · I/O {3} · quadro {4} ms (correlação) | Peak {0}: likely process {1} · CPU {2} · I/O {3} · frame {4} ms (correlation) |
| `benchmark.spikeAttributionUnavailable` | Pico {0}: {1:0.0} ms · processo provável indisponível nesta amostra | Peak {0}: {1:0.0} ms · likely process unavailable in this sample |
| `benchmark.stutters` | Travadas por gravidade · {0} leves · {1} médias · {2} graves | Stutters by severity · {0} mild · {1} moderate · {2} severe |
| `benchmark.stuttersAfter` | Depois | After |
| `benchmark.stuttersBefore` | Antes | Before |
| `beta.afterRun.failed` | Relatório não enviado ({0}). Ele ficou na fila para uma nova tentativa. | Report not sent ({0}). It stays in the queue for another attempt. |
| `beta.afterRun.notSent` | Relatório salvo só neste PC; não foi enviado ao beta: {0} Veja --beta-status. | Report saved on this PC only; not sent to the beta: {0} See --beta-status. |
| `beta.afterRun.sending` | Enviando o relatório ao servidor do beta... | Sending the report to the beta server... |
| `beta.afterRun.sent` | Relatório enviado ao servidor do beta (execução {0}). | Report sent to the beta server (run {0}). |
| `beta.builtInApplied` | Receptor do beta embutido na versão oficial configurado; o consentimento ainda será pedido. | Built-in beta receiver from the official release configured; consent will still be asked. |
| `beta.consent.ask` | Permitir o envio automático dos relatórios a este destino? Você pode desligar em [11] Configurações. | Allow reports to be sent automatically to this destination? You can turn this off in [11] Settings. |
| `beta.consent.data` | Os relatórios podem incluir o nome que você escolheu para este PC, um ID aleatório da instalação, modelos de hardware, versão do Windows, ajustes e resultados. Nunca usamos MachineName, nome de usuário, número de série, MAC, IP, e-mail ou caminho pessoal. Antes de cada envio, você poderá revisar o relatório e o JSON exato. | Reports may include the PC name you chose, a random installation ID, hardware models, Windows version, adjustments, and results. We never use MachineName, account name, serial number, MAC address, IP address, email, or personal paths. Before each send, you can review the report and its exact JSON. |
| `beta.consent.decline` | Não permitir | Do not allow |
| `beta.consent.receiver` | Destino configurado: {0} | Configured destination: {0} |
| `beta.consent.send` | Permitir envio | Allow sending |
| `beta.consent.title` | Programa beta — consentimento de envio | Beta program — report consent |
| `beta.consentDeclined` | Envio de relatórios beta recusado. | Beta report sending declined. |
| `beta.consentEnabled` | Consentimento do beta ativado para o destino exibido. | Beta consent enabled for the displayed receiver. |
| `beta.consentInvalid` | O consentimento precisa corresponder ao endereço HTTPS exibido. | Consent must match the displayed HTTPS receiver address. |
| `beta.deletion.confirm` | Enviar ao destino {0} um pedido de exclusão para o ID {1}? | Send a deletion request for ID {1} to {0}? |
| `beta.deletion.decline` | Cancelar | Cancel |
| `beta.deletion.send` | Enviar pedido de exclusão | Send deletion request |
| `beta.deletionAvailable` | Disponível | Available |
| `beta.deletionConfirmed` | O testador confirmou explicitamente um pedido de exclusão beta. | The tester explicitly confirmed a beta deletion request. |
| `beta.deletionFailed` | Não foi possível enviar o pedido de exclusão. | Could not send the deletion request. |
| `beta.deletionRequested` | O testador solicitou a exclusão dos dados beta. | The tester requested deletion of beta data. |
| `beta.deletionSent` | Pedido de exclusão enviado ao receptor. | Deletion request sent to the receiver. |
| `beta.deletionUnavailable` | Importe convite e ID de instalação primeiro | Import an invitation and installation ID first |
| `beta.installationIdCreated` | Identificador local da instalação criado; nenhum dado foi enviado. | A local installation identifier was created; no data was sent. |
| `beta.installationIdInvalid` | O identificador local da instalação é inválido. | The local installation identifier is invalid. |
| `beta.inviteHelp` | Importa um convite do beta; não ativa o envio sem consentimento. | Imports a beta invitation; sending stays off until consent is given. |
| `beta.inviteImported` | Convite carregado. O envio permanece desligado até você permitir. | Invitation loaded. Sending stays off until you allow it. |
| `beta.inviteImportedLog` | Convite do beta importado; o consentimento continua desligado. | Beta invitation imported; consent remains off. |
| `beta.inviteInvalid` | O convite é inválido. Ele precisa ter um endereço HTTPS sem usuário, senha, consulta ou fragmento e um código válido. | The invitation is invalid. It needs an HTTPS URL without user info, a query, or a fragment, and a valid code. |
| `beta.inviteMissing` | Convite do beta não importado | Beta invitation not imported |
| `beta.inviteReadFailed` | Não foi possível ler o convite. Confira o arquivo e tente novamente. | Could not read the invitation. Check the file and try again. |
| `beta.inviteRequired` | Importe um convite válido antes de ativar os relatórios beta. | Import a valid invitation before enabling beta reports. |
| `beta.inviteUsage` | Uso: --beta-convite <arquivo.json> | Usage: --beta-convite <file.json> |
| `beta.pcNameInvalid` | Use de 3 a 40 letras, números, espaços ou hífens. | Use 3 to 40 letters, numbers, spaces, or hyphens. |
| `beta.pcNamePrompt` | Nome do PC (3 a 40 caracteres) | PC name (3 to 40 characters) |
| `beta.pcNameSave` | Salvar nome | Save name |
| `beta.pcNameSaved` | O testador definiu o nome deste PC. | The tester set this PC's name. |
| `beta.pcNameSessionOnly` | Nome válido nesta sessão. Execute o aplicativo de terminal como administrador para salvá-lo. | Name is available for this session. Run the terminal app as administrator to save it. |
| `beta.pcNameSuggested` | Meu PC | My PC |
| `beta.pcNameTitle` | Dê um nome a este PC | Name this PC |
| `beta.queue.confirm` | Confira o JSON e escolha se deseja enviar este relatório beta agora. | Review the JSON and choose whether to send this beta report now. |
| `beta.queue.expired` | Um relatório beta local expirou após 30 dias e foi removido. | A local beta report expired after 30 days and was removed. |
| `beta.queue.failed` | Não foi possível guardar ou ler a fila beta ({0}). | Could not save or read the beta queue ({0}). |
| `beta.queue.invalidRemoved` | Um item inválido da fila beta foi removido. | An invalid beta queue item was removed. |
| `beta.queue.keep` | Manter na fila | Keep in queue |
| `beta.queue.queued` | Relatório beta redigido e mantido na fila local por até 30 dias. | The redacted beta report was kept in the local queue for up to 30 days. |
| `beta.queue.removeFailed` | O envio terminou, mas não foi possível remover o item local ({0}). | The report was sent, but its local queue item could not be removed ({0}). |
| `beta.queue.reviewTitle` | JSON exato do relatório beta | Exact beta report JSON |
| `beta.queue.send` | Enviar agora | Send now |
| `beta.queue.summary` | {0} · {1} · {2} ajustes · modo {3} · destino {4} | {0} · {1} · {2} adjustments · mode {3} · destination {4} |
| `beta.receiverMigrated` | O destino antigo foi removido. A mudança de servidor exige novos consentimentos. | The old destination was removed. Changing servers requires new consent. |
| `beta.report.failed` | Envio do relatório beta não concluído ({0}). | Beta report was not sent ({0}). |
| `beta.report.sent` | Relatório beta enviado. | Beta report sent. |
| `beta.server.offline` | O servidor de testes está desligado agora. O relatório ficou guardado e será reenviado automaticamente quando o servidor voltar. | The test server is offline now. The report was saved and will be retried automatically when the server is back. |
| `beta.status.absent` | ausente | missing |
| `beta.status.code` | Código do beta | Beta code |
| `beta.status.consent` | Consentimento | Consent |
| `beta.status.consentDeclined` | recusado | declined |
| `beta.status.consentGiven` | autorizado | granted |
| `beta.status.consentNotAsked` | ainda não perguntado | not asked yet |
| `beta.status.help` | Mostra se este PC consegue enviar relatórios ao beta e o que falta (sem usar a rede). | Shows whether this PC can send reports to the beta and what is missing (no network use). |
| `beta.status.installation` | ID da instalação | Installation ID |
| `beta.status.item` | Item | Item |
| `beta.status.pcName` | Nome do PC | PC name |
| `beta.status.pending` | Relatórios na fila | Reports in the queue |
| `beta.status.present` | presente | present |
| `beta.status.receiver` | Receptor | Receiver |
| `beta.status.server` | Servidor de testes | Test server |
| `beta.status.server.offline` | sem resposta em /health | no response at /health |
| `beta.status.server.online` | respondendo em /health | responding at /health |
| `beta.status.state.consentDeclined` | O envio foi recusado. Ative o beta em [11] Configurações. | Sending was declined. Turn the beta on in [11] Settings. |
| `beta.status.state.consentForAnotherReceiver` | O consentimento foi dado a outro receptor. Ative o beta de novo em [11] Configurações. | Consent was given to another receiver. Turn the beta on again in [11] Settings. |
| `beta.status.state.consentNotAsked` | O consentimento ainda não foi pedido. Abra o app e responda à tela do beta. | Consent has not been asked yet. Open the app and answer the beta screen. |
| `beta.status.state.invalidInvitation` | O convite salvo é inválido. Importe um convite novo com --beta-convite. | The saved invitation is invalid. Import a new one with --beta-convite. |
| `beta.status.state.missingInstallationId` | Falta o ID da instalação. Abra o app uma vez para criá-lo. | The installation ID is missing. Open the app once to create it. |
| `beta.status.state.missingPcName` | Falta o nome do PC. Abra o app e escolha um nome. | The PC name is missing. Open the app and choose a name. |
| `beta.status.state.noInvitation` | Sem convite do beta. Importe com --beta-convite <arquivo.json>. | No beta invitation. Import one with --beta-convite <file.json>. |
| `beta.status.state.ready` | Pronto: cada relatório é enviado automaticamente ao fim da execução. | Ready: each report is sent automatically at the end of the run. |
| `beta.status.value` | Estado | State |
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
| `cli.explainHelp` | Explica um ajuste, reparo, métrica ou guia: o que faz, fontes oficiais, evidência, risco e como desfazer. Sem id, lista tudo. | Explains a tweak, repair, metric or guide: what it does, official sources, evidence, risk and how to undo it. Without an id, lists everything. |
| `cli.guidedHelp` | Refaz o assistente do primeiro uso: diagnóstico, plano recomendado, aplicar e provar, em no máximo 3 decisões. | Repeats the first-run assistant: diagnosis, recommended plan, apply and prove, in at most 3 decisions. |
| `cli.htmlHelp` | Com --diagnostico, grava também um relatório HTML compartilhável. | With --diagnostico, also writes a shareable HTML report. |
| `cli.htmlSaved` | Relatório HTML salvo em {0} | HTML report saved to {0} |
| `cli.inputHelp` | Relatório de entrada: polling do teclado e do mouse, controladores USB compartilhados e aceleração do mouse, sem administrador. | Input report: keyboard and mouse polling, shared USB controllers and mouse acceleration, without administrator rights. |
| `cli.jsonHelp` | Emite somente JSON em --doctor, --diagnostico, --simular, --reparar, --metricas ou --analisar-csv. | Outputs only JSON with --doctor, --diagnostico, --simular, --reparar, --metricas or --analisar-csv. |
| `cli.jsonUsage` | Use --json com um único modo: --doctor, --diagnostico, --simular, --reparar, --metricas ou --analisar-csv. | Use --json with one mode: --doctor, --diagnostico, --simular, --reparar, --metricas or --analisar-csv. |
| `cli.labHelp` | Prepara um plano A/B repetível do laboratório; somente leitura, sem aplicar ajustes. | Prepares a repeatable lab A/B plan; read-only, no tweaks are applied. |
| `cli.metricsHelp` | Lista as 162 métricas, o estado de cada uma (native, bridge ou declared) e a cobertura, sem administrador. | Lists the 162 metrics, the state of each one (native, bridge or declared) and the coverage, without administrator rights. |
| `cli.monitorHelp` | Painel ao vivo das métricas que o app lê sozinho, sem administrador. --csv grava cada leitura. | Live panel of the metrics the app reads itself, without administrator rights. --csv records every reading. |
| `cli.readOnlyConflict` | Escolha um único modo somente leitura. | Choose a single read-only mode. |
| `cli.tcpUnreadable` | O estado atual de {0} não pôde ser lido. | The current state of {0} could not be read. |
| `cli.windowsRequired` | O NOVAIS boost requer Windows 11. No Windows 10 22H2 funcionam só os modos de leitura (--doctor, --diagnostico, --metricas, --monitor, --simular, --reparar e --analisar-csv). | NOVAIS boost requires Windows 11. On Windows 10 22H2 only the read-only modes run (--doctor, --diagnostico, --metricas, --monitor, --simular, --reparar and --analisar-csv). |
| `community.evidenceSummary` | Evidência da comunidade em {0} PCs com hardware semelhante. O resultado deste PC ainda não foi medido. | Community evidence from {0} PCs with similar hardware. Results on this PC have not been measured. |
| `community.gainEstimate` | Evidência coletiva, não medida neste PC: classe {0}; 1% low para {2}: {1:F2}% (N={3}; IC 95%: {4:F2}% a {5:F2}%). | Community evidence, not measured on this PC: class {0}; 1% low for {2}: {1:F2}% (N={3}; 95% CI: {4:F2}% to {5:F2}%). |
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
| `diagnostic.category.audio` | áudio | audio |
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
| `display.connection.internal` | Tela integrada | Internal display |
| `display.connection.other` | Outra tecnologia | Other technology |
| `display.hdmi.advice` | Compare as especificações do monitor e da GPU e teste uma porta/cabo certificados compatíveis. O NOVAIS não consegue identificar o cabo conectado. | Compare the monitor and GPU specifications and try a compatible certified port/cable. NOVAIS cannot identify the connected cable. |
| `display.hdmi.detail` | {0} ({1}×{2}) não tem modos acima de {3} Hz na lista atual do driver. Isso não identifica se o limite vem do monitor, da porta ou do cabo. | {0} ({1}×{2}) has no modes above {3} Hz in the current driver list. This does not identify whether the limit comes from the monitor, port, or cable. |
| `display.hdmi.title` | O Windows anuncia até {0} Hz neste modo HDMI | Windows lists up to {0} Hz for this HDMI mode |
| `display.presentation.composed.advice` | Compare a mesma cena e configuração com uma captura repetida; não altere MPO nem atribua perda apenas ao modo. | Compare the same scene and settings in a repeated capture; do not change MPO or attribute loss to the mode alone. |
| `display.presentation.composed.detail` | PresentMon observou Composed Flip em {0:0.#}% dos quadros com modo conhecido. Este modo não prova perda de desempenho por si só. | PresentMon observed Composed Flip on {0:0.#}% of frames with a known mode. This mode alone does not prove performance loss. |
| `display.presentation.composed.title` | A captura usou Composed Flip na maioria dos quadros | The capture used Composed Flip for most frames |
| `display.presentation.mpo.advice` | Repita a captura e compare os modos antes de atribuir a causa. Este sinal é experimental e não altera a pontuação. | Repeat the capture and compare modes before attributing cause. This signal is experimental and does not change the score. |
| `display.presentation.mpo.detail` | {0} quadro(s) acima do limiar ocorreram com Hardware Composed Independent Flip. É coocorrência observada, não prova de que MPO ou um driver causou a travada. | {0} frame(s) above the threshold occurred with Hardware Composed Independent Flip. This is observed co-occurrence, not proof that MPO or a driver caused the stutter. |
| `display.presentation.mpo.title` | MPO e frametime alto apareceram juntos na captura | MPO and high frametime occurred together in the capture |
| `display.refresh_max.applyFailed` | O Windows recusou o modo {0}×{1} a {2} Hz. | Windows rejected the {0}×{1} mode at {2} Hz. |
| `display.refresh_max.autoRollback` | A taxa do monitor foi revertida automaticamente após 15 segundos sem confirmação. | The display rate was automatically restored after 15 seconds without confirmation. |
| `display.refresh_max.confirmed` | O usuário confirmou a nova taxa do monitor. | The user confirmed the new display rate. |
| `display.refresh_max.confirmPrompt` | A imagem está normal? Pressione Enter em até {0} segundos para manter a nova taxa. Qualquer outra tecla reverte. | Does the image look normal? Press Enter within {0} seconds to keep the new rate. Any other key reverts it. |
| `display.refresh_max.description` | Seleciona a maior taxa publicada pelo driver para a resolução atual. Salva o modo anterior e volta automaticamente em 15 segundos se você não confirmar a nova imagem. | Selects the highest driver-reported rate at the current resolution. Saves the previous mode and automatically restores it after 15 seconds if you do not confirm the new image. |
| `display.refresh_max.invalidMode` | O modo do monitor não é válido para aplicação ou reversão. | The display mode is not valid for applying or restoring. |
| `display.refresh_max.manualRollback` | A taxa anterior do monitor foi restaurada. | The previous display rate was restored. |
| `display.refresh_max.mode` | {0}×{1} a {2} Hz | {0}×{1} at {2} Hz |
| `display.refresh_max.name` | Taxa máxima do monitor | Maximum display refresh rate |
| `display.refresh_max.noDisplay` | Nenhum monitor ativo foi encontrado. | No active display was found. |
| `display.refresh_max.noMode` | O modo atual do monitor não pôde ser lido com segurança. | The current display mode could not be read safely. |
| `display.refresh_max.risk` | Médio. A imagem pode apagar ou ficar distorcida; a taxa anterior é restaurada automaticamente sem confirmação. | Medium. The image may go black or become distorted; the previous rate is restored automatically without confirmation. |
| `display.refresh_max.target` | Modo atual do monitor principal | Current mode of the primary display |
| `display.refresh_max.timeout` | A nova imagem não foi confirmada; o modo anterior foi restaurado. | The new image was not confirmed; the previous mode was restored. |
| `display.vrr.advice` | Revise as Configurações de gráficos do Windows e o painel oficial do fabricante; confirme o comportamento em uma captura do jogo. | Review Windows Graphics settings and the vendor control panel; confirm behavior in a game capture. |
| `display.vrr.detail` | A capacidade Adaptive-Sync foi confirmada e a configuração variável do Windows está desativada. Isso não confirma o estado de VRR dentro do jogo. | Adaptive-Sync capability was confirmed and the Windows variable refresh setting is off. This does not confirm VRR state inside the game. |
| `display.vrr.title` | VRR do Windows está desativado em um monitor compatível | Windows VRR is off on a confirmed compatible display |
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
| `explain.field.sources` | Outras fontes oficiais | Other official sources |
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
| `explain.kind.guide` | Guia | Guide |
| `explain.kind.metric` | Métrica | Metric |
| `explain.kind.repair` | Reparo | Repair |
| `explain.kind.tweak` | Ajuste | Tweak |
| `explain.listTitle` | Use --explicar <id> com um destes ids: | Use --explicar <id> with one of these ids: |
| `explain.localResult` | Resultado medido neste PC — {0}: FPS médio {1:+0.0;-0.0;0.0}%, 1% low {2:+0.0;-0.0;0.0}% em {3} ({4}) | Measured on this PC — {0}: average FPS {1:+0.0;-0.0;0.0}%, 1% low {2:+0.0;-0.0;0.0}% in {3} ({4}) |
| `explain.metricWhat` | Métrica de {0}: {1}, em {2}. | {0} metric: {1}, in {2}. |
| `explain.no` | não | no |
| `explain.noSource` | Este ajuste ainda não tem fonte oficial registrada no catálogo. | This tweak has no official source registered in the catalog yet. |
| `explain.osBuild` | {0} (build {1} ou mais nova) | {0} (build {1} or newer) |
| `explain.reversal.guide` | Este guia é somente informativo; nenhuma configuração foi alterada. | This guide is informational only; no settings were changed. |
| `explain.reversal.metric` | Não altera nada: é só leitura. | Changes nothing: read-only. |
| `explain.reversal.repair` | Menu Reverter tudo ou --reverter-tudo --confirmar. O reparo também faz backup: dá para voltar ao valor que estava antes dele. | Undo everything menu or --reverter-tudo --confirmar. The repair also makes a backup: you can go back to the value it had before. |
| `explain.reversal.tweak` | Menu Reverter tudo ou --reverter-tudo --confirmar. O backup feito antes de aplicar guarda o valor anterior de cada item acima e o restaura. | Undo everything menu or --reverter-tudo --confirmar. The backup made before applying keeps the previous value of each item above and restores it. |
| `explain.unknown` | Não existe ajuste, reparo, métrica ou guia com o id "{0}". | There is no tweak, repair, metric or guide with the id "{0}". |
| `explain.vrr.amd` | AMD: no AMD Software: Adrenalin Edition, abra Display/Tela e confira o estado e o nível do FreeSync. O perfil individual do jogo também pode controlar essa opção. | AMD: in AMD Software: Adrenalin Edition, open Display and check FreeSync status and tier. An individual game profile can also control this option. |
| `explain.vrr.category` | Monitor e apresentação | Display and presentation |
| `explain.vrr.compatibility` | Disponibilidade e nomes variam conforme monitor, GPU, conexão, driver e versão do painel do fabricante. | Availability and names vary by display, GPU, connection, driver and vendor control-panel version. |
| `explain.vrr.confirm` | A capacidade do monitor ou uma opção ligada no sistema não prova que o VRR está ativo dentro do jogo. Confira o indicador do fabricante ou valide durante uma captura compatível. | Display capability or an enabled system setting does not prove VRR is active in a game. Check the vendor indicator or validate during a compatible capture. |
| `explain.vrr.intel` | Intel: consulte Display/Tela no Intel Graphics Command Center e procure Adaptive Sync. A opção só aparece quando a tela e a plataforma oferecem suporte. | Intel: check Display in Intel Graphics Command Center for Adaptive Sync. The option appears only when the display and platform support it. |
| `explain.vrr.intro` | VRR (taxa de atualização variável) precisa de suporte e configuração compatíveis no monitor, no sistema, no driver e no jogo. | VRR (variable refresh rate) requires compatible support and settings on the display, in the operating system, in the driver and in the game. |
| `explain.vrr.name` | Guia de VRR por fabricante | Vendor VRR guide |
| `explain.vrr.nvidia` | NVIDIA: no Painel de Controle NVIDIA, abra Tela > Configurar G-SYNC e confira a opção e o modo para o monitor. O indicador G-SYNC do painel pode confirmar o estado durante um jogo. | NVIDIA: in NVIDIA Control Panel, open Display > Set up G-SYNC and check the option and mode for the display. The panel's G-SYNC indicator can confirm its state during a game. |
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
| `gain.badRounds` | O índice de ganho exige de {0} a {1} pares de rodadas; foram informados {2}. | The gain index requires {0} to {1} paired rounds; {2} were provided. |
| `gain.invalidRange` | Os valores da rodada excedem o intervalo numérico aceito para o índice. | The round values exceed the numeric range supported by the gain index. |
| `gain.invalidRound` | A rodada {0} não contém FPS médio, 1% low e latência de PC positivos e finitos nos dois lados. | Round {0} must contain positive, finite average FPS, 1% low, and PC latency on both sides. |
| `gain.reportPath` | Relatório: {0} | Report: {0} |
| `gain.stable` | Variação entre rodadas de {0:F2}% (limite de 3%). | Between-round variation is {0:F2}% (3% limit). |
| `gain.summaryTitle` | Índice de ganho composto deste PC | This PC's composite gain index |
| `gain.unavailable` | GN-01 e GN-02 indisponíveis: latência do PC faltando em pelo menos uma rodada. | GN-01 and GN-02 unavailable: PC latency is missing in at least one round. |
| `gain.unstable` | Resultado instável (variação de {0:F2}%). Repita a medição antes de tirar uma conclusão. | Unstable result ({0:F2}% variation). Repeat the measurement before drawing a conclusion. |
| `gain.unstableShort` | Instável; repita a medição | Unstable; repeat the measurement |
| `guardian.disabled` | desligado | off |
| `guardian.enabled` | ligado | on |
| `guardian.powerAc` | Tomada conectada: perfil de jogo retomado. | AC connected: game profile resumed. |
| `guardian.powerBattery` | Tomada removida: plano de jogo restaurado e EcoQoS econômico aplicado. | AC disconnected: game plan restored and economical EcoQoS applied. |
| `guardian.powerUnknown` | Fonte de energia não confirmada: o perfil de jogo não foi alterado. | Power source could not be confirmed: the game profile was not changed. |
| `guardian.stopped` | Process Guardian encerrado. Tudo restaurado. | Process Guardian stopped. All settings restored. |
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
| `gui.openReport` | Abrir relatório | Open report |
| `gui.openTerminal` | Abrir o terminal | Open the terminal |
| `gui.opinion.rating` | Sua nota (1 a 5) | Your rating (1 to 5) |
| `gui.opinion.save` | Salvar opinião | Save opinion |
| `gui.opinion.skip` | Pular | Skip |
| `gui.opinion.title` | Seu PC ficou melhor? | Did your PC feel better? |
| `gui.prove` | 5 · Provar | 5 · Prove |
| `gui.proveHint` | Provar ajustes mede antes × depois com estatística. Abre no terminal. | Prove tweaks measures before × after with statistics. Opens in the terminal. |
| `gui.reboot` | Reinicie o PC para concluir os ajustes que precisam de reinício. | Restart the PC to finish the tweaks that need a restart. |
| `gui.recommended` | 2 · Recomendado para o seu PC | 2 · Recommended for your PC |
| `gui.reportOpened` | Relatório aberto: {0}. | Report opened: {0}. |
| `gui.revertAll` | Reverter tudo | Revert everything |
| `gui.reverted` | Reversão concluída. Reinicie o PC. | Revert finished. Restart the PC. |
| `gui.review` | 3 · Revisar | 3 · Review |
| `gui.score` | Nota de saúde: {0}/100 | Health score: {0}/100 |
| `gui.screen.available` | Disponível | Available |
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
| `kernel.gamePlacementAdvice` | Repita a captura na mesma cena do jogo e confira o comportamento do Windows antes de considerar qualquer ajuste manual de afinidade. | Repeat the capture in the same game scene and review Windows behavior before considering any manual affinity change. |
| `kernel.gamePlacementClassPcore` | núcleos P | P-cores |
| `kernel.gamePlacementClassVcache` | CCD com maior cache L3 | CCD with the largest L3 cache |
| `kernel.gamePlacementDetail` | {0:0.0}% de {1:N0} entradas de contexto foram observadas fora do conjunto preferencial nesta captura. Isso descreve a amostra, não comprova perda de desempenho. | {0:0.0}% of {1:N0} context-switch entries were observed outside the preferred set in this capture. This describes the sample and does not prove a performance loss. |
| `kernel.gamePlacementECoreTitle` | Thread de {0} observada em núcleo E | A {0} thread was observed on an E-core |
| `kernel.gamePlacementGame` | Jogo | Game |
| `kernel.gamePlacementNoGames` | Nenhum evento de jogo conhecido apareceu nesta captura. | No known game process event appeared during this capture. |
| `kernel.gamePlacementObserved` | Distribuição observada na captura ({0}); a proporção conta trocas de contexto, não tempo de CPU. | Distribution observed during capture ({0}); the ratio counts context switches, not CPU time. |
| `kernel.gamePlacementOutside` | Fora do conjunto preferencial | Outside preferred set |
| `kernel.gamePlacementSwitches` | Trocas observadas | Observed switches |
| `kernel.gamePlacementUnavailable` | Distribuição de threads de jogos indisponível: não foi possível confirmar o modelo, a topologia ou eventos de jogos conhecidos. | Game thread placement is unavailable: the CPU model, topology, or known game events could not be confirmed. |
| `kernel.gamePlacementVcacheTitle` | Thread de {0} observada fora do CCD com maior cache L3 | A {0} thread was observed outside the CCD with the largest L3 cache |
| `kernel.scheduling` | Agendamento: uma thread pronta espera {0:0} µs (mediana) e {1:0} µs (p99) para rodar · {2:N0} trocas de núcleo por segundo. | Scheduling: a ready thread waits {0:0} µs (median) and {1:0} µs (p99) to run · {2:N0} core changes per second. |
| `kernel.threadSaturationAdvice` | Nesta cena, o limite provável está numa thread de CPU; ajustes gerais de sistema não removem um gargalo serial. Confirme com uma captura durante a partida. | In this scene, the likely limit is one CPU thread; general system tweaks do not remove a serial bottleneck. Confirm with a capture during gameplay. |
| `kernel.threadSaturationCpu` | CPU da thread | Thread CPU |
| `kernel.threadSaturationDetail` | A thread de jogo mais ocupada usou {0:0.0}% de um processador lógico em {1} intervalos completos da captura. O ETW não identifica se ela é a thread principal lógica do jogo. | The busiest game thread used {0:0.0}% of one logical processor across {1} complete intervals in this capture. ETW does not identify whether it is the game's logical main thread. |
| `kernel.threadSaturationObserved` | CPU estimada da thread de jogo mais ocupada; só intervalos completos dentro da captura entram na soma: | Estimated CPU share of the busiest game thread; only complete intervals inside the capture are counted: |
| `kernel.threadSaturationTitle` | Thread de jogo mais ocupada próxima do limite em {0} | Busiest game thread is near its limit in {0} |
| `kernel.threadSaturationUnavailable` | Indisponível: nenhum intervalo completo de um processo de jogo conhecido foi observado. | Unavailable: no complete interval from a known game process was observed. |
| `kernel.usb` | Controlador USB ({0}): DPC/ISR mais longa de {1:0} µs. | USB controller ({0}): longest DPC/ISR of {1:0} µs. |
| `lab.badRounds` | Use --rodadas com um número de 3 a 5. | Use --rodadas with a number from 3 to 5. |
| `lab.blocked` | Execução real e promoção para measured aguardam P-01 (VM) e P-03 (hardware). Nenhum ajuste foi aplicado. | Real execution and measured promotion await P-01 (VM) and P-03 (hardware). No tweak was applied. |
| `lab.missingGroup` | Informe --grupo com o grupo de ajustes a testar. | Pass --grupo with the tweak group to test. |
| `lab.missingScenario` | Informe --laboratorio com o ID de um cenário. | Pass --laboratorio with a scenario ID. |
| `lab.unknownScenario` | Cenário não encontrado: {0}. | Scenario not found: {0}. |
| `legacy.00243086c0efe43b` | Poucos quadros capturados. O jogo estava aberto e em foco? | Too few frames were captured. Was the game open and in focus? |
| `legacy.0183a42f202e621c` | Serviços de fabricantes sob demanda | Manufacturer services set to Manual |
| `legacy.01f943c9db0d60eb` | [grey]Para desfazer tudo: menu [[8]] Reverter / Backups.[/] | [grey]To undo everything: menu [[8]] Revert / Backups.[/] |
| `legacy.01ffe236fda9aac4` | No perfil do {0} no driver NVIDIA ({1}), o modo de energia fica em "Preferir desempenho máximo".  | In the NVIDIA driver profile for {0} ({1}), the power mode is set to "Prefer maximum performance".  |
| `legacy.022c667a66e3799e` | Latência de DPC/ISR por driver (µs, ETW) — 20 segundos | DPC/ISR latency per driver (μs, ETW) — 20 seconds |
| `legacy.02558433f085d1d4` | A opção "Taxa de atualização variável" leva o G-Sync/FreeSync a jogos que não suportam VRR sozinhos. | The "Variable refresh rate" setting enables G-Sync/FreeSync in games that do not support VRR on their own. |
| `legacy.02a59bf476f85195` | Apagar {0} de arquivos temporários? | Delete {0} temporary files? |
| `legacy.02b2f806816de881` | arquivo não encontrado | file not found |
| `legacy.02fa25c17bfce7d0` | [yellow]PresentMon não encontrado.[/] O pacote do NOVAIS boost traz o PresentMon {0} na pasta  | [yellow]PresentMon not found.[/] The NOVAIS boost package includes PresentMon {0} in the folder  |
| `legacy.03451f7ce50bf6ac` | O grupo {0} deu "{1}". Reverter só este grupo? | Group {0} returned "{1}". Revert this group only? |
| `legacy.03801ac4af4721a8` | Dia 1 de cada mês: diagnóstico salvo em relatório, reparo da imagem do Windows (DISM /RestoreHealth e sfc /scannow), limpeza de componentes e ponto de restauração. | On the first day of each month: save a diagnostic report, repair the Windows image (DISM /RestoreHealth and sfc /scannow), clean up components, and create a restore point. |
| `legacy.050ef5f75c481a5e` | Inicia o Process Guardian ao entrar no Windows (prioridades automáticas durante o jogo). | Starts Process Guardian when Windows starts (automatic process priorities while gaming). |
| `legacy.05307d9badef00bf` | [bold #C084FC]Nova versão disponível: {0}[/] [grey](você usa {1})[/] | [bold #C084FC]New version available: {0}[/] [grey](you are running {1})[/] |
| `legacy.05ce0bd5f4b730b3` | relativo. [bold]Nunca[/]: nome, e-mail, número de série, IP, nome do PC ou lista de programas. Detalhes em docs/PRIVACIDADE.md. | relative result. [bold]Never[/]: your name, email, serial number, IP address, PC name, or list of installed programs. See docs/PRIVACIDADE.md for details. |
| `legacy.05d2d34e44558bb5` | Causas comuns: overclock instável, driver com defeito, temperatura ou fonte. | Common causes include an unstable overclock, a faulty driver, high temperatures, or a failing power supply. |
| `legacy.05e4b91d48c03294` | Reaplicar otimizações | Reapply optimizations |
| `legacy.05f930d79e03e990` | Erro fatal de hardware (WHEA) nos últimos {0} dias: {1} | Fatal hardware error (WHEA) in the latest {0} days: {1} |
| `legacy.066e08a463e44792` | placa de vídeo (ajustes de CPU e de sistema ajudam pouco) | graphics card (CPU and system tweaks have little effect) |
| `legacy.06be50590821ecc5` | CPU · 1 núcleo (SHA-256) | CPU · 1 core (SHA-256) |
| `legacy.072f69c48c259f0f` | Memória do kernel alta: {0} no pool não paginado | High kernel memory usage: {0} in the nonpaged pool |
| `legacy.073fcfc331b6ec7f` | [bold] exemplo do envio [/] | [bold] sample submission [/] |
| `legacy.083046e3d1a07ea1` | Ajuste inválido em {0}. {1} | Invalid tweak in {0}. {1} |
| `legacy.09273a861536eab2` | [grey](o jogo precisa estar fechado; o arquivo inteiro vai para o backup)[/] | [grey](the game needs to be closed; the entire file goes to backup)[/] |
| `legacy.09aeeb32cc207e43` | o perfil deste hardware desaconselha este ajuste | this hardware profile recommends against this setting |
| `legacy.09cbf976f71cc10c` | Pacotes perdidos viram teleporte e tiros que não registram. | Packet loss causes teleporting and shots that do not register. |
| `legacy.09ce4e931779e6f6` | Revisar o perfil de cada jogo no driver NVIDIA (desempenho máximo só no jogo)? | Review the profile of each game on the NVIDIA driver (maximum performance only in the game)? |
| `legacy.0a4b14051d82d9ac` | Não foi possível bloquear o backup para escrita. Verifique se outra instância está alterando o sistema. | Could not lock the backup for writing. Check whether another instance is changing the system. |
| `legacy.0a9cc52ae8d22e22` | O Windows não informou o diretório ProgramData. | Windows did not provide the ProgramData directory. |
| `legacy.0a9e79c44a986b0d` | Erros de leitura não corrigidos: {0} ({1}) | Uncorrected read errors: {0} ({1}) |
| `legacy.0d36062f13c5fe91` | Interrupções por segundo | Interruptions per second |
| `legacy.0d8dfdd7594f2a67` | Perda de pacotes: {0:0.#}% | Packet loss: {0:0.#}% |
| `legacy.0d956d794f2af5fa` | Será trocado pelo plano NOVAIS boost na otimização. | It will be replaced by the NOVAIS boost plan in optimization. |
| `legacy.0da568a9aa10b04a` | A atualização só é aceita de https://github.com ou do endereço configurado em updates.manifestUrl. | Updates are accepted only from https://github.com or the address configured in updates.manifestUrl. |
| `legacy.0ec1fef0c106a0ef` | A assinatura digital (Authenticode) do arquivo baixado não é válida. Nada foi trocado. | The downloaded file's Authenticode signature is invalid. No files were changed. |
| `legacy.0ef4a7556bd8c832` | Reverter tudo | Revert all |
| `legacy.0f14b9970aa89793` | errorReports.endpoint precisa ser um endereço https. | errorReports.endpoint must be an https URL. |
| `legacy.0f67f54f587bac94` | Hive de registro desconhecido. | Unknown registry hive. |
| `legacy.0f9dafd88562642f` | Conexão dos monitores | Monitor connection |
| `legacy.0fc3b65de6af5190` | relógio de plataforma forçado, paginação desligada, serviços essenciais desativados, Defender e Windows Update  | forced platform clock, disabled paging file, disabled essential services, Defender and Windows Update  |
| `legacy.0fdb85f576cf86e3` | Reverta primeiro o ajuste mais recente ou escolha Reverter tudo. | Revert the most recent setting first or choose Revert All. |
| `legacy.10b90296e1754ee3` | confira os campos {0} de acordo com o schema. | check the {0} fields against the schema. |
| `legacy.10cdf8c45fd88909` | padrão do Windows | Windows default |
| `legacy.113d6cf01c570f0b` | RAM quase cheia: {0:0}% em uso | RAM nearly full: {0:0}% in use |
| `legacy.11c333d3315f5164` | Qual jogo? | Which game? |
| `legacy.11c5cb7b3d6b820c` | {0}: em notebook, menos linhas costuma ser o projeto do fabricante. | {0}: on laptops, fewer lanes are often part of the manufacturer's design. |
| `legacy.11dc2472827d5eb5` | Não foi possível reinstalar {0} pela Microsoft Store ({1}). Confira a internet e use Reverter tudo de novo; o backup continua guardado. | Could not reinstall {0} through Microsoft Store ({1}). Check your internet connection and run Revert all again; the backup is still available. |
| `legacy.11ea44b7ef2952ef` | Criado pelo NOVAIS boost. Removido ao reverter. | Created by NOVAIS boost. Removed when reverted. |
| `legacy.11fb3e2a78245b53` | Limpe a poeira, melhore a ventilação do gabinete e confira a curva das ventoinhas da GPU. | Clean the dust, improve the cabinet ventilation and check the curve of the GPU fans. |
| `legacy.12a3d88c43398173` | RAM em canal único (1 pente) | Single-channel RAM (1 stick) |
| `legacy.1328fb701a986b06` | {0}: DPC/ISR de até {1:0} µs | {0}: DPC/ISR up to {1:0} µs |
| `legacy.133532c55645fc85` | Afinidade de interrupções forçada em {0} dispositivo(s) | Forced interrupt affinity on {0} device(s) |
| `legacy.135001bf015cbe1f` | restaurar o padrão de | restore the default for |
| `legacy.136f1507e123ac7c` | Propriedades avançadas → "Buffers de recepção" no padrão do fabricante (512 ou mais). | Advanced properties → "Receive Buffers": use the manufacturer's default (512 or higher). |
| `legacy.1394bfb19202a841` | Abrir o último relatório | Open the latest report |
| `legacy.13fd1e56a441e01d` | Diagnóstico completo, somente leitura, sem administrador. | Full read-only diagnostic. Does not require administrator privileges. |
| `legacy.1461f201f197faa0` | [green]Versão anterior restaurada. Abra o NOVAIS boost de novo.[/] | [green]Previous version restored. Open NOVAIS boost again.[/] |
| `legacy.149f6125e8a63923` | Apagar também os backups, relatórios e logs em {0}? (sem eles, não dá para reverter depois) | Also delete the backups, reports, and logs in {0}? (You will not be able to roll back without them.) |
| `legacy.14d48c522a951d09` | Ao confirmar, mexa o mouse em círculos rápidos por 5 segundos. Começar? | When prompted, move the mouse in quick circles for 5 seconds. Start? |
| `legacy.1551648570b22d71` | Processador abaixo do clock base sob carga ({0:0}%) | Processor below base clock under load ({0:0}%) |
| `legacy.1706a8b467683dd9` | Não foi possível mudar a compressão de memória. Ela exige o serviço SysMain ligado  | Could not change memory compression. It requires the SysMain service to be enabled  |
| `legacy.1789f04e25a98d9a` | Outros ajustes foram aplicados depois deste grupo. Reverta-os primeiro ou escolha Reverter tudo. | Other settings were applied after this group. Revert them first or choose Revert All. |
| `legacy.1804f76f1701aefd` | Nenhum perfil do Firewall do Windows está habilitado. | No Windows Firewall profile is enabled. |
| `legacy.182923546df36791` | Relatórios de erro (arquivo) | Error reports (file) |
| `legacy.187ae0a5c2023bb5` | [bold #C084FC]Simulação[/] | [bold #C084FC]Simulation[/] |
| `legacy.187d2af2d0946c6f` | JSON inválido em {0} (linha {1}, campo {2}). | Invalid JSON in {0} (line {1}, field {2}). |
| `legacy.18c5f98858a8341d` | TRIM desligado com SSD instalado | TRIM off with SSD installed |
| `legacy.18eed32fc77357d9` | [green]Pronto. Agora é só apagar a pasta do NOVAIS boost.exe.[/] | [green]Done. You can now delete the NOVAIS boost.exe folder.[/] |
| `legacy.1935f2b2b811d650` | Plano de energia personalizado: {0} | Custom energy plan: {0} |
| `legacy.19580313a5afb5d0` | Polling medido: [bold]{0:0} Hz[/] (configuração provável: {1} Hz) ·  | Polling measured: [bold]{0:0} Hz[/] (probable configuration: {1} Hz) ·  |
| `legacy.1a7c95ece3f085e7` | Mesmo sem limite do firmware, a CPU não chegou ao clock base com todos os núcleos em uso. | Even without a firmware limit, the CPU did not reach its base clock with all cores in use. |
| `legacy.1ab5bcb96aac1c90` | {0} a {1}% de uso está no limite de energia. É comum em GPUs modernas, mas fontes fracas ou cabos adaptados pioram. | {0} at {1}% usage is power-limited. This is common on modern GPUs, but an undersized power supply or adapter cables can make it worse. |
| `legacy.1b45a7b47ac7a5e0` | Os E-cores estão muito ocupados enquanto os P-cores estão relativamente livres. | E-cores are heavily loaded while P-cores are relatively idle. |
| `legacy.1b8905046a285cc2` | Há atualizações do Windows pendentes. | There are pending Windows updates. |
| `legacy.1b9ac73a823b3de7` | {0} livres de {1} ({2:0}%) | {0} free {1} ({2:0}%) |
| `legacy.1bc1a64de4e89f48` | Achar o DNS mais rápido | Find the fastest DNS |
| `legacy.1c4dbd4e1f8a225f` | Confirmação de reinício saudável | Healthy reboot confirmation |
| `legacy.1cb9b6291c80f732` | Nenhum driver do controlador de armazenamento foi identificado. | No storage controller driver was identified. |
| `legacy.1cf61598d1425b4e` | Médio. Um arquivo malicioso colocado nessas pastas não seria verificado ao abrir. Só use com jogos de lojas oficiais. | Medium risk. A malicious file in these folders would not be scanned when opened. Use only with games from official stores. |
| `legacy.1d3c705b92163bfb` | Com poucos buffers, rajadas de pacotes podem ser descartadas. | With too few buffers, bursts of network packets can be dropped. |
| `legacy.1d3fd9adaed31d59` | Sem o cache, gravações pequenas ficam bem mais lentas. | Without the cache, small write operations are much slower. |
| `legacy.1e0e6be9e194d5e4` | Inicialização rápida ligada | Fast startup is enabled |
| `legacy.1e5d35a485f9e76f` | Mouse no mesmo controlador USB que {0} | Mouse on the same USB controller as {0} |
| `legacy.1ec93640eeb1ae84` | [bold]Drivers com a DPC/ISR mais longa[/] | [bold]Drivers with the longest DPC/ISR[/] |
| `legacy.202560562bc39631` | {0} não existe mais. | {0} no longer exists. |
| `legacy.2062e8000815504b` | {0} está usando menos linhas PCIe do que suporta. Causas comuns: slot errado, riser, sujeira no contato ou M.2 dividindo as linhas. | {0} is using fewer PCIe lines than it supports. Common causes: wrong slot, riser, contact dirt or M.2 dividing the lines. |
| `legacy.208657a66c68beca` | Prioridade de rede (QoS) para os jogos | Network priority (QoS) for games |
| `legacy.20c16edad0be020f` | [grey]Nenhum relatório ainda. Rode "Provar ajustes" para gerar um.[/] | [grey]No report yet. Run "Prove tweaks" to generate one.[/] |
| `legacy.20f79ccfbd71ca48` | Use 2 pentes iguais nos slots indicados pelo manual da placa-mãe (geralmente A2 e B2). | Use two matching memory sticks in the slots specified in the motherboard manual (usually A2 and B2). |
| `legacy.21a47dde8d3ae108` | [bold #C084FC]Base anônima de resultados (opcional)[/] | [bold #C084FC]Anonymous results database (optional)[/] |
| `legacy.21b2152952928302` | A tela interna está ligada diretamente à GPU dedicada. | The internal display is connected directly to the dedicated GPU. |
| `legacy.22bcab30323f2d8c` | Não foi possível criar a chave {0}. | Could not create registry key {0}. |
| `legacy.22f06326c10180c9` | Compressão de memória | Memory compression |
| `legacy.236aae8deedcc256` | Log do Sistema: WHEA-Logger 17/18/19/47, WER-SystemErrorReporting 1001, Kernel-Power 41, Display 4101, nvlddmkm 13/14/153, %SystemRoot%\Minidump | System log: WHEA-Logger 17/18/19/47, WER-SystemErrorReporting 1001, Kernel-Power 41, Display 4101, nvlddmkm 13/14/153, %SystemRoot%\Minidump |
| `legacy.236c4ab3db61ab18` | Mantenha backup em dia. | Keep backups up to date. |
| `legacy.240e8af869925742` | jogo em execução | game running |
| `legacy.240e91ea30342208` | GPU integrada ativa junto com a {0} | Integrated GPU is active alongside {0} |
| `legacy.2429a6859ef9f881` | clique até a tela {0:0.0} ms | click-to-display latency {0:0.0} ms |
| `legacy.24820b215a84424a` | Comparar capturas avulsas antes × depois | Compare individual captures before × after |
| `legacy.249a65946b682587` | padrão do driver | driver default |
| `legacy.24a8279a735a086a` | [grey]Não foi possível ler: {0}[/] | [grey]Could not read: {0}[/] |
| `legacy.2512dab55d18ff0f` | {0} sem Resizable BAR/SAM ativo. | {0} does not have Resizable BAR/SAM enabled. |
| `legacy.259cabb3e377e8b0` | [bold] Carga de DPC/ISR (%) [/] | [bold] DPC/ISR load (%) [/] |
| `legacy.259db485cf3d0eb1` | Configurações > Sistema > Sobre > Configurações avançadas > Desempenho > Memória virtual: "Gerenciar automaticamente". | Settings > System > About > Advanced Settings > Performance > Virtual Memory: "Auto-Manage". |
| `legacy.2675563ea1a785ad` | {0} [grey]({1} ajuste(s))[/] | {0} [grey]({1} adjustment(s))[/] |
| `legacy.276d66d1fcda45a2` | Ativar todas | Enable all |
| `legacy.2790fc207b839299` | Ative XMP (Intel) ou EXPO (AMD) na BIOS. | Enable XMP (Intel) or EXPO (AMD) in the BIOS. |
| `legacy.2873f8daaccb2ded` | Revisar e restaurar o padrão do Windows nesses itens? | Review these items and restore the Windows defaults? |
| `legacy.28848e4144731a67` | Teste rápido de gargalo (NOVAIS boost) | Quick bottleneck test (NOVAIS boost) |
| `legacy.288ede0988fad61c` | [grey]Acima de 1.000 Hz a medição por mensagens do Windows pode ficar abaixo do real; compare com o software do mouse.[/] | [grey]Above 1,000 Hz, Windows message-based measurements may read lower than the actual rate. Compare with the mouse software.[/] |
| `legacy.289afe82a0571a85` | Processador limitado sob carga: limite de desempenho em {0:0}% | Processor limited under load: performance limit at {0:0}% |
| `legacy.2945bd8d9b3e5f3d` | MSFT_StorageReliabilityCounter (temperatura, desgaste, erros), IOCTL_DISK_GET_CACHE_INFORMATION | MSFT_StorageReliabilityCounter (temperature, wear, errors), IOCTL_DISK_GET_CACHE_INFORMATION |
| `legacy.298dbc74ad33ec62` | C-states profundos coincidem com latência DPC elevada. | Deep C-states coincide with high DPC latency. |
| `legacy.29a8d9b67c670cef` | Simulando os ajustes... | Simulating the adjustments... |
| `legacy.2a74b5ff8bf5ed95` | [yellow]Não foi possível abrir o relatório: {0}[/] | [yellow] Could not open report: {0}[/] |
| `legacy.2acd89547c598489` | [grey]Dica: com `guardian.obsCpuSets: true` em settings.json, o Guardian põe o OBS nos E-cores / no CCD sem V-Cache  | [grey]Tip: with `guardian.obsCpuSets: true` in settings.json, the Guardian puts the OBS in the E-cores / in the CCD without V-Cache  |
| `legacy.2ad4e38ec360e93b` | Reinicie o PC pelo menos uma vez por semana. | Restart the PC at least once a week. |
| `legacy.2b35cdd926a43909` | Backup ativo: {0} | Active backup: {0} |
| `legacy.2bea22daf8ef3312` | Inicialização rápida | Fast startup |
| `legacy.2bee406479aec915` | Deixe a paginação gerenciada pelo sistema no SSD do Windows. | Keep the paging file system-managed on the Windows SSD. |
| `legacy.2c8e166e025377b3` | Jogos e OBS sempre na GPU dedicada | Games and OBS always use the dedicated GPU |
| `legacy.2c90802be8ab8633` | NVENC AV1 (YouTube) ou NVENC H.264 (Twitch), preset P5/P6, sem impacto perceptível no FPS. | NVENC AV1 (YouTube) or NVENC H.264 (Twitch), preset P5/P6, without noticeable impact on FPS. |
| `legacy.2ce55618dd3afdb6` | Resolução do timer | Timer resolution |
| `legacy.2cee28b6ce3558de` | Baixo. O som fica "cru", como o jogo o gerou. | Low impact. Audio is left unprocessed, just as the game produced it. |
| `legacy.2e0908fa8ec7c293` | Feche o jogo antes ({0} está aberto): ele regrava a configuração ao fechar. | Close the game first ({0} is running); it rewrites its configuration when it exits. |
| `legacy.2e28b18411a8e628` | Será desligada na otimização universal. | It will be shut down in universal optimization. |
| `legacy.2e7a1b43747ac718` | Valor de registro inválido para o tipo {0}. | Invalid registry value for type {0}. |
| `legacy.2ed70bff2e7e209f` | Conectado só por Wi-Fi | Connected over Wi-Fi only |
| `legacy.2f0c8921193aa4f1` | Antivírus: {0} | Antivirus: {0} |
| `legacy.2f440945525e0105` | adicionar o jogo ao perfil nas | add the game to the profile in |
| `legacy.2f89b3106df54f49` | Conta do Windows não identificada. | Windows account not identified. |
| `legacy.2fa261d907c47804` | A prioridade do jogo deve ser AboveNormal ou High. | Game priority must be AboveNormal or High. |
| `legacy.2ff5e17c272cbd5f` | [green]Atualizado. Feche e abra o NOVAIS boost de novo. Para voltar: --voltar-versao.[/] | [green]Update complete. Close and reopen NOVAIS boost. To roll back, run --voltar-versao.[/] |
| `legacy.301a4b0e6d41f1ea` | {0} não negociou 1 Gbps. | {0} did not negotiate 1 Gbps. |
| `legacy.30b20ebae0b10263` | Sem Receive Side Scaling, todo o tráfego de rede é processado num único núcleo, que também atende o jogo. | Without Receive Side Scaling, one CPU core processes all network traffic while also handling the game. |
| `legacy.31181a41c623760b` | frequência: {0:0}% da máxima | frequency: {0:0}% of maximum |
| `legacy.312708b52d0b1b34` | latência do PC {0:0.0} ms | PC latency {0:0.0} ms |
| `legacy.31e238f7af763ee9` | Prioridade do jogo: [bold]{0}[/]  | Game priority: [bold]{0}[/]  |
| `legacy.320c4cb967b2e7db` | [bold]Maiores consumidores de RAM[/] | [bold]Most RAM consumers[/] |
| `legacy.32820dcf03c9d87e` | Informado pelo usuário (settings.json: pc.psuWatts) | User-provided value (settings.json: pc.psuWatts) |
| `legacy.32cdce886b3567a1` | Recurso de catálogo ausente: {0}. | Missing catalog resource: {0}. |
| `legacy.33752064e7c4504c` | [grey]A pasta será apagada quando o programa fechar.[/] | [grey]The folder will be deleted when the app closes.[/] |
| `legacy.33ae31fdb76f0ab0` | Ganho real em {0} classe(s); são necessárias pelo menos 2. | Real gain in {0} class(es); at least 2 are required. |
| `legacy.3405f058de9d1006` | [bold yellow]Encontramos {0} alteração(ões) de outros otimizadores ou pacotes de FPS:[/] | [bold yellow]Found {0} change(s) from other optimizers or FPS packs:[/] |
| `legacy.3439641f91c5dd31` | Função NVAPI 0x{0:X8} indisponível neste driver. | NVAPI function 0x{0:X8} is unavailable in this driver. |
| `legacy.345c89710ca91e0d` | Testar o processador sob carga por 20 s? (usa 100% da CPU; feche jogos e programas pesados antes) | Test the processor under full load for 20 seconds? (uses 100% CPU; close games and other demanding apps first) |
| `legacy.359db0bc70a48008` | Arquivo: {0}. O arquivo inteiro é copiado para o backup antes da primeira mudança. | File: {0}. The entire file is copied to the backup before the first change. |
| `legacy.35e33e4cabde6486` | Cache do Battle.net | Battle.net cache |
| `legacy.35eb87b694e9d8b6` | O Windows reiniciou o driver da GPU (TDR). Isso aparece como tela preta ou travada de alguns segundos, ou o jogo fechando. | Windows restarted the graphics driver (TDR). This can cause a black screen, a brief freeze, or the game to close. |
| `legacy.35f0da8170dc4852` | Roda o Process Guardian (usado pela tarefa de logon). | Run Process Guardian (used by the logon task). |
| `legacy.36ab525b802a57b7` | Cada lado precisa de pelo menos uma rodada. | Each side needs at least one round. |
| `legacy.37a752381ee5d02c` | Sem paginação, jogos e programas fecham sozinhos quando a RAM enche, mesmo com memória sobrando para o Windows. | Without a paging file, games and apps may close when RAM fills, even if Windows still has some memory available. |
| `legacy.37f95635a0d3d7b2` | Ver exatamente o que seria enviado deste PC? | See exactly what would be sent from this PC? |
| `legacy.38e24898a3608d5f` | [grey]Durante o jogo, o Guardian baixa a prioridade destes programas automaticamente.[/] | [grey]During the game, Guardian automatically lowers the priority of these programs. [/] |
| `legacy.38e69e7cb64b3a81` | Teste de rede semanal | Weekly network test |
| `legacy.38efcd46a7caa862` | O Windows não confirmou um ponto de restauração utilizável. Verifique a Proteção do Sistema. | Windows did not confirm a usable restore point. Check System Protection. |
| `legacy.39022639effb7d5b` | Alerta acima de {0:0} µs, crítico acima de {1:0} µs.[/] | Alert above {0:0} μs, critical above {1:0} μs.[/] |
| `legacy.390e89220c3954b1` | <li>Gargalo no jogo: {0}</li>  | <li>In-game bottleneck: {0}</li>  |
| `legacy.3a8641cabe5e95f9` | O catálogo contém identificadores de ajuste repetidos. | The catalog contains duplicate tweak IDs. |
| `legacy.3be18175e952ef5c` | Nenhum. Roteadores sem QoS ignoram a marcação. | None. Routers without QoS ignore this marking. |
| `legacy.3c2def5fa1c317d7` | A atualização automática só funciona na versão publicada (NOVAIS boost.exe). | Automatic updates work only in the published build (NOVAIS boost.exe). |
| `legacy.3c5179d6681bb3df` | Dispositivos estão gerando interrupções demais. | Devices are generating too many interrupts. |
| `legacy.3c886f39204cdaf0` | Fechar {0} programa(s)? Trabalho não salvo neles será perdido. | Close {0} program(s)? Unsaved work in them will be lost. |
| `legacy.3cc21982df542139` | PCIe da GPU | GPU PCIe |
| `legacy.3d37efcdcb0d6b04` | Ative SQM/QoS (Smart Queue) no roteador ou limite a banda de downloads. | Enable SQM/QoS (Smart Queue) on your router or limit download bandwidth. |
| `legacy.3d54d628c692c165` | Cache de gravação desligado: {0} | Recording cache off: {0} |
| `legacy.3d640b6b138ba360` | Falha ao {0} configurações do driver NVIDIA (NVAPI {1}). | Failed to {0} NVIDIA driver settings (NVAPI {1}). |
| `legacy.3d9adeff67205c49` | Com um único pente a memória trabalha em single channel, o que derruba o FPS em jogos competitivos. | With one memory stick, RAM runs in single-channel mode, which can reduce FPS in competitive games. |
| `legacy.3db13833a31c64f7` | Descartar o teste | Discard the test |
| `legacy.3dfba10ff65e7e11` | Carga de interrupções (ISR) alta (% da CPU): média {0:0.0}% (pico {1:0.0}%) | High interrupt load (ISR) (% CPU): average {0:0.0}% (peak {1:0.0}%) |
| `legacy.3fa1e595cd22adf2` | Carga de DPC alta (% da CPU): média {0:0.0}% (pico {1:0.0}%) | High DPC load (% CPU): average {0:0.0}% (peak {1:0.0}%) |
| `legacy.3fc99f5ac0dffab6` | Falha ao iniciar {0}. | Failed to start {0}. |
| `legacy.400e709b20065a73` | Feche os programas listados ou use o Process Guardian para identificar consumo inútil. | Close the listed programs or use Process Guardian to identify useless consumption. |
| `legacy.401d8d0721d50909` | [yellow]Você está no Wi-Fi. Para jogar competitivo, use cabo.[/] | [yellow] You're on Wi-Fi. To play competitive, use cable. [/] |
| `legacy.407af154526e0203` | O reparo {0} precisa da categoria "{1}" e de um id começando com "repair-". | Repair {0} must use category "{1}" and an ID beginning with "repair-". |
| `legacy.410c36f901ee93ba` | Faça backup dos seus arquivos agora e planeje a troca do disco. | Back up your files now and plan the disk exchange. |
| `legacy.41253288953d1012` | Despejos da Steam | Steam crash dumps |
| `legacy.41abfed1fa7ed995` | Verifique no site da fabricante se há uma versão mais nova. | Check the manufacturer's website for a newer version. |
| `legacy.41ecee1da585c98f` | O ping dispara quando alguém usa a internet (download, stream, atualização). | Ping spikes when someone uses the internet (downloads, streaming, or updates). |
| `legacy.421550717afb9338` | O PresentMon não terminou no tempo esperado. | PresentMon did not finish within the expected time. |
| `legacy.428031bc71597e02` | Analisando hardware, dispositivos e jogos... | Analyzing hardware, devices and games... |
| `legacy.42addd3223c2a075` | dia {0} às {1:HH\:mm} | day {0} at {1:HH\:mm} |
| `legacy.432635e6211d5b6c` | [yellow]Nenhum ajuste foi aplicado; não há o que comparar.[/] O "antes" continua salvo. | [yellow]No settings were applied, so there is nothing to compare.[/] The "before" results are still saved. |
| `legacy.4388da8b808e734d` | Altera o arquivo de configuração do jogo: {0}. {1}  | Changes the game configuration file: {0}. {1}  |
| `legacy.43aa61543fea76f7` | Sem TRIM o SSD perde velocidade de escrita com o tempo e se desgasta mais. | Without TRIM the SSD loses writing speed over time and wears out more. |
| `legacy.43db6cba3088d679` | Desinstalar o NOVAIS boost (desfaz tudo e remove tarefas, perfis e plano de energia) | Uninstall NOVAIS boost (undo everything and remove tasks, profiles and power plan) |
| `legacy.444bf3e9d7225653` | Propriedades avançadas (*ReceiveBuffers) | Advanced properties (*ReceiveBuffers) |
| `legacy.448594465fd3d2d9` | não existe | does not exist |
| `legacy.44a77f420f9fe419` | [grey]Nenhum backup ativo para esta conta.[/] | [grey]There is no active backup for this account.[/] |
| `legacy.44aaa9aee1aa85f3` | Teste de ping, jitter, perda e bufferbloat (~30 s, usa a internet) | Ping test, jitter, loss and bufferbloat (~30 s, uses the internet) |
| `legacy.45039ca1d52e2009` | Notebook na bateria | Laptop running on battery |
| `legacy.4510638d23a2ef02` | Backup inválido em {0}. | Invalid backup at {0}. |
| `legacy.455a5fbd4d568dd2` | [grey]Teste pausado. Continue depois em Benchmark → Provar ajustes.[/] | [grey]Test paused. Resume it later from Benchmark → Run an A/B test.[/] |
| `legacy.458187586441d03e` | Abre o menu (pede administrador). | Opens the menu (requires administrator rights). |
| `legacy.46651e45a5ba5da4` | Nível 1 · Seguro — para qualquer PC | Level 1 · Safe — for any PC |
| `legacy.46c0552773aa74e0` | Baixo. O adaptador é reiniciado no próximo boot. | Low impact. The adapter is reset on the next boot. |
| `legacy.46c569f0bee960f9` | Monitor por HDMI limitado a {0} Hz | Monitor over HDMI is limited to {0} Hz |
| `legacy.46c941b474f50b43` | SSD perto do fim da vida útil: {0} ({1}% usado) | SSD near end of service life: {0} ({1}% used) |
| `legacy.46d1ec79ae6a5efa` | Será ajustado na otimização universal. | It will be adjusted in universal optimization. |
| `legacy.4738adbd39f98f67` | A chave {0} aparece {1} vezes no arquivo; nada foi alterado. | Key {0} appears {1} times in the file; no changes were made. |
| `legacy.4766c86e4a993a0e` | {0}   {1}   {2}   [grey]ou o número para ligar/desligar[/]   {3} | {0} {1} {2} [grey]or the number to turn on/off[/] {3} |
| `legacy.4885a174fe36c474` | Win32_VideoController, registro da classe de vídeo, nvidia-smi (BAR1) | Win32_VideoController, video class registry, nvidia-smi (BAR1) |
| `legacy.49be8ce8397229c2` | Polling do mouse instável ({0:0}% estável a ~{1} Hz) | Unstable mouse polling ({0:0}% stable at ~{1} Hz) |
| `legacy.49c3ff9d0cca2753` | {0}. Normalmente é coisa de outro otimizador ou guia. | {0}. It's usually something from another optimizer or guide. |
| `legacy.49f354cce023d4ec` | NVENC H.264, preset P5. Evite x264 na CPU durante o jogo. | NVENC H.264, preset P5. Avoid x264 on CPU during the game. |
| `legacy.4a5ae11110a2f745` | Abrir o relatório? | Open the report? |
| `legacy.4a6f7822245a36d8` | Nenhum. Os programas continuam instalados. | None. The programs remain installed. |
| `legacy.4aa71d993b6937ea` | O que faz | What it does |
| `legacy.4b1c7fc45fc7a5ec` | [green]Nenhum driver passou de 500 µs: latência de DPC/ISR saudável.[/] | [green]No driver has passed 500 μs: healthy DPC/ISR latency. [/] |
| `legacy.4b4843ce091161e4` | [yellow]Este grupo só vale depois de reiniciar.[/] Reinicie o PC e volte em  | [yellow]This group takes effect only after a restart.[/] Restart your PC and return to  |
| `legacy.4b6c659afbd0c566` | Teste em andamento: [bold]{0}[/] em {1}  | Test in progress: [bold]{0}[/] on {1}  |
| `legacy.4ba2606f69888b45` |  O estado exato do perfil não é exposto por API pública. |  The exact profile state is not exposed through a public API. |
| `legacy.4bfd0edc19998e57` | Atualize a BIOS da placa-mãe para uma versão com o microcódigo {0} ou mais novo e use as "Intel Default Settings". | Update the BIOS of the motherboard to a version with the microcode {0} or newer and use the "Intel Default Settings". |
| `legacy.4c0f94855a40ecce` | O Modo de Jogo dá prioridade ao jogo e segura o Windows Update durante a partida. | Game Mode gives priority to the game and holds Windows Update during the match. |
| `legacy.4c2cd44c268ee88a` | Desempenho médio: {0:0}% do clock base. | Average performance: {0:0}% of base clock. |
| `legacy.4ca145799f842703` | Se o monitor suporta mais Hz, use um cabo DisplayPort (ou HDMI 2.1 certificado) e escolha a taxa máxima nas Configurações de tela. | If your monitor supports a higher refresh rate, use DisplayPort (or a certified HDMI 2.1 cable) and select the maximum rate in Display settings. |
| `legacy.4cb1ec7fff27da94` | Wi-Fi tem mais ping, jitter e perda de pacote que cabo. | Wi-Fi usually has higher ping, more jitter, and more packet loss than a wired connection. |
| `legacy.4ce6472a25a08a30` | App da Store {0} | Store app {0} |
| `legacy.4d492f74ccf59235` | Sem resultado para enviar. | No result to submit. |
| `legacy.4d6f785726d3f631` | [green]O processador manteve o desempenho sob carga.[/] | [green]The CPU maintained its performance under load.[/] |
| `legacy.4db305f5d1b76b16` | [yellow]máquina virtual[/] | [yellow]virtual machine[/] |
| `legacy.4e27284506567129` | NVIDIA: {0} em desempenho máximo | NVIDIA: {0} maximum performance |
| `legacy.4e3745f4e51531d1` | Rodadas por lado ({0} a {1}, padrão {2}):  | Rounds per side ({0} to {1}, default {2}):  |
| `legacy.4e43202a17175887` | Jogo fechado. Prioridades, modo eficiência, núcleos e plano de energia restaurados. | Game closed. Priorities, efficiency mode, CPU core assignments, and the power plan were restored. |
| `legacy.4e93bf320348ba84` | Tipo de registro sem suporte para backup em {0} [{1}]. | Registry type is not supported for backup at {0} [{1}]. |
| `legacy.503d095d7c78d3bd` | O uso da VRAM ultrapassou o orçamento informado pelo DXGI. | VRAM usage exceeded the budget reported by DXGI. |
| `legacy.503ffbd4c08fba1b` | {0} não foi configurado. | {0} was not configured. |
| `legacy.507122efa158f10a` | Medindo a latência até os servidores... | Measuring latency to servers... |
| `legacy.507c39a9c76a8ed8` | Monitor a {0} Hz, mas suporta {1} Hz | Monitor runs at {0} Hz but supports {1} Hz |
| `legacy.5088dbdc0a8e58ce` | Uma leitura térmica alta em repouso ou durante a coleta pode reduzir o clock sob carga. | High thermal reading at rest or during collection can reduce the clock under load. |
| `legacy.50a0569147a65747` | Cache de shader NVIDIA (GL) | NVIDIA Shader Cache (GL) |
| `legacy.50b5208f7e5435a3` | Plano de energia {0} | Power plan {0} |
| `legacy.50c3921aa87d342d` | Use uma base ventilada, limpe as saídas e confira o modo térmico oficial do fabricante; confirme com um teste sob carga. | Use a cooling pad, clear the vents, and check the manufacturer's official thermal mode. Verify the result with a load test. |
| `legacy.50c40dce72c90030` | Para achar o culpado de travadas, deixe tocando um vídeo ou o jogo aberto durante a gravação. | To identify the cause of stutter, keep a video playing or leave the game open during the capture. |
| `legacy.50df131569796797` | Ponto de restauração criado: {0}. | Restore point created: {0}. |
| `legacy.5122cb3af8d81305` | [bold] Hardware detectado [/] | [bold] Detected hardware [/] |
| `legacy.5154241116cc7441` | Microcódigo da CPU desatualizado: 0x{0:X} ({1} 0x{2:X}) | Out-of-date CPU Microcode: 0x{0:X} ({1} 0x{2:X}) |
| `legacy.51cabca39ea74183` | Teste rápido de gargalo: CPU, memória e disco — 30 segundos | Quick bottleneck test: CPU, memory and disk — 30 seconds |
| `legacy.52ed449296cc5176` | O NVMe carrega mapas e texturas mais rápido que o SSD SATA (menos travada ao entrar na partida). | An NVMe drive loads maps and textures faster than a SATA SSD, reducing stutters when joining a match. |
| `legacy.5377829e0af4751d` | Gravando DPC/ISR por driver (20 s)... | Recording DPC/ISR by driver (20 s)... |
| `legacy.538cb1e81bd9d9b1` | [green]Nada a fazer: tudo já está aplicado.[/] | [green]Nothing to do: everything is already applied.[/] |
| `legacy.53a6a19e409c997a` | Placa de rede sem economia de energia | Network adapter with power saving disabled |
| `legacy.53c5a29edb6d575b` | Outro otimizador instalado: {0} | Another optimizer is installed: {0} |
| `legacy.53f746fc697e3749` | [bold]antes[/], aplicar [bold]um grupo[/] de ajustes, reiniciar se precisar e repetir as rodadas [bold]depois[/].  | [bold]before[/], apply [bold]one group[/] of settings, restart if needed, and repeat the rounds [bold]after[/].  |
| `legacy.5404f126cd9520be` | O serviço {0} está desativado. Ele é necessário para o Windows funcionar direito  | Service {0} is disabled. It is required for Windows to work properly  |
| `legacy.5412f29f5dbfda59` | Desfaz tudo sem perguntas (para testes em VM). | Undo everything without questions (for VM tests). |
| `legacy.545b1272d5dc5ba3` | ({0}/{1} antes, {2}/{3} depois). | ({0}/{1} before, {2}/{3} after). |
| `legacy.548d62a1c0c7a85f` | Protege o sistema, mas custa alguns % de FPS. | Protects the system but costs some % of FPS. |
| `legacy.54fb28ca7d5403ad` | {0} espera um número. | {0} expects a number. |
| `legacy.55538dc76e5cf14e` | Entendi os riscos. Continuar? | I understand the risks. Continue? |
| `legacy.56185270f1e2da7b` | Quando a RAM enche, o Windows usa o disco da paginação. No HD isso trava o jogo. | When RAM is full, Windows uses the paging file. On a hard drive, this can make the game freeze. |
| `legacy.563f4be964ba2263` | O fabricante garante a gravação até 100%. Depois disso, o SSD pode virar somente leitura ou perder dados. | The drive's rated write endurance has reached 100%. The SSD may become read-only or lose data after that point. |
| `legacy.565c0632a1afbd7e` | Mova o jogo para o SSD pelo próprio launcher (Steam: Propriedades > Arquivos instalados > Mover). | Move the game to SSD by the launcher itself (Steam: Properties > Files installed > Move). |
| `legacy.57790f5280592be7` | Pouca memória livre para jogos. | Little free memory for games. |
| `legacy.57c84ceb7291e869` | Tela interna ligada à GPU integrada | Internal screen connected to integrated GPU |
| `legacy.57d3491904cdab89` | Dentro do ruído | Within measurement noise |
| `legacy.584dfa0e55ab809c` | Ative o modo MSI (nível Competitivo) e atualize os drivers. | Enable MSI mode (Competitive level) and update the drivers. |
| `legacy.585e5e0d69fd5ae9` | Também limitar o FPS pelo driver para o G-Sync ({0} Hz)? Só para jogos sem limite próprio | Also cap FPS in the driver for G-Sync ({0} Hz)? Only for games without their own limit |
| `legacy.5864d19c129a0e83` | Atualize pelo AMD Software ou em amd.com/support. | Update using AMD Software or download drivers from amd.com/support. |
| `legacy.588beca14fc029cc` | {0} (tamanho do sistema) | {0} (system-managed size) |
| `legacy.592b04a21bea6c77` | não instalado | not installed |
| `legacy.59e1a39bcec87627` | A pasta de dados {0} precisa ter acesso restrito a Administradores e SYSTEM. | Data folder {0} must be restricted to Administrators and SYSTEM. |
| `legacy.5b2d11de3bc2045f` | [green]Nenhum processo desnecessário conhecido está rodando.[/] | [green]No known unnecessary processes are running.[/] |
| `legacy.5b4be28fecb2968c` | o mesmo alvo aparece mais de uma vez. | the same target appears more than once. |
| `legacy.5c9feea728631a2b` | Intervalos irregulares entre os relatórios do mouse viram mira "pulando". | Irregular intervals between mouse reports can make the aim feel jumpy. |
| `legacy.5ca4b8d7fbb6e0ce` | Apaga o arquivo hiberfil.sys | Deletes the hiberfil.sys file |
| `legacy.5cb08942b6011228` | Desfazer todos os ajustes antes (Reverter tudo)? Recomendado. | Undo all settings first (Revert All)? Recommended. |
| `legacy.5cc3a71e5c975239` | Jogo em SSD SATA com um NVMe disponível: {0} | SATA SSD game with an NVMe available: {0} |
| `legacy.5cc92b80dc11ecf2` | Use o plano de energia NOVAIS boost ou Alto desempenho e confira se o estado mínimo/máximo do processador não está reduzido. | Use the NOVAIS boost or High performance power plan and check that the minimum/maximum processor state is not reduced. |
| `legacy.5ce7359c03338019` | O Process Guardian já está rodando. | Process Guardian is already running. |
| `legacy.5d0c6b2b876355f0` | Programas que abrem com o Windows | Programs that open with Windows |
| `legacy.5d7e1aa7969bcba5` | padrão do perfil | profile default |
| `legacy.5da406102630ae66` | limite de desempenho mínimo: [bold]{0:0}%[/] ·  | minimum performance limit: [bold]{0:0}%[/] ·  |
| `legacy.5de001a8886d70ba` | Provar ajustes: teste A/B com estatística (antes × depois de um grupo) | Prove tweaks: statistical A/B test (before × after a group) |
| `legacy.5ded3a7b9463f7c6` | Arquivo de paginação desligado | Paging file is disabled |
| `legacy.5e9f19b9877baa9d` | Desativar programas na inicialização | Disable programs on startup |
| `legacy.5ec07239167f3a0c` | [green]Nenhum problema encontrado.[/] | [green]No problems found.[/] |
| `legacy.5f0f17778d63f173` | presente ({0} configurações) | present ({0} settings) |
| `legacy.5f2e20a99370d4cb` | [green]Grupo revertido.[/] Reinicie o PC se algum ajuste do grupo pedia reinício. | [green]Group reverted.[/] Restart your PC if any setting in the group required a restart. |
| `legacy.5f3b6a7627ce8c4c` | Placa de vídeo em PCIe x{0} (suporta x{1}) | Video card in PCIe x{0} (support x{1}) |
| `legacy.5fc758ce44c72769` | [green]Seu DNS atual já está entre os mais rápidos.[/] | [green]Your current DNS is already among the fastest. [/] |
| `legacy.5fe7ce0788ef23d6` | O valor anterior de {0} não pôde ser lido; não há o que restaurar. | Could not read the previous value of {0}; there is nothing to restore. |
| `legacy.6005a4979e69c5d2` | RSS desligado na placa de rede {0} | RSS off on network card {0} |
| `legacy.601a44f18c80d8d3` | Arquivo de paginação em HD mecânico ({0}) | Paging file is on a mechanical hard drive ({0}) |
| `legacy.60fba6f8c9debb19` | Abra o jogo e entre numa partida/cena repetível. A captura dura 60 segundos. | Open the game and enter a repeatable match or scene. The capture lasts 60 seconds. |
| `legacy.60fc6bfa65f52fdb` | [yellow]Reinicie o PC para concluir os ajustes que precisam de reinício.[/] | [yellow]Restart your PC to complete settings that require a restart.[/] |
| `legacy.615ac7227dd70f2f` | O processador fica limitado para economizar energia. | The processor is limited to save energy. |
| `legacy.620ecad8bb028c2a` | Tipo de inicialização indisponível para o serviço {0}. | Startup type is unavailable for service {0}. |
| `legacy.622602273242289c` | [green]{0} liberados.[/] [grey]{1} arquivo(s) em uso foram mantidos.[/] | [green]{0} freed.[/] [grey]{1} file(s) in use were kept.[/] |
| `legacy.62683af82288a200` | No HD os mapas e texturas carregam devagar e o jogo trava ao entrar em áreas novas (stutter de streaming). | On a hard drive, maps and textures load slowly, and the game can stutter when entering new areas (streaming stutter). |
| `legacy.6289608e59d6a693` | Teste 1.000 ou 2.000 Hz com Provar ajustes: muitas vezes o FPS e o 1% low melhoram sem diferença perceptível na mira. | Test 1,000 or 2,000 Hz with Benchmark: FPS and 1% low often improve without a noticeable difference in aim. |
| `legacy.62a18ee6a4074490` | Tentar esta rodada de novo? | Try this round again? |
| `legacy.62ba7182cfc33598` |  [yellow]experimental · efeito não comprovado[/] |  [yellow]experimental · unproven effect[/] |
| `legacy.6348c3c043a5413a` | {0} está aumentando o uso de memória há 30 minutos sem parar (possível vazamento). Reinicie o programa. | {0} has been using more memory continuously for 30 minutes (possible memory leak). Restart the program. |
| `legacy.64049d579f8d0652` | O Windows não informou o identificador do plano de energia ativo. | Windows did not provide the active power plan identifier. |
| `legacy.641ad0356758f4b2` | <section class="card"> <div>Tempo de quadro (ms), quanto mais baixo e mais reto, melhor | <section class="card"> <div>Frame time (ms); lower and more consistent is better |
| `legacy.64237221d033ae9e` | requer confirmação de que o computador está na tomada | requires confirmation that the computer is plugged in |
| `legacy.64510e49b58f6fd6` | [green]A placa de rede já está ajustada.[/] | [green] The network card is already set. [/] |
| `legacy.645d51c28d576498` | ({0} {1:+0.0;-0.0}%, IC {2:+0.0;-0.0}% a {3:+0.0;-0.0}%). Relatório: {4}. | ({0} {1:+0.0;-0.0}%, CI {2:+0.0;-0.0}% to {3:+0.0;-0.0}%). Report: {4}. |
| `legacy.6498b6e0f43ec454` | Procura alterações de outros otimizadores, sem alterar nada. | Look for changes to other optimizers without changing anything. |
| `legacy.64d0efb057900e82` | Medindo CPU, memória e disco (~30 s)... | Measuring CPU, memory and disk (~30 s)... |
| `legacy.65159e6a0e456cd0` | {0} retornou o código {1}. | {0} returned the code {1}. |
| `legacy.656baf204e3ec86c` | [green]Nenhum programa ativo na inicialização.[/] | [green]No program active on startup. [/] |
| `legacy.661c86e4618b4212` | Exclusões do Defender para as pastas dos jogos (opcional) | Defender exclusions for game folders (optional) |
| `legacy.6713ae8099602acd` | Marca os pacotes dos jogos com DSCP 46 (tráfego em tempo real). Roteadores com QoS/WMM priorizam esses pacotes. | Marks game packets with DSCP 46 (real-time traffic). Routers with QoS/WMM may prioritize these packets. |
| `legacy.67c8622d1ba7ac15` | Volta para a versão anterior à última atualização automática. | Roll back to the version before the last automatic update. |
| `legacy.67d7792a3396e147` | Temporários do Windows | Windows temporary files |
| `legacy.67e04a55f0668959` | Como funciona: {0} a {1} rodadas de {2} s  | How it works: {0} to {1} rounds of {2} s  |
| `legacy.67f3c7554a4d1a1d` | Pasta do jogo (GameLibrary) → MSFT_Partition → MSFT_PhysicalDisk.MediaType | Game folder (GameLibrary) → MSFT_Partition → MSFT_PhysicalDisk.MediaType |
| `legacy.68808b2776d8d802` | Nenhum. Abra o OneDrive pelo menu Iniciar quando quiser sincronizar. | None. Open OneDrive from the Start menu when you want to sync. |
| `legacy.68d0e5227bb2ee72` | [green]Não há ajustes pendentes para testar: tudo já está aplicado.[/] | [green]There are no pending settings to test; everything is already applied.[/] |
| `legacy.6909e7ba23ef05a1` | Números para DESATIVAR na inicialização (Enter para nenhum):  | Numbers to disable at startup (Enter for none):  |
| `legacy.693a4571049f3afa` | Process Guardian ativo (verificação a cada 15 s). Aguardando um jogo abrir... | Process Guardian active (check every 15 seconds). Waiting for a game to open... |
| `legacy.6942f8dcfb9e6e55` | Criado manualmente ou por outro otimizador. Ajustes de outros otimizadores podem conflitar entre si. | Created manually or by another optimizer. Adjustments from other optimizers may conflict with each other. |
| `legacy.69432914d83fffcb` | Ao otimizar, vamos fixar jogos e OBS na GPU dedicada. Se não usa a integrada, desative-a na BIOS. | During optimization, games and OBS will be set to use the dedicated GPU. If you do not use the integrated GPU, disable it in the BIOS. |
| `legacy.6950101a5c9ad2b2` | (veja o diagnóstico); áudio pelo Voicemeeter ou cabo; no PC do jogo, limite de FPS e G-Sync como sempre — a captura não precisa de V-Sync.[/] | (see diagnosis); audio by Voicemeter or cable; on the game PC, FPS limit and G-Sync as always — capture does not need V-Sync.[/] |
| `legacy.69a6a24d233957ea` | Plano de energia: {0} | Energy plan: {0} |
| `legacy.6a1abe6d8c393004` | Todo domingo: TRIM nos SSDs e verificação de saúde dos discos. | Every Sunday: run TRIM on SSDs and check drive health. |
| `legacy.6a363767f1ef3bb8` | Se aparecerem junto com travadas, teste sem overclock/XMP e com a BIOS atualizada. | If these errors occur along with stuttering, test without an overclock/XMP and update the BIOS. |
| `legacy.6aad29a3839bfed9` | JSON inválido (linha {0}, campo {1}). | Invalid JSON (line {0}, field {1}). |
| `legacy.6ae64ac7b385f1c1` | Process Guardian ativo. Aguardando um jogo abrir... | Process Guardian is active. Waiting for a game to launch... |
| `legacy.6afd8efbfc13ea44` | processador ou sistema (ajustes de CPU, energia e latência podem ajudar) | processor or system (CPU, power, and latency tweaks may help) |
| `legacy.6b0a24fa24024b1b` | Use cabo, troque o cabo/porta e fale com o provedor se continuar. | Use Ethernet, try another cable or port, and contact your ISP if the issue continues. |
| `legacy.6bbb139982be93c9` | quanto ganhou em PCs parecidos com o seu. Vai: modelo de CPU/GPU, RAM (GB e MT/s), build do Windows, ajustes testados e o resultado  | how much performance changed on PCs similar to yours. Shared data: CPU/GPU model, RAM (GB and MT/s), Windows build, tested settings, and the  |
| `legacy.6c12fdb03863bc08` | Baixo. Volta ao padrão do Windows; reinicie o PC. | Low risk. Restores the Windows default; restart the PC. |
| `legacy.6c3e98cecac229fe` | Cache web da Steam | Steam web cache |
| `legacy.6c72a8658158a070` | Proteção depois do reinício | Protection after restart |
| `legacy.6cb35bdcbe995dee` | OneDrive e Teams deixam de abrir junto com o Windows (igual ao Gerenciador de Tarefas). Eles continuam instalados e  | OneDrive and Teams will no longer launch with Windows, just as in Task Manager. They remain installed and  |
| `legacy.6d5cf23f2b37e4bc` | Saúde dos discos (SMART) | Drive health (SMART) |
| `legacy.6dc63910568261d8` | Desliga Energy Efficient Ethernet, Green Ethernet e economias de energia da placa de rede, que adicionam atraso ao acordar o link. | Disables Energy Efficient Ethernet, Green Ethernet, and network adapter power-saving features that can delay link wake-up. |
| `legacy.6e097756430a52f8` | Origem comum: "debloaters" e listas de serviços para desligar. | Common source: debloat tools and lists of services to disable. |
| `legacy.6e3f8177bb62a39b` | A GPU está limitada por potência sem estar quente. | The GPU is power-limited without being thermally constrained. |
| `legacy.6e5a78b2f66b41f5` | Fila do disco: {0:0.##} requisições. | Disk queue: {0:0.##} requests. |
| `legacy.6eece6f98e93df2d` | e desligam serviços úteis. Use só em PC dedicado a jogos. | and disable useful services. Use only on a PC dedicated to gaming. |
| `legacy.6ef303720d4cf740` | Reiniciar limpa memória presa e aplica atualizações pendentes. | Restarting clears stuck memory and applies pending updates. |
| `legacy.6f1cd798bc704ea9` | Começar a captura agora? | Start the capture now? |
| `legacy.6f8a9b8eb9166e5d` | campos obrigatórios ausentes ou propriedades desconhecidas. | required fields are missing or unknown properties are present. |
| `legacy.6fa952c1923b1ed3` | Libere espaço se houver jogos instalados nesse disco. | Clear space if there are games installed on this disk. |
| `legacy.70554e36bef6e165` | {0}: driver {1} de {2:dd/MM/yyyy} ({3} dias).  | {0}: driver {1} dated {2:dd/MM/yyyy} ({3} days old).  |
| `legacy.70e6adbce7ecd1a1` | Modo de Jogo | Game Mode |
| `legacy.713c15aaafae7930` | AMF AV1/HEVC nas RX 7000/9000; AMF H.264 nas mais antigas. | AMF AV1/HEVC on RX 7000/9000; AMF H.264 on older cards. |
| `legacy.7141768ea074361e` | só chegam a 144 Hz ou mais por DisplayPort ou HDMI 2.1. | They only reach 144 Hz or more by DisplayPort or HDMI 2.1. |
| `legacy.714a90b3b7a99a1a` | Troca o DNS de {0} para {1} e {2}, o mais rápido no teste. | Changes DNS for {0} to {1} and {2}, the fastest option in the test. |
| `legacy.718ff579efea4106` | Ligar o início automático | Enable automatic startup |
| `legacy.7220cf320295d738` | Relatórios de erro (fila) | Error reports (queue) |
| `legacy.725275ca028eed05` | [bold]Preset competitivo nos arquivos do jogo:[/] {0}  | [bold]Competitive preset in game files:[/] {0}  |
| `legacy.72a8b2284b268b9a` | {0} · {1}x{2} · {3} Hz (máx. {4} Hz) | {0} · {1}x{2} · {3} Hz (max. {4} Hz) |
| `legacy.72d2709d683d6681` | Opção:  | Option:  |
| `legacy.73728eb781f13d69` | Todos os usuários | All users |
| `legacy.73d291e5b1ca7ae7` | Plano de energia ativo | Active power plan |
| `legacy.74087a7eac9b2a0d` | [grey]Faça uma captura 'antes' e outra 'depois' do mesmo jogo para comparar.[/] | [grey]Capture the same game once before and once after to compare.[/] |
| `legacy.744833f568b515de` | Ler a configuração de inicialização (BCD) precisa de administrador. | Reading boot configuration data (BCD) requires administrator privileges. |
| `legacy.7518c9d2d4faed9b` | Jogue com o carregador conectado. | Play with the connected charger. |
| `legacy.751f5abb68a991a1` | Há pelo menos uma classe com piora comprovada; não promover. | At least one class has a proven regression; do not promote. |
| `legacy.75ea8db32cdc38c5` | Fonte de {0} W abaixo do recomendado para a {1} ({2} W) | The {0} W power supply is below the recommended {2} W for {1}. |
| `legacy.7664d6e986a39096` |  [yellow]Efeito não comprovado (experimental; dentro do ruído neste PC)[/] |  [yellow]Unproven effect (experimental; within noise on this PC)[/] |
| `legacy.7670b97204b5ab0c` | Só é desligada no nível Extremo, com aviso de segurança. | It is disabled only at the Extreme level, with a safety warning. |
| `legacy.76d9a65caf79f7a7` | sincronizam normalmente quando você os abre. | sync normally when you open them. |
| `legacy.7748114baa90ad93` | Atualize drivers de rede e chipset. Se esse valor crescer a cada dia, há um driver vazando memória. | Update network drivers and chipset. If that value grows every day, there's a driver leaking memory. |
| `legacy.776ce3e2975accdd` | --aplicar <1\|2\|3> --confirmar | --apply <1\|2\|3> --confirm |
| `legacy.77f75478fdb814f4` | Jogos, OBS e o navegador podem acabar rodando na GPU integrada. | Games, OBS, and the browser may end up running on the integrated GPU. |
| `legacy.784585f77a54c979` | [green]Todas as tarefas foram ativadas.[/] | [green]All tasks were enabled.[/] |
| `legacy.7867727a032fd96e` | A reversão automática ficou incompleta. Abra o NOVAIS boost e use Reverter / Backups. | Automatic rollback was incomplete. Open NOVAIS boost and use Revert / Backups. |
| `legacy.789707054271bd69` | community.endpoint precisa ser um endereço https. | community.endpoint must be an https URL. |
| `legacy.789e47ff7cd7d92c` | Mova o jogo pelo próprio launcher (Steam: Armazenamento → Mover) para o NVMe. | Move the game by the launcher itself (Steam: Storage → Move) to NVMe. |
| `legacy.78a809e89abb6494` | evita o Windows ou o jogo trocarem a saída sozinhos e remove um driver a mais. | prevents Windows or the game from switching audio outputs automatically and removes an extra driver. |
| `legacy.78c4bb285a73b42e` | Procurando alterações de outros otimizadores... | Checking for changes left by other optimizers... |
| `legacy.7910f5c153fc49c2` | Veredito: {0} [grey](FPS médio e {1}; IC por bootstrap com {2:N0} reamostragens)[/] | Verdict: {0} [grey](average FPS and {1}; bootstrap confidence interval from {2:N0} resamples)[/] |
| `legacy.79526d3993e851f4` | DPCs por segundo | DPCs per second |
| `legacy.7955b898568f635f` | Números para NÃO aplicar (ex.: 2 5 9):  | Numbers to skip (e.g. 2 5 9):  |
| `legacy.79ad83ecbae94192` | FPS médio | Average FPS |
| `legacy.79f7220c21d0bd82` | Quando você usa "Provar ajustes", o resultado pode ser enviado de forma anônima. Em troca, cada ajuste mostra  | When you use "Run an A/B test", results can be shared anonymously. In return, each setting shows  |
| `legacy.79f906d69aa845f7` | Ative Above 4G Decoding e Resizable BAR na BIOS (CSM desligado). | Enable Above 4G Decoding and Resizable BAR in the BIOS (with CSM disabled). |
| `legacy.7a5b3a2ccb05ae6a` | Ajuste incompatível com este PC: {0}. | Setting is incompatible with this PC: {0}. |
| `legacy.7a677a47ebf7533c` | Baixo. O som pelo monitor/TV deixa de funcionar até reverter. | Low impact. Audio over the monitor/TV stops working until you revert this setting. |
| `legacy.7a692486ae864d98` | DriveInfo + MSFT_Partition/MSFT_PhysicalDisk (tipo de mídia) | DriveInfo + MSFT_Partition/MSFT_PhysicalDisk (media type) |
| `legacy.7b28a07c187d79ff` | Falha ao iniciar o PresentMon. | Failed to start PresentMon. |
| `legacy.7b3942dcc43ccaf1` | [bold yellow]Dentro do ruído[/] | [bold yellow]Within measurement noise[/] |
| `legacy.7b41288898714030` | todo dia às {0:HH\:mm} | Every day at {0:HH\:mm} |
| `legacy.7baa03968937c47a` | {0} {1}, versão {2}. BIOS novas melhoram estabilidade de RAM e CPU. | {0} {1}, version {2}. New BIOS improve RAM and CPU stability. |
| `legacy.7c4ee59c85c97eaa` | Não faça overclock nem ligue PBO até trocar a fonte. Se o PC desliga sozinho em jogos, a fonte é a primeira suspeita. | Do not overclock or enable PBO until you replace the power supply. If the PC shuts down during games, the power supply is the first thing to check. |
| `legacy.7d088c31f87ba57d` | Não há evidência suficiente para recomendar uma troca de modo gráfico. | There is not enough evidence to recommend changing the graphics mode. |
| `legacy.7d5eec0b95ec40c0` | DirectX (gráficos do Windows): {0} | DirectX (Windows graphics): {0} |
| `legacy.7dd358b822f2647a` | O Windows não confirmou o estado esperado em {0}. | Windows did not confirm the expected state in {0}. |
| `legacy.7e0c6fd8883f7e91` | Pasta Inicializar | Startup folder |
| `legacy.7e3adf3c69bf530d` | Pelo manual da placa-mãe, mova um pente para o outro canal (geralmente A2 e B2). | Check the motherboard manual and move one memory stick to the other channel (usually A2 and B2). |
| `legacy.7e7a7da6f4857371` | Use só se o jogo não tiver limite de FPS próprio; com Reflex, o limite do jogo é melhor. | Use only if the game has no FPS cap of its own; with Reflex, the in-game cap is better. |
| `legacy.7fd9d00d86518b84` | Ajustes registrados: {0} · Ponto de restauração: {1} | Recorded adjustments: {0} · Restore point: {1} |
| `legacy.7fe38120e9ed32ec` | Ajustes individuais | Individual tweaks |
| `legacy.7ff672c42d7351e8` | Se o jogo pedir, desfaça o ajuste em Reverter / Backups. | If the game prompts you, revert the tweak under Revert / Backups. |
| `legacy.801b5e55ffd14f15` | Use o dissipador do slot M.2 da placa-mãe e melhore o fluxo de ar do gabinete. | Use the motherboard's M.2 heatsink and improve airflow through the case. |
| `legacy.8021c623ef3ec6c4` | Seu monitor ({0} Hz) usa G-Sync ou FreeSync ligado? | Is G-Sync or FreeSync enabled on your {0} Hz monitor? |
| `legacy.80907a21eeea5289` | O valor de registro mudou durante a leitura. | The registry value changed while it was being read. |
| `legacy.811795a92c2ed49a` | Coloque a placa no primeiro slot x16 (o mais perto da CPU), sem riser, e confira no manual se algum M.2 divide as linhas com ele. | Place the card on the first x16 slot (the closest to the CPU), without riser, and check the manual if any M.2 shares the lines with it. |
| `legacy.814f1ab91eb70855` | Baixo. Feche o jogo antes; ao reverter, o arquivo volta igual ao original. | Low risk. Close the game first; reverting restores the file exactly as it was. |
| `legacy.82c1434c2991402c` | Disco do Windows ({0}) | Windows disk ({0}) |
| `legacy.8309345f5ad62461` | A capacidade cheia é {0} mWh contra {1} mWh de projeto. | Full charge capacity is {0} mWh versus a design capacity of {1} mWh. |
| `legacy.834be6709e6a5910` | excluída da verificação | excluded from the check |
| `legacy.836a54c4c5d0c08f` | A Proteção do Sistema está desativada. Ative-a na unidade do Windows e tente novamente. | System Protection is disabled. Enable it on the Windows drive and try again. |
| `legacy.839641207dc18414` | padrão do Windows (não definido) | Windows default (undefined) |
| `legacy.83a8ec78980f4be1` | Cache de shader NVIDIA (DX) | NVIDIA Shader Cache (DX) |
| `legacy.83b9df9c9143a706` | Tipo de valor de registro desconhecido. | Unknown registry value type. |
| `legacy.83beca51a7c58285` | Memória de vídeo em {0:0}%: baixe a qualidade de texturas para evitar travadas. | Video memory at {0:0}%: lower texture quality to prevent stutters. |
| `legacy.840bf27a25e23a3c` | Serviço essencial desativado: {0} | Essential service disabled: {0} |
| `legacy.843887acea9fec17` | Jogo detectado: {0} (anti-cheat protegido: o processo do jogo não é alterado). | Game detected: {0} (anti-cheat protected; the game process is not modified). |
| `legacy.8438e28821ab2a5f` | Executável não encontrado. | Executable not found. |
| `legacy.84aae5073d0c9f31` | [grey]– {0}: não verificado ({1})[/] | [grey]– {0}: not checked ({1})[/] |
| `legacy.84b54101f2b014ab` | Falha ao {0} configuração de energia (código {1}). | Failed to {0} power setting (code {1}). |
| `legacy.8595923633494d77` | (sem argumentos) | (no arguments) |
| `legacy.85baccd78c133bdf` | {0}: transmissão nos núcleos de segundo plano, separada do jogo. | {0}: streaming assigned to background CPU cores, separate from the game. |
| `legacy.85c6a60c5a4e3ef7` | pc.psuWatts precisa estar entre 200 e 3000. | pc.psuWatts must be between 200 and 3000. |
| `legacy.8651dc1300042a4b` | [grey]Somente leitura: nada foi alterado. Para reparar, abra o menu [[10]] Modo Reparar (pede administrador).[/] | [grey]Read-only: no changes were made. To repair issues, open menu [[10]] Repair Mode (requires administrator rights).[/] |
| `legacy.86be355504e2e0ac` | [green]{0} ajuste(s) já estavam aplicados.[/] | [green]{0} adjustment(s) were already applied.[/] |
| `legacy.86dfa96738056275` | automático (atrasado) | automatic (delayed) |
| `legacy.872bb7073c477cab` | Reabrir como administrador? | Relaunch as administrator? |
| `legacy.8756cee9b07c690b` | apagar o perfil de | delete the profile for |
| `legacy.879ab777a8403137` | Todo dia: reaplica ajustes que o Windows Update desfez e limpa o cache de shader quando o driver da GPU muda. | Every day: reapply settings reverted by Windows Update and clear the shader cache when the graphics driver changes. |
| `legacy.879e0bd8f4464829` | Aplicar {0} ajuste(s) com ponto de restauração e backup? | Apply {0} adjustment(s) with restore point and backup? |
| `legacy.87c1dd7854d0afe5` | guardian.gamePriority aceita só "aboveNormal" ou "high". | guardian.gamePriority only accepts "aboveNormal" or "high". |
| `legacy.87fce8a054b3bf92` | {0} [grey]({1}, nível {2})[/] | {0} [grey]({1}, level {2})[/] |
| `legacy.881fd126ba44cd36` | {0} ({1}x{2}) está rodando abaixo da capacidade. | {0} ({1}x{2}) is running below capacity. |
| `legacy.884fb19f905ce7a2` | Capturar FPS de um jogo (uma rodada) | Capture a game's FPS (one run) |
| `legacy.88b805e08233bfa4` | Driver NVIDIA (NVAPI) não encontrado. | NVIDIA driver (NVAPI) not found. |
| `legacy.88c427235e3f8c39` | Use um monitor externo ligado à GPU dedicada ou o modo MUX/Only dGPU do utilitário oficial do notebook, se existir. | Use an external monitor connected to the dedicated GPU or the official laptop utility MUX/Only dGPU mode, if any. |
| `legacy.88e3c933324e12a9` | SHA256 inválido em latest.json. | Invalid SHA256 in latest.json. |
| `legacy.88e667b53766a8f0` | Revisar os presets dos jogos? | Review game presets? |
| `legacy.894dbe8879bea90a` | [grey](veja o menu [[3]])[/] | [grey](see menu [[3]])[/] |
| `legacy.899f0bcc312c3473` | O HAGS é necessário para Frame Generation (DLSS 3/4, FSR 3) e reduz a carga da CPU. | HAGS is required for Frame Generation (DLSS 3/4, FSR 3) and reduces CPU load. |
| `legacy.89cacffcad53591f` | DNS de {0} | DNS for {0} |
| `legacy.89d84934b87ca681` | Atualize drivers de rede, áudio, chipset e GPU. Desconecte dispositivos USB um a um para achar o culpado. | Update the network, audio, chipset, and graphics drivers. Disconnect USB devices one at a time to find the cause. |
| `legacy.8a4bb4e7b17c7ef8` | Teste de polling do mouse — mexa o mouse por 5 segundos | Mouse Polling Test — Move your mouse for 5 seconds |
| `legacy.8a599a55fd92e281` | Windows instalado em HD mecânico | Windows is installed on a mechanical hard drive |
| `legacy.8a984051f1eb3a6b` | (atualizações, áudio, rede, WMI ou agendador, conforme o serviço). Volta ao tipo de início padrão.  | (updates, audio, network, WMI, or scheduler, depending on the service). Restores the default startup type.  |
| `legacy.8b0b35bb9f5f505d` | Cada pacote gera interrupção na hora, sem agrupar. Menos latência de rede, mais uso de CPU. | Each packet triggers an interrupt immediately instead of being batched. This can reduce network latency but increase CPU usage. |
| `legacy.8b456cf27d0a4ced` | Adaptador {0} não encontrado. | Adapter {0} not found. |
| `legacy.8bda36c647652aa7` | [grey]Mostra a parte da CPU gasta em DPC/ISR. O tempo de cada driver em µs está na opção 2.[/] | [grey]Shows the share of CPU time spent in DPC/ISR. Per-driver time in μs is available under option 2.[/] |
| `legacy.8c7c95b22c218a14` | requer 32 GB de RAM ou mais | requires 32 GB of RAM or more |
| `legacy.8c81d0d75724307b` | Falha de aplicação e de recuperação. O backup ativo foi preservado para Reverter tudo. | Applying the setting and rolling it back both failed. The active backup was preserved so you can use Revert All. |
| `legacy.8ce850580fbeebd9` | abrir o perfil global de | open the global profile for |
| `legacy.8d1eb15b0631527d` | Nada a fazer se o modelo do notebook é assim de fábrica. | There is nothing to change if this is how the laptop was designed. |
| `legacy.8d2f26841f972881` | O Windows não iniciou bem depois dos ajustes, então tudo foi desfeito. Reinicie o PC. | Windows failed to start properly after the settings changed, so they were all reverted. Restart your PC. |
| `legacy.8d8611b856e21482` | [bold #C084FC]Rodada {0}/{1} ({2})[/]: abra {3} na mesma cena.  | [bold #C084FC]Round {0}/{1} ({2})[/]: open {3} on the same scene.  |
| `legacy.8e201a211f672a5b` | durante o jogo, separado dos núcleos do jogo.[/] | during the game, separated from the cores of the game. [/] |
| `legacy.8e5d05e99f0216b0` | Zona térmica do notebook em {0:0} °C | Thermal zone of notebook in {0:0} °C |
| `legacy.8fca63604ef0f4c7` | limite de FPS ou V-Sync (a GPU e a CPU estão sobrando) | FPS cap or V-Sync (the GPU and CPU have headroom) |
| `legacy.903a6105f2ce2f1c` | Para jogar competitivo, use cabo de rede. | For competitive gaming, use a wired network connection. |
| `legacy.903bce42ed5869ec` | Ping até os servidores dos jogos (CS2, Fortnite, Apex...) | Ping game servers (CS2, Fortnite, Apex...) |
| `legacy.9050797d5d056864` | Tipo de inicialização desconhecido. | Unknown startup type. |
| `legacy.90cd8f790641f973` | Não foi possível identificar a conta do Windows. | Could not identify Windows account. |
| `legacy.913eff9ffa917448` | Migre o Windows e os jogos para um SSD NVMe. | Migrate Windows and games to an NVMe SSD. |
| `legacy.91597a98c46c756f` | [yellow]Não foi possível medir o upload: {0}[/] | [yellow] Unable to measure upload: {0}[/] |
| `legacy.9205adfddd609318` | Grava as chamadas de DPC/ISR de todos os drivers por 20 segundos (somente leitura).  | Saves DPC/ISR calls from all drivers for 20 seconds (read only).  |
| `legacy.9251153db888091f` | Sem medição (Provar ajustes) mostrando ganho, o padrão do Windows costuma ser melhor. Use o Microsoft Interrupt Affinity Tool para voltar. | Unless benchmark results show an improvement, the Windows default is usually the better choice. Use Microsoft's Interrupt Affinity Tool to restore it. |
| `legacy.9269fa86ef25ced1` | atualizar o jogo. O Defender continua ligado para todo o resto do PC. | updating the game. Defender remains enabled for everything else on the PC. |
| `legacy.927c0568814452b6` | O CSV do PresentMon não tem a coluna de tempo de quadro. | The PresentMon CSV does not include a frame-time column. |
| `legacy.92ee96134918fe4f` | Bateria com {0:0}% de desgaste | Battery with {0:0}% wear |
| `legacy.92f4f3ec7ed26969` | Sensores da GPU | GPU sensors |
| `legacy.931cfb5c4b1d8c40` | Conta os reinícios depois de ajustes que pedem reinício. Se o Windows não chegar à área de trabalho 2 vezes seguidas, desfaz tudo. | Tracks reboots after settings that require one. If Windows fails to reach the desktop twice in a row, it automatically reverts all changes. |
| `legacy.932435a0ca9a49c8` | {0} livres de {1}. Pouco espaço deixa o SSD e o Windows mais lentos. | {0} free {1}. Little space makes SSD and Windows slower. |
| `legacy.933adcc1bc0a5d12` | Desfaça overclocks, atualize drivers de vídeo e chipset e a BIOS. Desligamentos sem tela azul podem ser a fonte ou a temperatura. | Remove overclocks and update the graphics and chipset drivers and BIOS. Shutdowns without a blue screen can point to a power supply or temperature problem. |
| `legacy.93601de69f0bfac7` | O plano {0} está ativo; ative outro plano antes de removê-lo. | Plan {0} is active; activate another plan before removing it. |
| `legacy.937b954c7308a82b` | Quer informar a potência da fonte (PSU)? Ajuda a avisar sobre desligamentos e overclock. | Would you like to enter the power supply wattage? This helps flag shutdown and overclocking risks. |
| `legacy.93891a504372d7c2` | Erro do Windows ao acessar o Registro (código {0}). | Windows error while accessing the registry (code {0}). |
| `legacy.93f9789453ecc434` | Saúde mensal | Monthly system health check |
| `legacy.940513b4d4bab828` | [grey]{0}: sem VRR o limite de FPS do jogo não é alterado.[/] | [grey]{0}: without VRR the game's FPS limit is not changed. [/] |
| `legacy.944c8788cbfeda4e` | {0:0}% em uso | {0:0}% in use |
| `legacy.94eae905941a4f72` | Mexa o mouse sem parar... | Keep moving the mouse... |
| `legacy.95d044ae4cf01b74` | Começar agora? | Start now? |
| `legacy.9656a7cc39488222` | Configurações > Sistema > Tela > Avançado: escolha {0} Hz. Use cabo DisplayPort ou HDMI 2.1. | Settings > System > Display > Advanced display: select {0} Hz. Use a DisplayPort or HDMI 2.1 cable. |
| `legacy.965f8a68d8445e10` | Temporários do usuário | User temporary files |
| `legacy.967f367e5569eb0d` |   [bold]Nota de saúde:[/] [bold {0}]{1}/100[/] [grey]({2})[/] |   [bold]Health score:[/] [bold {0}]{1}/100[/] [grey]({2})[/] |
| `legacy.96a1225c9b32c6df` | Logs da Epic Games | Epic Games Logs |
| `legacy.96d0f77d12b303cc` | Recurso desconhecido: {0}. | Unknown requirement: {0}. |
| `legacy.970f457410a03354` | [grey]{0}: chaves conferidas em fontes públicas ({1}), ainda não testadas numa instalação.[/] | [grey]{0}: keys checked in public sources ({1}), not yet tested in an installation. [/] |
| `legacy.9746baf5a9d07cab` | Telas azuis: {0}. Desligamentos sem aviso (Kernel-Power 41): {1}.  | Blue screens: {0}. Unexpected shutdowns (Kernel-Power 41): {1}.  |
| `legacy.97a840f864fd54e4` | Exclusões do Defender para as pastas dos jogos | Defender exclusions for game folders |
| `legacy.97b9f8847d833c85` | {0} Remove o app só da sua conta. Para voltar, Reverter reinstala pela Microsoft Store. | {0} Removes the app from your account only. To restore it, Revert reinstalls it from Microsoft Store. |
| `legacy.97fdb36363ed0370` | NVML (nvml.dll do driver NVIDIA) | NVML (nvml.dll NVIDIA driver) |
| `legacy.98356cf081f1b4df` | Medir o upload da internet para sugerir o bitrate da transmissão (~10 s, envia 25 MB de dados aleatórios)? | Measure the upload of the internet to suggest the transmission bitrate (~10 s, send 25 MB of random data)? |
| `legacy.9867c6940a06f392` | Integridade de memória (VBS/HVCI) ligada | Memory integrity (VBS/HVCI) on |
| `legacy.98b65eda8b100053` | Falha ao solicitar o ponto de restauração (código 0x{0:X8}). | Failed to request a restore point (code 0x{0:X8}). |
| `legacy.98e0633d65e14586` | Potência em watts (ex.: 650): | Power in watts (e.g. 650): |
| `legacy.990acb93a906a31e` | sem perfil no driver | no driver profile |
| `legacy.9945c9afcddf0e9c` | criar o perfil de driver | create the driver profile |
| `legacy.99c28ad853e0fc32` | Verifique a temperatura (cooler, pasta térmica, curva das ventoinhas) e os limites de energia na BIOS.  | Check the temperature (cooler, thermal paste, fan curve) and power limits in the BIOS.  |
| `legacy.9a04fcaac4d4d360` | Use sempre a mesma cena (ex.: mapa de treino, mesmo ponto, sem bots). | Always use the same scene (e.g. training map, same point, no bots). |
| `legacy.9a67d66a7048e6c8` | O perfil do usuário não está carregado; a reversão termina no próximo logon. | The user profile is not loaded; rollback will take effect at the next sign-in. |
| `legacy.9add364d132bb7e2` | Desligar a hibernação | Disable hibernation |
| `legacy.9adf9b9a51476ac6` | [yellow]O ajuste '{0}' é bloqueado neste PC pelo perfil de hardware.[/] | [yellow]The hardware profile blocks the {0} tweak on this PC.[/] |
| `legacy.9afde51329849874` | Varredura de redes Wi-Fi em segundo plano pausada durante o jogo. | Background Wi-Fi network scans paused while gaming. |
| `legacy.9b07b807c48297b1` | Base de dados inválida em {0} (linha {1}, campo {2}). | Invalid database at {0} (line {1}, field {2}). |
| `legacy.9b5ffe11b4e3de45` | Logs da Steam | Steam Logs |
| `legacy.9b6e4f7e361cd372` | Disco com problema de saúde: {0} | Disco with health problem: {0} |
| `legacy.9bb8c931f8ed0f69` | NVMe acima de ~70 °C reduz a velocidade para se proteger (thermal throttling), o que vira travada ao carregar mapas. | Above about 70 °C, an NVMe drive may slow down to protect itself (thermal throttling), which can cause stutters while loading maps. |
| `legacy.9c5f6961f3532954` | Executa uma tarefa agendada: reaplicar, limpeza, ssd, saude, drivers, rede, protecao-boot, protecao-logon. | Run a scheduled task: reapply, cleanup, SSD, health, drivers, network, boot-protection, or logon-protection. |
| `legacy.9cbfdffe0e4a0457` | usando {0:0}% da CPU durante o jogo | using {0:0}% of CPU while gaming |
| `legacy.9d03ed357c29b6f2` | Faça backup agora e planeje a troca do SSD. | Back up your data now and plan to replace the SSD. |
| `legacy.9d6b99cc168b0a1c` | Tipo de PC | PC type |
| `legacy.9ddb6d844b6f25a1` | Mostra o que a otimização mudaria neste PC, sem alterar nada. | Shows what optimization would change on this PC without changing anything. |
| `legacy.9e3e2603fe7fe37c` | Ainda funciona normalmente, mas já gastou boa parte da resistência a gravações. | It still works normally, but much of its write endurance has been used. |
| `legacy.9e839673faa145fb` | Abrir a Proteção do Sistema para ativá-la? | Open System Protection to turn it on? |
| `legacy.9e865d70621f86aa` | Desfaz tudo e remove tarefas, perfis e o plano de energia do NOVAIS boost. | Undo everything and remove tasks, profiles and the NOVAIS boost energy plan. |
| `legacy.9f292335b63c8582` | PCIe da placa de vídeo em Gen {0} agora (suporta Gen {1}) | Video card PCIe in Gen {0} now (supports Gen {1}) |
| `legacy.9f6b1c211bb889d9` | [yellow]Falha ao gravar o log.[/] | [yellow]Failed to write the log.[/] |
| `legacy.9fa0070c0a6e2a05` | [green]Nenhuma alteração suspeita encontrada.[/] | [green]No suspicious changes found.[/] |
| `legacy.a034a201605136b4` | Propriedades avançadas da placa de rede → "Receive Side Scaling" = Habilitado. | Advanced network card properties → "Receive Side Scaling" = Enabled. |
| `legacy.a04a8d3887d7d778` | Início automático com o Windows: {0} | Automatic start with Windows: {0} |
| `legacy.a0770903a74477de` | Erros de hardware corrigidos (WHEA) nos últimos {0} dias: {1} | Fixed hardware errors (WHEA) in the last {0} days: {1} |
| `legacy.a12deff270a8490e` | (reverta o ajuste "sysmain-off" se ele estiver aplicado). | (revert the "sysmain-off" tweak if it is applied). |
| `legacy.a23e6dc005d7770c` | <!doctype html>  <html lang="pt-BR">  <head>  <meta charset="utf-8">  <meta name="viewport" content="width=device-width, initial-scale=1">  <title>NOVAIS boost · {0}</title>  <style>  :root {{ --bg: #0f0a1a; --card: #1a1229; --text: #f5f3ff; --muted: #a39cb8; --purple: #a855f7;          --gain: #22c55e; --worse: #ef4444; --noise: #eab308; --line: #2e2345; }}  * {{ box-sizing: border-box; }}  body {{ margin: 0; background: var(--bg); color: var(--text); font: 15px/1.5 "Segoe UI", system-ui, sans-serif; }}  main {{ max-width: 920px; margin: 0 auto; padding: 24px 16px 48px; }}  .brand {{ font-size: 34px; font-weight: 900; letter-spacing: 2px; }}  .brand .n {{ background: linear-gradient(90deg, #7c3aed, #a855f7, #c084fc); -webkit-background-clip: text;              background-clip: text; color: transparent; }}  .brand .b {{ color: #fff; }}  .muted {{ color: var(--muted); }}  .card {{ background: var(--card); border: 1px solid var(--line); border-radius: 12px; padding: 16px 20px; margin-top: 16px; }}  .verdict {{ font-size: 26px; font-weight: 800; }}  .gain {{ color: var(--gain); }} .worse {{ color: var(--worse); }} .noise {{ color: var(--noise); }}  table {{ width: 100%; border-collapse: collapse; }}  th, td {{ text-align: right; padding: 8px 6px; border-bottom: 1px solid var(--line); white-space: nowrap; }}  th:first-child, td:first-child {{ text-align: left; }}  .table {{ overflow-x: auto; }}  ul {{ margin: 6px 0 0; padding-left: 20px; }}  svg {{ width: 100%; height: auto; display: block; }}  .tiles {{ display: flex; flex-wrap: wrap; gap: 12px; margin-top: 12px; }}  .tile {{ flex: 1 1 200px; border: 1px solid var(--line); border-radius: 10px; padding: 12px 14px; }}  .tile .big {{ font-size: 30px; font-weight: 800; }}  .share a {{ color: var(--purple); }}  .legend span {{ display: inline-block; width: 12px; height: 3px; margin: 0 6px 3px 12px; vertical-align: middle; }}  </style>  </head>  <body>  <main>  <div class="brand"><span class="n">NOVAIS</span> <span class="b">boost</span></div>  <div class="muted">Relatório de benchmark · {1} · v{2}</div>    <section class="card">  <div class="muted">{3} · grupo de ajustes: {4}</div>  <div class="verdict {5}">{6}</div>  <div class="muted">{7} rodada(s) antes e {8} depois, primeiros {9} s  de cada rodada descartados. Intervalo de confiança de 95% por bootstrap ({10} reamostragens).</div>  </section>    {11}  <section class="card table">  <table>  <tr><th>Métrica</th><th>Antes</th><th>Depois</th><th>Diferença</th><th>IC 95%</th><th>Veredito</th></tr>   | <!doctype html>  <html lang="en-US">  <head>  <meta charset="utf-8">  <meta name="viewport" content="width=device-width, initial-scale=1">  <title>NOVAIS boost · {0}</title>  <style>  :root {{ --bg: #0f0a1a; --card: #1a1229; --text: #f5f3ff; --muted: #a39cb8; --purple: #a855f7;          --gain: #22c55e; --worse: #ef4444; --noise: #eab308; --line: #2e2345; }}  * {{ box-sizing: border-box; }}  body {{ margin: 0; background: var(--bg); color: var(--text); font: 15px/1.5 "Segoe UI", system-ui, sans-serif; }}  main {{ max-width: 920px; margin: 0 auto; padding: 24px 16px 48px; }}  .brand {{ font-size: 34px; font-weight: 900; letter-spacing: 2px; }}  .brand .n {{ background: linear-gradient(90deg, #7c3aed, #a855f7, #c084fc); -webkit-background-clip: text;              background-clip: text; color: transparent; }}  .brand .b {{ color: #fff; }}  .muted {{ color: var(--muted); }}  .card {{ background: var(--card); border: 1px solid var(--line); border-radius: 12px; padding: 16px 20px; margin-top: 16px; }}  .verdict {{ font-size: 26px; font-weight: 800; }}  .gain {{ color: var(--gain); }} .worse {{ color: var(--worse); }} .noise {{ color: var(--noise); }}  table {{ width: 100%; border-collapse: collapse; }}  th, td {{ text-align: right; padding: 8px 6px; border-bottom: 1px solid var(--line); white-space: nowrap; }}  th:first-child, td:first-child {{ text-align: left; }}  .table {{ overflow-x: auto; }}  ul {{ margin: 6px 0 0; padding-left: 20px; }}  svg {{ width: 100%; height: auto; display: block; }}  .tiles {{ display: flex; flex-wrap: wrap; gap: 12px; margin-top: 12px; }}  .tile {{ flex: 1 1 200px; border: 1px solid var(--line); border-radius: 10px; padding: 12px 14px; }}  .tile .big {{ font-size: 30px; font-weight: 800; }}  .share a {{ color: var(--purple); }}  .legend span {{ display: inline-block; width: 12px; height: 3px; margin: 0 6px 3px 12px; vertical-align: middle; }}  </style>  </head>  <body>  <main>  <div class="brand"><span class="n">NOVAIS</span> <span class="b">boost</span></div>  <div class="muted">Benchmark report · {1} · v{2}</div>    <section class="card">  <div class="muted">{3} · tweak group: {4}</div>  <div class="verdict {5}">{6}</div>  <div class="muted">{7} run(s) before and {8} after; the first {9} seconds of each run are discarded. 95% confidence interval from bootstrap ({10} resamples).</div>  </section>    {11}  <section class="card table">  <table>  <tr><th>Metric</th><th>Before</th><th>After</th><th>Difference</th><th>95% CI</th><th>Verdict</th></tr>   |
| `legacy.a2790530d81383dd` | somente leitura; nenhum ajuste foi aplicado | read-only; no tweak was applied |
| `legacy.a29a67a3d9402e4d` | Fixa {0} na GPU de alto desempenho  | Sets {0} to use the high-performance GPU  |
| `legacy.a382dbf9a26508e0` | Lixeira (itens com mais de {0} dias) | Recycle Bin (items older than {0} days) |
| `legacy.a3e18a95e57a029d` | Despejos de falha de apps | App crash dumps |
| `legacy.a3fdf4dc863ed3dd` | O notebook alterna a ligação do painel interno; valide o modo do fabricante antes de comparar FPS. | The laptop switches the internal panel connection; verify the manufacturer mode before comparing FPS. |
| `legacy.a4c7066c6e627edb` | Máquina virtual do WSL/Docker segurando {0} de RAM | WSL/Docker virtual machine is using {0} of RAM |
| `legacy.a530a5f9177f54d1` |  · tela interna |  · internal display |
| `legacy.a5d4976ebc055ab7` | Dispositivo {0} | Device {0} |
| `legacy.a5e6e3af4d0b1c1d` | O estado já corresponde ao esperado. | The current state already matches the expected state. |
| `legacy.a6035ccb11686302` | {0} às {1:HH\:mm} | {0} to {1:HH\:mm} |
| `legacy.a63cbece48cb16cb` | {0} está como somente leitura (o jogo ou você travou o arquivo).  | {0} is read-only (the game or you locked the file).  |
| `legacy.a642ca42c3387f88` | Log do Sistema (WHEA-Logger, WER-SystemErrorReporting, Kernel-Power, Display, nvlddmkm), %SystemRoot%\Minidump | System log (WHEA-Logger, WER-SystemErrorReporting, Kernel-Power, Display, nvlddmkm), %SystemRoot%\Minidump |
| `legacy.a66014dde6946b70` | Instale um SSD NVMe e mova os jogos competitivos para ele. | Install an NVMe SSD and move the competitive games to it. |
| `legacy.a6c96f93e209bd38` | Controlador: {0}. Webcam e placa de captura usam muita banda e podem atrasar os relatórios do mouse. | Controller: {0}. A webcam and capture card use substantial bandwidth and can delay mouse reports. |
| `legacy.a70809d06c5e28b5` | HD mecânico causa travadas e carregamentos lentos. | A mechanical hard drive can cause stuttering and slow load times. |
| `legacy.a714c7f66c02f306` | Desempenho médio: [bold]{0:0}%[/] do clock base ·  | Average performance: [bold]{0:0}%[/] base clock ·  |
| `legacy.a75c4dcf1a1633ae` | NOVAIS boost · Proteção | NOVAIS boost · Protection |
| `legacy.a823d4a157e25128` | Cache de shader AMD | Shader Cache AMD |
| `legacy.a8dc1dc035a035ef` | O Microsoft Defender deixa de verificar em tempo real: {0}. Reduz travadas ao carregar mapas e  | Microsoft Defender stops scanning these locations in real time: {0}. Reduces stutters when loading maps and  |
| `legacy.a8dd00022ec8497f` | Tempo esgotado ao executar {0}. | Timed out while running {0}. |
| `legacy.a90453e3db599031` | Procura alterações que "pacotes de FPS" e outros otimizadores deixam no Windows e que pioram o PC:  | Looks for changes that "FPS packs" and other optimizers leave in Windows and that can harm the PC:  |
| `legacy.a949419f9fb68e77` | Fonte no limite causa desligamentos sob carga (Kernel-Power 41 sem tela azul) e travadas em picos de consumo. | A power supply at its limit can cause shutdowns under load (Kernel-Power 41 without a blue screen) and stutters during power spikes. |
| `legacy.a9626793920c7ec2` | Inicialização (BCD): {0} | Startup (BCD): {0} |
| `legacy.a98d06630817866a` | Confira se a fonte tem a potência recomendada e use cabos de energia separados (sem "Y"). | Check that the power supply meets the recommended wattage, and use separate power cables (no splitters). |
| `legacy.a9d04c1274fa48bb` |  × antes/depois |  × before/after |
| `legacy.aa3321f2f25385bb` | Desliga as melhorias de áudio (equalizador, som espacial do driver, realce de graves) nos dispositivos de reprodução.  | Turns off audio enhancements (equalizer, driver spatial audio, bass boost) on playback devices.  |
| `legacy.aab9eeed52bb5bc5` | Relatório: [bold]{0}[/] | Report: [bold]{0}[/] |
| `legacy.ab0398ff37f424a1` | {0} livres de {1}. | {0} free {1}. |
| `legacy.ab04dd51a5973d01` | O perfil XMP/EXPO está desligado ou não aplicado. | The XMP/EXPO profile is either off or not applied. |
| `legacy.ab7d1a84514b4ab3` | Nenhuma rodada de laboratório foi registrada. | No lab runs have been recorded. |
| `legacy.abae902cc1294669` | Win32_PnPEntity + CM_Get_Parent até o controlador PCI | Win32_PnPEntity + CM_Get_Parent through the PCI controller |
| `legacy.abaf9cc8f99b932d` | Limpar agora | Clean now |
| `legacy.abba140a6db7f156` | [yellow]Há uma operação pendente neste backup.[/] | [yellow]This backup has a pending operation.[/] |
| `legacy.abd5c43eb4f0ae67` | Volte a BIOS para os padrões (ou desligue o overclock/undervolt), atualize a BIOS e teste a RAM (MemTest86) e a CPU. | Go back to BIOS to standards (or turn off overclock/undervolt), update BIOS and test RAM (MemTest86) and CPU. |
| `legacy.acb716416a6822d1` | [green]{0} ajuste(s) já aplicados.[/] | [green]{0} adjustment(s) already applied.[/] |
| `legacy.acd129d66ade3eda` | requisito desconhecido "{0}" | unknown requirement "{0}" |
| `legacy.ad2d91b8077dce52` | Confirmar a reversão deste grupo? | Confirm that you want to revert this group? |
| `legacy.ad917a7d2d6a4352` | Rode como administrador: fsutil behavior set DisableDeleteNotify 0 | Run as administrator: fsutil behavior set DisableDeleteNotify 0 |
| `legacy.ade95c5ccb32de62` |  O utilitário do fabricante está em execução. |  The manufacturer's utility is running. |
| `legacy.adebc01a633c2191` | O plano equilibrado estaciona núcleos e reduz o clock em cargas leves. | The Balanced power plan parks CPU cores and lowers clock speeds under light loads. |
| `legacy.ae558ae89656449a` | [bold]Benchmark → Provar ajustes[/] para medir o "depois". | [bold]Benchmark → Run an A/B test[/] to measure the "after" results. |
| `legacy.ae9e0d8628b79fd9` | {0} não existe. Abra o jogo uma vez e feche para ele criar o arquivo. | {0} does not exist. Open and close the game once to create the file. |
| `legacy.aee08de8e9d670c8` | Remover todas | Remove all |
| `legacy.af340a5779da5adb` | Use cabo e evite downloads durante o jogo. | Use Ethernet and avoid downloads while gaming. |
| `legacy.b1c4a9224dbc0aab` | (Configurações > Sistema > Tela > Gráficos). Evita o jogo rodar na GPU integrada. | (Settings > System > Display > Graphics). Keeps the game from running on the integrated GPU. |
| `legacy.b1c4abe33b879a26` | Deixe só o overlay que você usa (ex.: o do Discord ou o da NVIDIA) e desligue os outros nas configurações de cada programa. | Leave only the overlay you use (e.g. Discord or NVIDIA) and turn off the others in each program settings. |
| `legacy.b2c021cd08e08593` | [grey]Nenhum perfil específico para este hardware. A otimização universal já cobre este PC.[/] | [grey]No specific profile for this hardware. Universal optimization already covers this PC.[/] |
| `legacy.b31c7bd3b83334ba` | Cache de shader DirectX | DirectX Shader Cache |
| `legacy.b342f60f6d5a1501` | {0} em segundo plano | {0} in the background |
| `legacy.b3576e9e0024d79a` | Algum driver está segurando a CPU em chamadas adiadas. Isso causa travadas curtas e input lag. | A driver is spending too much time in deferred procedure calls (DPCs). This can cause brief stutters and input lag. |
| `legacy.b442fe926e3f5c00` | GPU ocupada {0:0}% do quadro | Busy GPU {0:0}% of frame |
| `legacy.b46ec8d599ad59a0` | O Windows não confirmou um ponto de restauração. | Windows did not confirm a restore point. |
| `legacy.b4f358538bff2f3f` | Os módulos informam ranks diferentes. | The modules report different ranks. |
| `legacy.b514078913c21844` |  Vários dispositivos presos no mesmo núcleo disputam esse núcleo. |  Multiple devices assigned to the same core compete for CPU time on that core. |
| `legacy.b5f6c4d35de1cecd` | Nível 2 · Competitivo — inclui o nível 1 | Level 2 · Competitive — includes level 1 |
| `legacy.b61cb432e9c2e40f` | Baixo. A GPU consome mais energia com o jogo aberto. | Low risk. The GPU uses more power while the game is running. |
| `legacy.b625813172c36889` | A medição por driver precisa de administrador. | Driver-based sampling requires administrator privileges. |
| `legacy.b661aa7494c524af` | Baixo. Com o limite, o FPS não passa desse valor. | Low risk. With the limit enabled, FPS cannot exceed this value. |
| `legacy.b6a8a58fa43723bb` | {0} · {1} núcleos / {2} threads | {0} · {1} cores / {2} threads |
| `legacy.b6b6a3e7d5b00334` | a verificação de hardware não está disponível | hardware check is unavailable |
| `legacy.b6e644bbdb169b2b` | O arquivo baixado não foi assinado pelo mesmo autor desta versão. Nada foi trocado. | The downloaded file was not signed by the same publisher as this version. No files were changed. |
| `legacy.b70df43208bb917d` | Use só um otimizador. Desinstale os outros e use o NOVAIS boost para revisar o que eles deixaram alterado. | Use only one optimizer. Uninstall the others and use NOVAIS boost to review what they left altered. |
| `legacy.b71183a22464d652` | o arquivo está vazio. | the file is empty. |
| `legacy.b7287cdeb0917889` | Revisar os ajustes recomendados para este hardware? | Review the recommended settings for this hardware? |
| `legacy.b729c0ec44e496e0` | Procurando jogos instalados... | Looking for installed games... |
| `legacy.b7399f784154fc4e` | Tipo de inicialização inválido. | Invalid startup type. |
| `legacy.b77f79fc22e7179a` | Confira a velocidade do seu kit{0} e ative XMP/EXPO na BIOS. | Check your memory kit{0} speed and enable XMP/EXPO in the BIOS. |
| `legacy.b81c2ca489a51538` | não funciona no Windows Home (só Pro, Education e Enterprise) | does not work on Windows Home (Pro, Education, and Enterprise only) |
| `legacy.b89960b06f3659c6` | Otimização do SSD | SSD Optimization |
| `legacy.b8e7f30a5a36d288` | </ul> <div style="margin-top:12px"><b>Ajustes aplicados entre as medições</b></div> <ul>  | </ul> <div style="margin-top:12px"><b>Adjustments applied between measurements</b></div> <ul>  |
| `legacy.b986a4339d05bd0f` | procurar o perfil do jogo nas | find the game profile in |
| `legacy.b9ad14a294d4a3eb` | desligado (sem arquivo de paginação) | disabled (no paging file) |
| `legacy.b9e9a5109c70abe9` | Desligar o início automático | Disable automatic startup |
| `legacy.b9edc45a158bc7d5` | [grey](75% do upload, para sobrar banda para o jogo)[/] | [grey](75% of upload speed, leaving bandwidth for the game)[/] |
| `legacy.b9f36c09b36c86de` | {0} é um componente do Windows e não pode ser removido. | {0} is a Windows component and cannot be removed. |
| `legacy.bacd32b6caf4afcd` | Desativa a saída de áudio HDMI/DisplayPort "{0}" no Gerenciador de Dispositivos. Use só se o som não sai pelo monitor/TV:  | Disables the HDMI/DisplayPort audio output "{0}" in Device Manager. Use this only if you do not use audio through the monitor/TV:  |
| `legacy.baeb4485ccd4b593` | Uso da RAM (GetPerformanceInfo) | RAM usage (GetPerformanceInfo) |
| `legacy.baf4cdea8390c6dc` | O estado do backup não corresponde à operação. | The backup state does not match the operation. |
| `legacy.bb17a61da1bab2b2` | Modo de Jogo desligado | Game Mode Off |
| `legacy.bb2629c23c24df44` | A chave {0} não tinha valor para restaurar. | Key {0} had no value to restore. |
| `legacy.bb8088f9df3fc57c` | [green]Carga de DPC/ISR saudável.[/] | [green] Healthy DPC/ISR load. [/] |
| `legacy.bbb1d63d92b1d8d3` | Versão do Windows | Windows version |
| `legacy.bbe825ee2a4d979c` | desligados por política, mitigações da CPU desligadas, valores de latência inválidos e pilha TCP alterada. | turned off by policy, disabled CPU mitigations, invalid latency values, and a modified TCP stack. |
| `legacy.bbfc813e94f5934b` | Coloca em Manual os serviços de atualização, diagnóstico e telemetria de {0}.  | Sets {0} update, diagnostic, and telemetry services to Manual.  |
| `legacy.bc5740e1f80e60bd` | O que fazer | What to do |
| `legacy.bc70c386960a32fa` | Na otimização, o NOVAIS boost compara este plano com o dele e mostra as diferenças antes de trocar. | During optimization, NOVAIS boost compares this plan with its own and shows the differences before switching. |
| `legacy.bd2313aa601dc250` | {0}: x{1}/Gen {2} de x{3}/Gen {4} | {0}: x{1}/Gen {2} of x{3}/Gen {4} |
| `legacy.bd662364b7c72151` | Placa de rede sem moderação de interrupções | Network adapter with interrupt moderation disabled |
| `legacy.be2130ca058b9890` | Números dos ajustes (ex.: 1 4 7):  | Adjustment numbers (e.g. 1 4 7):  |
| `legacy.bfac082e10e7d336` | não definido | not set |
| `legacy.c00ff8218a56a05a` | Cache de miniaturas | Thumbnail cache |
| `legacy.c02b9ce0a17aaac6` | NVIDIA: limite de {0} FPS no {1} | NVIDIA: {0} FPS cap for {1} |
| `legacy.c05e54ae1a5083ea` | Há mais de um backup ativo para esta conta. | More than one active backup exists for this account. |
| `legacy.c05ec9c3b7d6cf36` | Configurações > Sistema > Tela > Gráficos > Alterar configurações padrão: ligue "Taxa de atualização variável". | Settings > System > Display > Graphics > Change default graphics settings: turn on "Variable refresh rate". |
| `legacy.c0af1789e03171ba` | Elas adicionam processamento e atraso ao som, e mudam os passos e tiros que você ouve. Reinicie o app de áudio/jogo depois. | These enhancements add audio processing and delay, and can change how footsteps and gunshots sound. Restart the audio or game app afterward. |
| `legacy.c0daf2a1ca3efb42` | [bold]Agora aplique só o grupo {0}.[/] Tire itens se quiser; o resultado vale para o que for aplicado. | [bold]Now apply only group {0}.[/] Remove any settings you want; the result applies to the settings you actually use. |
| `legacy.c10f049fbc1195fa` | O Defender recusou a exclusão (código 0x{0:X8}). Se a Proteção contra Adulteração  | Defender rejected the exclusion (code 0x{0:X8}). If Tamper Protection  |
| `legacy.c161ec42532d87f4` | O disco não conseguiu ler alguns dados. Costuma ser o primeiro sinal de falha. | The drive could not read some data. This is often an early sign of failure. |
| `legacy.c1640061feb1c317` | Toda sexta: apaga temporários, despejos de erro e logs antigos. | Every Friday: delete temporary files, crash dumps, and old logs. |
| `legacy.c18160c21dea3701` | Jogos: {0} | Games: {0} |
| `legacy.c1986c0cb197f84b` | A chave {0} não existe em {1}; o formato do jogo pode ter mudado. | The {0} key does not exist in {1}; the game format may have changed. |
| `legacy.c24907ec28bcbae3` | [green]{0} ajuste(s) aplicados[/], {1} falharam. | [green]{0} setting(s) applied[/], {1} failed. |
| `legacy.c25be07e3b379897` | automático (DHCP) | automatic (DHCP) |
| `legacy.c2871567c4076300` | requer o notebook na tomada; não reduzimos a autonomia nem elevamos o calor na bateria | requires the laptop to be plugged in; we do not reduce battery life or increase heat while on battery |
| `legacy.c2f2fed3baddf659` | Aviso de driver antigo | Old Driver Warning |
| `legacy.c32a5c043f6ffee0` | Essa é a velocidade de fábrica (JEDEC). A maioria dos kits gamer suporta mais. | This is the factory speed (JEDEC). Most gamer kits support more. |
| `legacy.c38aab0a59eb4544` | RAM em {0:0}%: feche programas abertos atrás do jogo para evitar travadas. | RAM at {0:0}%: close programs running in the background to prevent stutters. |
| `legacy.c3a1574b76cf70d6` | Rótulo [[antes/depois]] (padrão: antes):  | Label [[before/after]] (default: before):  |
| `legacy.c3ac6b284120b203` | [yellow]A solicitação de administrador foi cancelada.[/] | [yellow]The administrator request was canceled.[/] |
| `legacy.c3e5ad2ed0dbe517` | Será ligado na otimização universal. | It will be enabled during universal optimization. |
| `legacy.c412fc0e6dc148a8` | [yellow]Atualização não instalada: {0}[/] | [yellow]Update was not installed: {0}[/] |
| `legacy.c47f1d9640858e6f` | Ao entrar no Windows, confirma que o PC iniciou bem e desliga a proteção depois do reinício. | When Windows starts, it confirms the PC booted successfully and then turns off restart protection. |
| `legacy.c48ecf25ae2438fb` | Troque de porta USB (de preferência traseira, direto na placa-mãe), tire hubs e extensões e atualize o firmware do mouse. | Try another USB port, preferably a rear port directly on the motherboard. Remove hubs and extension cables, and update the mouse firmware. |
| `legacy.c4beb2544592bb41` | {0}: fixado nos núcleos do jogo (experimental). | {0}: pinned to the game's CPU cores (experimental). |
| `legacy.c50bfe51757c9632` | não encontrado | not found |
| `legacy.c578f9f67721463e` | A chave {0} não existe no arquivo; o formato do jogo pode ter mudado. | Key {0} does not exist in the file; the game configuration format may have changed. |
| `legacy.c5da09b6cfe02007` | [#C084FC]Perfis de hardware detectados:[/] {0}  | [#C084FC]Hardware profiles detected:[/] {0}  |
| `legacy.c6157cb3ce10e434` | Versão inválida em latest.json: {0}. | Invalid version in latest.json: {0}. |
| `legacy.c6383b2da071df94` | abrir a sessão de | open the session for |
| `legacy.c695d6a75e7cb913` | O app {0} não está instalado. | App {0} is not installed. |
| `legacy.c6af1357971e9a4c` | Integridade de memória | Memory integrity |
| `legacy.c6bc546eeeb5b709` | Mostra a versão. | Show the version. |
| `legacy.c6cee26ced399337` | Rendeu menos da metade do esperado para {0}. | Scored less than half the expected performance for {0}. |
| `legacy.c6e64cd4c09286bd` | BIOS de {0} | {0} BIOS |
| `legacy.c7464c989d4c2a80` | O Windows não reinicia de verdade ao desligar, o que acumula problemas de driver. | Fast startup can prevent a full shutdown and carry driver state into the next session. |
| `legacy.c7a7c54c83b9dc17` | Aplica um nível sem perguntas (para testes em VM; sempre com backup). | Apply a level without questions (for VM tests; always with backup). |
| `legacy.c7e6e3b0288ba6f5` |  [bold yellow]⚠ Aviso de anti-cheat abaixo[/] |  [bold yellow] Anti-cheat warning below[/] |
| `legacy.c810fc2498b9c3ab` | {0} desligamento(s) inesperado(s) ou tela(s) azul(is) nos últimos {1} dias | {0} unexpected shutdown(s) or blue screen(s) in the last {1} days |
| `legacy.c817414e6977c1a6` | Nome DNS inválido: {0}. | Invalid DNS name: {0}. |
| `legacy.c83f5b9c29d792ba` | [grey]Teste descartado. Os ajustes já aplicados continuam (desfaça em Reverter / Backups).[/] | [grey]Test canceled. Previously applied settings remain in place. Revert them from Revert / Backups.[/] |
| `legacy.c85cf55b67df3210` | Há um ajuste incompleto. Use Reverter tudo antes de aplicar outro ajuste. | A setting is only partially applied. Use Revert All before applying another setting. |
| `legacy.c86511dd71940744` | A Microsoft Store não confirmou a reinstalação de {0}. Use Reverter tudo de novo; o backup continua guardado. | Microsoft Store did not confirm reinstalling {0}. Run Revert all again; the backup is still available. |
| `legacy.c8680347e828e0ee` | [grey]– {0} não se aplica: {1}[/] | [grey]– {0} does not apply: {1}[/] |
| `legacy.c8775524890cb765` | OneDrive e Teams fora da inicialização | Keep OneDrive and Teams out of startup |
| `legacy.c8f63bef4440e5d2` | CPU · todos os núcleos | CPU · all cores |
| `legacy.c902f21c4b8c13a1` | Carga de DPC/ISR (%) e resolução do timer — 20 segundos | DPC/ISR (%) load and timer resolution — 20 seconds |
| `legacy.c979fde232fcc4e6` | Formato de configuração desconhecido. | Unknown configuration format. |
| `legacy.c99909df6216d84a` | O Docker Desktop e o WSL reservam memória e não devolvem ao Windows enquanto estão abertos. | Docker Desktop and WSL reserve memory and do not return to Windows while they are open. |
| `legacy.c99bfa58a0550dde` | Plano de energia anterior restaurado. | Previous energy plan restored. |
| `legacy.c9c1eee66e54ac90` | Disco do sistema ({0}) com {1:0}% livre | System disk ({0}) with free {1:0}% |
| `legacy.c9d51332d05c4010` | PCIe Gen {0} x{1} (máx. Gen {2} x{3}) | PCIe Gen {0} x{1} (max. Gen {2} x{3}) |
| `legacy.ca3eff0d9ef4927b` | Arquivo de paginação | Page file |
| `legacy.ca4c92ce95d8c7b3` | Trocamos o DNS para {0}, que ficou mais rápido no teste desta semana. | We changed the DNS to {0}, which was faster in this week's test. |
| `legacy.cac83a1afe868d01` | Ajustes da placa de rede e QoS | Network card and QoS adjustments |
| `legacy.cad2157525e5e6a2` | RAM abaixo da velocidade nominal: {0} de {1} MT/s | RAM below rated speed: {0} {1} MT/s |
| `legacy.cb4edeb0de39bbf3` | [bold]tools[/] ao lado do exe; reinstale o pacote completo. Também vale copiar o PresentMon (console) para  | [bold]tools[/] next to exe; reinstall the complete package. Also worth copying the PresentMon (console) to  |
| `legacy.cb887490304cfe54` | Pentes de RAM no mesmo canal ({0}): {1} | RAM sticks on the same channel ({0}): {1} |
| `legacy.cbaa54f941238060` | O estado mudou após a simulação. Revise a nova simulação antes de confirmar. | The state changed after the simulation. Review the new simulation before confirming. |
| `legacy.cbd53ba246d58f1a` | Nível de Ajuste Automático da Janela de Recebimento | Receive Window Auto-Tuning Level |
| `legacy.cc350089fb1a658a` | CSV do PresentMon vazio. | Empty PresentMon CSV. |
| `legacy.cc3ebe9be82861c4` | Máx. DPC (µs) | Max. DPC (μs) |
| `legacy.cc6f814f3891f251` | Placas de rede (RSS/buffers) | Network adapters (RSS/buffers) |
| `legacy.cdc2378b576bfa87` | Baixo. O app some do menu Iniciar; a reinstalação no Reverter precisa de internet e da Microsoft Store. | Low impact. The app is removed from the Start menu. Restoring it with Revert requires an internet connection and Microsoft Store. |
| `legacy.cdc2ab4afe17e606` | Baixar e instalar agora? (confere SHA256 e assinatura digital antes de trocar) | Download and install now? (The SHA-256 hash and digital signature are checked before replacing the app.) |
| `legacy.cde90d78d5e0e459` | Memória lenta | Slow memory speed |
| `legacy.ce25d4a4586f2549` | Polling de 4.000/8.000 Hz gera milhares de interrupções por segundo e pode custar FPS em CPUs com poucos núcleos. | Polling at 4,000/8,000 Hz generates thousands of interrupts per second and can reduce FPS on CPUs with few cores. |
| `legacy.ce7111554fa4fd36` | Saúde dos discos | Drive health |
| `legacy.ce7c1b40588e19db` | Acima de {0:0} µs o driver pode causar travadas curtas, estalos no áudio e input lag  | Above {0:0} µs the driver may cause brief stutters, audio pops, and input lag  |
| `legacy.ce9ba19380d89b4e` | Afinidade de interrupções | Interrupt affinity |
| `legacy.cec266098ed5e719` | Não foi possível limpar a lista standby. | Could not clear standby list. |
| `legacy.cf1712306983b1f4` | Base de dados ausente: {0}. | Missing database: {0}. |
| `legacy.cf949faf91e85552` | [grey]Fonte informada: {0} W ({1}). Para mudar, use Configurações.[/] | [grey] Source informed: {0} W ({1}). To change, use Settings. [/] |
| `legacy.cfd82242552bc43f` | Atualize os drivers do chipset, da GPU, de rede e de áudio, e desconecte dispositivos USB um a um. | Update chipset, GPU, network, and audio drivers, and disconnect USB devices one at a time. |
| `legacy.cff2a4d620e395b4` | transmissão durante o jogo | streaming while gaming |
| `legacy.d059ffb36c4945ba` | Libere espaço até ter pelo menos 15% livre (a limpeza agendada da F6 ajuda a manter). | Free up space until at least 15% is available. The scheduled F6 cleanup can help maintain that margin. |
| `legacy.d09aa17bc7aec88c` | A tela interna está ligada à iGPU; o jogo na dGPU passa por cópia de quadros e pode perder FPS. Use um monitor externo ou o modo MUX/Only dGPU do fabricante, se disponível. | The internal display is connected to the iGPU; a game on the dGPU requires frame copying and may lose FPS. Use an external monitor or the manufacturer MUX/Only dGPU mode, if available. |
| `legacy.d0d898acbe0b9594` | Certificação 80 Plus: | 80 Plus Certification: |
| `legacy.d1095de4e5e27af4` | Criando ponto de restauração... | Creating a restore point... |
| `legacy.d20e1f94d8e90e61` | Máx. ISR (µs) | Max. ISR (μs) |
| `legacy.d3098f3ac59a5a8f` | na lista do usuário para baixar durante o jogo | on the user list to lower priority during gameplay |
| `legacy.d3106bc8273d884d` | É memória usada por drivers. Valores altos podem indicar vazamento de driver (rede, RGB, antivírus, captura). | It's memory used by drivers. High values may indicate driver leak (network, RGB, antivirus, capture). |
| `legacy.d39d3a18b9065fba` | Ligue a webcam/placa de captura numa porta de outro controlador (ex.: portas traseiras da placa-mãe × frontais do gabinete). | Connect the webcam or capture card to a port on another controller (for example, a rear motherboard port instead of a front-panel port). |
| `legacy.d3bf00186e59bfd0` | Aplicar todos | Apply all |
| `legacy.d44f036060770f45` | Vários otimizadores mexem nos mesmos ajustes e desfazem o trabalho um do outro. Alguns deixam alterações que pioram o PC. | Multiple optimizer apps can change the same settings and undo one another's work. Some leave changes that can make the PC perform worse. |
| `legacy.d49926818b30931b` | [green]Polling estável.[/] | [green] Polling steady. [/] |
| `legacy.d5bed80b551625b9` | Nenhum. Reverter volta ao DNS anterior (automático ou manual). | None. Revert restores the previous DNS setting (automatic or manual). |
| `legacy.d62671bffb710e79` | Disco {0} com {1:0}% livre | Disk {0} has {1:0}% free |
| `legacy.d66666e534451f81` | Disco do Windows lento | Slow Windows Disk |
| `legacy.d724f8f886946776` | Controlador de armazenamento | Storage controller |
| `legacy.d74a8a9765f57ac4` | [bold]Dois PCs ou placa de captura:[/] [grey]PC do jogo sem OBS; placa de captura em porta USB de outro controlador  | [bold]Two PCs or capture card:[/] [grey]PC game without OBS; capture card on USB port of other controller  |
| `legacy.d807333209aac6a0` | Cache do Edge | Edge Cache |
| `legacy.d842770674194fca` |  [yellow]Efeito não comprovado (experimental)[/] |  [yellow]Unproven effect (experimental)[/] |
| `legacy.d88c02ebfc8a8e0d` | Áudio sem "melhorias" | Audio without enhancements |
| `legacy.d8cf44b80a7f8a1a` | Ver processos que gastam recursos à toa | See processes that spend resources for nothing |
| `legacy.d8e6810b51a3a43a` | Há iGPU e GPU dedicada; a ligação do painel interno não pôde ser confirmada. | An iGPU and dedicated GPU are present; the internal panel connection could not be confirmed. |
| `legacy.d9431cf499fc1ff5` | Feche o Docker Desktop antes de jogar (ou rode "wsl --shutdown") e limite o WSL em %UserProfile%\.wslconfig com [wsl2] memory=8GB. | Close Docker Desktop before playing (or run "wsl --shutdown") and limit WSL to %UserProfile%\.wslconfig with [wsl2] memory=8GB. |
| `legacy.d9453b878c3cc381` | Limita o {0} a {1} FPS pelo driver (Max Frame Rate), para ficar dentro da faixa do G-Sync.  | Limits {0} to {1} FPS through the driver (Max Frame Rate) to stay within the G-Sync range.  |
| `legacy.d99b9d30bd75cf9a` | Toda quarta: avisa (sem instalar nada) quando o driver da placa de vídeo passou de 6 meses. | Every Wednesday: notify you, without installing anything, if the graphics driver is more than six months old. |
| `legacy.d9e4f8cecd663698` | GameLibrary (pastas dos launchers) + tipo de mídia do volume | GameLibrary (launcher folders) + volume media type |
| `legacy.d9fc019bcdf3e1f9` | Placa de vídeo limitada por temperatura ({0} °C) | Temperature limited video card ({0} °C) |
| `legacy.da0cc560991ceb13` | Na bateria o processador e a GPU são limitados. | On the battery the processor and the GPU are limited. |
| `legacy.da2629bdf8d78dc5` | Nível 3 · Extremo — PC dedicado a jogos, inclui 1 e 2 | Level 3 · Extreme — PC dedicated to games, includes 1 and 2 |
| `legacy.da4a75810aec66bf` | Tipo de mídia dos volumes | Volume media type |
| `legacy.da5b4839b8bdb1f6` | O SHA256 do arquivo baixado não confere com o latest.json. Nada foi trocado. | The downloaded file's SHA-256 does not match latest.json. No files were changed. |
| `legacy.dac772aa3068aa13` | [grey](para mudar: "guardian": {{{{ "gamePriority": "high" }}}} em {0})[/] | [grey](to change: "guardian": {{ "gamePriority": "high" }} in {0})[/] |
| `legacy.db7e8052b39128b9` | [yellow]Não há versão anterior guardada.[/] | [yellow]No previous version is available.[/] |
| `legacy.dbabe32c006e9bbe` | Faça backup agora e troque o disco. | Back up your data now and replace the drive. |
| `legacy.dc48991d3361cac9` | Parada, a GPU reduz a geração do PCIe para economizar energia; isso é normal. Só importa se continuar baixa durante o jogo. | At idle, the GPU lowers its PCIe link speed to save power. This is normal unless it stays low during a game. |
| `legacy.dca436d9bf89b834` | O PresentMon não gerou dados. O jogo ({0}) estava aberto? {1} | PresentMon produced no data. Was the game ({0}) running? {1} |
| `legacy.dcbc6d5d34f68cc9` | Baixo em desktop. Hibernar deixa de aparecer no menu Ligar/Desligar. | Low impact on desktops. Hibernate is removed from the Power menu. |
| `legacy.dcdb46ca6381759a` | <svg viewBox="0 0 {0} {1}" role="img" aria-label="Tempo de quadro antes e depois">  | <svg viewBox="0 0 {0} {1}" role="img" aria-label="Frame time before and after">  |
| `legacy.dd4ceb05a52e75b2` | Operação de ajuste inválida. | Invalid adjustment operation. |
| `legacy.dd5fd4fd889cb7a9` | Placas de rede (ajustes) | Network adapter settings |
| `legacy.de43c0f0472f8dac` | Processos em execução | Running processes |
| `legacy.deb2c5ad3091e666` | [yellow]--aplicar precisa do nível: 1, 2 ou 3.[/] | [yellow]--aplicar requires a level: 1, 2, or 3.[/] |
| `legacy.defc3099e25c2c22` | <span class="legend"><span style="background:#a39cb8"></span>antes<span style="background:#a855f7"></span>depois</span></div>  | <span class="legend"><span style="background:#a39cb8"></span>before<span style="background:#a855f7"></span>after</span></div>  |
| `legacy.df06cab9c8537d7c` | Cache do Brave | Brave Cache |
| `legacy.df06fe5a30a85daa` | Registro da classe de rede: *RSS, *ReceiveBuffers | Network adapter class registry: *RSS, *ReceiveBuffers |
| `legacy.df0bcc09f62ff742` | {0} ({1}x{2}) só oferece até {3} Hz por este cabo/porta. Muitos monitores gamer  | {0} ({1}x{2}) supports only up to {3} Hz through this cable/port. Many gaming monitors  |
| `legacy.df64a8572b1d6ef3` | Procurando grupos com ajustes pendentes... | Looking for groups with pending adjustments... |
| `legacy.df98cd238ba65515` | [grey]Relatório salvo em {0}[/] | [grey]Report saved to {0}[/] |
| `legacy.dfa81c7b512a23e1` | SetupAPI (CM_Get_Parent até o controlador PCI) | SetupAPI (CM Get Parent to PCI controller) |
| `legacy.dffb29ca54bc3d58` | Jitter alto: {0:0.#} ms | High jitter: {0:0.#} ms |
| `legacy.e0bb052096276fdc` | Processos em execução, HKLM/HKCU\...\Uninstall [DisplayName], data/optimizers.json | Running processes, HKLM/HKCU\...\Uninstall [DisplayName], data/optimizers.json |
| `legacy.e0d29a26342dfa5e` | Os primeiros {0:0} s são descartados. | The first {0:0} s are discarded. |
| `legacy.e10f7082d1d836e9` | Cache do Chrome | Chrome Cache |
| `legacy.e13c09604cb316fc` | Jogo detectado: {0}. | Game detected: {0}. |
| `legacy.e15157ca0f271b11` |  e libera {0:0.#} GB no disco do Windows |  and frees up {0:0.#} GB on the Windows drive |
| `legacy.e1641e0242cb78f1` | [bold]Streaming com {0}:[/] {1} | [bold]Streaming with {0}:[/] {1} |
| `legacy.e1ee03b1529e10ec` | O Windows aguarda reinicialização para concluir uma alteração. | Windows is waiting to restart to complete a change. |
| `legacy.e21a66bbca02f6c2` | Plano de energia em Economia | Power plan is set to Power saver |
| `legacy.e244797226222ae1` | Ajuste não revisado. | Setting has not been reviewed. |
| `legacy.e2a362f753450a43` | [green]Reversão concluída. Reinicie o PC para desfazer os ajustes que dependem de reinício.[/] | [green]Reversal complete. Restart your PC to undo settings that require a restart.[/] |
| `legacy.e2fe5924632b5a28` | [bold]Checklist de BIOS[/] [grey](o NOVAIS boost não altera a BIOS; confira manualmente)[/] | [bold]BIOS[/] checklist [grey](NOVAIS boost does not change BIOS; manually check)[/] |
| `legacy.e30ebc615ed3431c` | [grey]Mais FPS · Menos latência · Otimizador para Windows 11 · v{0}[/] | [grey]More FPS · Less latency · Optimizer for Windows 11 · v{0}[/] |
| `legacy.e378a73107fecdcb` | Rodar o Guardian agora nesta janela (Ctrl+C para parar) | Run Guardian in this window now (Ctrl+C to stop) |
| `legacy.e381da78d966b3a6` | [yellow]O NOVAIS boost precisa ser executado como administrador.[/] | [yellow]NOVAIS boost must be run as an administrator.[/] |
| `legacy.e43ae9f808fbd2c2` | [grey]{0}: limite de FPS calculado em {1} (VRR{2}, {3} Hz).[/] | [grey]{0}: FPS limit calculated in {1} (VRR{2}, {3} Hz). [/] |
| `legacy.e4d36ed63ef977e5` | {0} está vazio. | {0} is empty. |
| `legacy.e4e45106240b455d` | Placa de vídeo no limite de energia sob carga | Video card at power limit under load |
| `legacy.e5005506118eb5eb` | Em notebook, use o modo de desempenho do fabricante e jogue na tomada. | On laptops, use the manufacturer performance mode and play while plugged in. |
| `legacy.e51043d80d65791e` | [yellow]Use --confirmar para alterar sem perguntas, ou --simular para só ver o que mudaria.[/] | [yellow]Use --confirmar to apply changes without prompts, or --simular to preview them.[/] |
| `legacy.e51cc3df9fa5ce2e` | {0}% da vida útil usada | {0}% of the drive's rated life used |
| `legacy.e52b4fc8135764ff` | Toda quinta: mede ping, jitter e DNS. Se você já usa o "DNS mais rápido" e outro ficou 10 ms mais rápido, troca para ele. | Every Thursday: measure ping, jitter, and DNS. If you already use "Find DNS faster" and another DNS server is 10 ms faster, switch to it. |
| `legacy.e5387fca6a5325cb` | Agendamento de GPU acelerado por hardware desligado | Hardware-accelerated GPU scheduling off |
| `legacy.e5877183d18b3e94` | SSD com {0}% da vida útil usada: {1} | SSD with {0}% of lifespan used: {1} |
| `legacy.e5d0f61fc32b3167` | updates.manifestUrl precisa ser um endereço https. | updates.manifestUrl must be an https URL. |
| `legacy.e6153d09d86270dc` | [bold red]Nível Extremo[/]: inclui ajustes que [bold]reduzem a segurança[/] do Windows (VBS/Integridade de memória)  | [bold red]Extreme level[/]: includes settings that [bold]reduce Windows security[/] (VBS/Memory Integrity)  |
| `legacy.e6275cdc39ac9c93` | Será ligado na otimização universal para GPUs compatíveis. | It will be enabled during universal optimization for compatible GPUs. |
| `legacy.e64079a90de603de` | [grey]Proteção ligada: se o Windows não chegar à área de trabalho 2 vezes seguidas, tudo é desfeito sozinho.[/] | [grey]Protection is on. If Windows fails to reach the desktop twice in a row, all changes are automatically undone.[/] |
| `legacy.e697a983e137f15d` | estiver ligada, adicione a exclusão em Segurança do Windows > Proteção contra vírus e ameaças > Exclusões. | is enabled, add the exclusion under Windows Security > Virus & threat protection > Exclusions. |
| `legacy.e6c5051f03d07ed4` | requer uma GPU dedicada | requires a dedicated GPU |
| `legacy.e6dadedcbdae4806` | Os pentes estão nos slots do mesmo canal, então a memória pode estar rodando em single channel mesmo com 2 pentes. | Both memory sticks are installed in slots on the same channel, so RAM may be running in single-channel mode. |
| `legacy.e74987c977dcb446` | Reverter tudo e encerrar o backup ativo? | Revert all changes and close the active backup? |
| `legacy.e7847889e7262054` | Plano de energia NOVAIS boost ativado durante o jogo. | NOVAIS boost power plan activated while gaming. |
| `legacy.e79abac5f69a611f` | Serviço {0} | Service {0} |
| `legacy.e7e55274dd309541` | . A Inicialização rápida também deixa de existir. Não muda o FPS: serve para liberar espaço. | . Fast startup is also disabled. This does not affect FPS; it frees disk space. |
| `legacy.e8fad5b1349dc626` | Exclusão do Defender: {0} | Defender exclusion: {0} |
| `legacy.e913b2cb59d69619` | Atualize pelo app da NVIDIA ou em nvidia.com/drivers. | Update using the NVIDIA app or download drivers from nvidia.com/drivers. |
| `legacy.e960aff8264cae0f` | Poucos buffers de recepção na placa {0} ({1}) | Too few receive buffers on network adapter {0} ({1}) |
| `legacy.e96dc67866b4e24d` | PC ligado há {0} dias sem reiniciar | PC has been running for {0} days without a restart |
| `legacy.e984b869e31d690b` | Driver de vídeo antigo ({0}) | Old Video Driver ({0}) |
| `legacy.e98b4794670f9608` | DPC, % da CPU (média / pico) | DPC, CPU % (average/peak) |
| `legacy.e9e8bcd008fb0717` | Se continuar baixa com o jogo aberto, confira na BIOS se o slot está em Auto ou na geração máxima. | If the link speed stays low while the game is running, check in the BIOS that the slot is set to Auto or the highest supported generation. |
| `legacy.ea7b4abf2cc9f5da` | Interrupções (ISR), % da CPU (média / pico) | Interruptions (ISR), CPU % (average/peak) |
| `legacy.eaa154eac32c620b` | Dentro do ruído em todas as classes; retirar dos níveis automáticos. | Within the noise across all classes; remove from automatic levels. |
| `legacy.eb042f9daeeffb31` | [grey]Ajustes experimentais não entram nos níveis: só são aplicados se você escolher aqui.[/] | [grey]Experimental settings are excluded from levels and are applied only when you select them here.[/] |
| `legacy.ec478e1329a2208b` | Nada foi alterado. Tire o "Somente leitura" nas propriedades do arquivo se quiser aplicar. | Nothing was changed. Clear the "Read-only" attribute in the file properties if you want to apply. |
| `legacy.ec55f6da8f169751` | Atualize pelo site do fabricante. | Update on the manufacturer's website. |
| `legacy.ed27336a67730d98` | Nome de serviço inválido. | Invalid service name. |
| `legacy.ed75bc90c49aa0b4` | {0:0} dispositivo(s) com erro no Gerenciador de Dispositivos. | {0:0} device(s) with error in Device Manager. |
| `legacy.edc6b863715b3958` | RAM {0} na velocidade padrão: {1} MT/s | {0} RAM at standard speed: {1} MT/s |
| `legacy.ede8899abdcc7e25` | O driver de vídeo parou de responder {0} vez(es) nos últimos {1} dias | Video driver stopped responding {0} times in the last {1} days |
| `legacy.ee23b2c4635c041f` | [bold red]CRÍTICO[/] | [bold red]CRITICAL[/] |
| `legacy.eea5f8b346bff707` | {0} com driver {1}. Drivers novos trazem ganhos e correções para jogos recentes. | {0} with {1} driver. New drivers bring wins and fixes to recent games. |
| `legacy.ef4219eb6b7af68c` | Troque o cabo (Cat5e ou melhor) ou a porta do roteador. | Replace the cable with Cat5e or better, or try another router port. |
| `legacy.ef437054c6b94f45` | Faça uma instalação limpa do driver de vídeo, desfaça overclock da GPU e confira a temperatura e os cabos de energia da placa. | Make a clean installation of the video driver, undo GPU overclock and check the temperature and power cables of the board. |
| `legacy.ef63a4628354bbda` | Memória ({0}) | Memory ({0}) |
| `legacy.ef7417ea0c6e3b8d` | Configuração TCP desconhecida: {0}. | Unknown TCP configuration: {0}. |
| `legacy.efb6a1e900f98c89` | Mouse a {0} Hz numa CPU de {1} núcleos | Mouse polling at {0} Hz on a {1}-core CPU |
| `legacy.efd4e1775fbaa5b9` | Número do jogo ou nome do executável (ex.: cs2.exe):  | Game number or executable name (e.g. cs2.exe):  |
| `legacy.f020db6e6ad73f5e` | Feche jogos e programas pesados antes. | Close heavy games and programs first. |
| `legacy.f11bf837b68051d3` | Números para FECHAR agora (Enter para nenhum):  | Numbers to Close Now (Enter for None):  |
| `legacy.f1343534fd5fdc3a` | Grupo para testar:  | Group to test:  |
| `legacy.f1380ce5d87646fb` | requer uma GPU NVIDIA | requires an NVIDIA GPU |
| `legacy.f18e33a924965d8d` | Gerenciador de Dispositivos → Unidades de disco → Propriedades → Políticas → "Habilitar cache de gravação" (só com no-break ou notebook). | Device Manager → Disk drives → Properties → Policies → "Enable write caching on the device" (only with a UPS or laptop). |
| `legacy.f1b8c8ab1f63fbcc` | painel interno não associado a um adaptador | internal display not associated with an adapter |
| `legacy.f1c5c4b783a0f2d4` | Use o codificador da GPU, nunca x264, enquanto joga. | Use the GPU encoder, never x264 while playing. |
| `legacy.f1d992ad5586c6e5` | Vale só para o jogo, sem deixar a GPU em clock alto no resto do tempo. Se o jogo não tiver perfil, um perfil "NOVAIS boost" é criado. | Applies only to the game, without keeping the GPU clock high the rest of the time. If the game has no profile, a "NOVAIS boost" profile is created. |
| `legacy.f1f2d8308cf21eb8` | EnumDisplayDevices, EnumDisplaySettings, WmiMonitorID, QueryDisplayConfig (conexão) | EnumDisplayDevices, EnumDisplaySettings, WmiMonitorID, QueryDisplayConfig (connection) |
| `legacy.f3da4fb2423d3709` | Não use NLA | Do not use NLA |
| `legacy.f3e7f98a93756892` | [green]Nenhum componente rendeu muito abaixo do esperado para a classe dele.[/] | [green]No component performed significantly below expectations for its class.[/] |
| `legacy.f3f95df6645d3483` | O perfil do usuário não está carregado. | The user profile is not loaded. |
| `legacy.f46e85c758d085d9` | [grey]{0:N0} chamadas em {1:0} s. Mais tempo no total: {2}.  | [grey]{0:N0} calls in {1:0} s. Most total time: {2}.  |
| `legacy.f533cb1df83307e7` | Tipo de ajuste desconhecido. | Unknown setting type. |
| `legacy.f550713fd199aecb` | Saúde do sistema | System health |
| `legacy.f5582aa9ce4331c8` | Participar da base anônima? (dá para mudar depois em Configurações) | Join the anonymous results database? (You can change this later in Settings.) |
| `legacy.f5aa437bd928f4ad` | {0} está reduzindo o clock para não esquentar mais. | {0} is reducing the clock so it doesn't heat anymore. |
| `legacy.f6c08a902ec7af01` | Atualize o driver da GPU (de preferência com instalação limpa). | Update the GPU driver (preferably with clean installation). |
| `legacy.f72682018b4170b1` | [bold yellow]ATENÇÃO[/] | [bold yellow]WARNING[/] |
| `legacy.f7908086ae436e5e` | não identificado | unknown |
| `legacy.f79f0b1298c55f77` | Processador em carga total por 20 s... | CPU under full load for 20 s... |
| `legacy.f7dd06f4b36b0042` | Durante {0:0} s de carga total o firmware reduziu o desempenho (temperatura, limite de energia ou de corrente).  | During {0:0} seconds at full load, firmware reduced performance (temperature, power limit, or current limit).  |
| `legacy.f7e250c8485afd45` | Faça backup e procure a assistência/fabricante se a autonomia ou o inchaço da bateria estiverem anormais. | Back up your data and contact the manufacturer or a repair service if battery life or swelling is abnormal. |
| `legacy.f8144e19377ace82` | O lado "{0}" precisa de {1} a {2} rodadas (tem {3}). | The "{0}" side needs {1} to {2} rounds (has {3}). |
| `legacy.f82c425ca2b8379a` | [grey]Nenhuma pasta de jogo detectada.[/] | [grey] No game folder detected. [/] |
| `legacy.f8dc226e560bbb21` | [bold green]{0} ajuste(s) aplicados[/]{1} | [bold green]{0} adjustment(s) applied[/]{1} |
| `legacy.f8dc95196c35f0d1` | Jogo instalado em HD mecânico: {0} | Game installed on a mechanical hard drive: {0} |
| `legacy.f995d00fa01ddd3b` |   Opções de inicialização: [bold]{0}[/] |   Startup options: [bold]{0}[/] |
| `legacy.f99a489f9628379e` | <li class="muted">nenhum</li>  | <li class="muted">none</li>  |
| `legacy.f9ed449b0eb3e76c` | O processador, a memória ou o PCIe reportaram um erro que travou o PC. Overclock, undervolt ou XMP/EXPO instáveis são as causas mais comuns. | The processor, memory or PCIe reported an error that locked the PC. Overclock, undervolt or unstable XMP/EXPO are the most common causes. |
| `legacy.fa1cae32324e46cf` | Mede a CPU (1 núcleo e todos), a banda da memória e a leitura do disco do Windows (grava e apaga um arquivo de 1 GB).  | Measures single-core and all-core CPU performance, memory bandwidth, and Windows drive read speed (writes and deletes a 1 GB file).  |
| `legacy.fa63b871b394f19e` | A seção [{0}] aparece {1} vezes no arquivo; nada foi alterado. | Section [{0}] appears {1} times in the file; nothing was changed. |
| `legacy.fa9531ff61677736` | {0}. Cada overlay intercepta os quadros do jogo; vários juntos aumentam o tempo de quadro e causam conflitos. | {0}. Each overlay intercepts the game frames; several together increase frame time and cause conflicts. |
| `legacy.faa867f5ce538603` | A pasta de dados {0} é um redirecionamento. | Data folder {0} is a reparse point. |
| `legacy.fafde6b88473100b` | [grey]Nenhum jogo conhecido encontrado. Abra o jogo e volte a esta tela para detectá-lo pelo processo.[/] | [grey] No known game found. Open the game and return to this screen to detect it through the process. [/] |
| `legacy.fb0a9904e7405725` | Médio. Se o RGB, as ventoinhas ou o app do fabricante pararem de funcionar, reverta este ajuste em Reverter / Backups. | Medium impact. If RGB, fans, or the manufacturer's app stop working, revert this setting from Revert / Backups. |
| `legacy.fb4b35e27090fc3f` | NOVAIS boost · Driver de vídeo antigo | NOVAIS boost · Outdated graphics driver |
| `legacy.fb7beac4cc200de5` | Propriedades avançadas (*RSS) | Advanced properties (*RSS) |
| `legacy.fbfe8178cdf4cb1c` | Ganho real em {0} classes sem piora comprovada. | Positive results across {0} hardware classes with no confirmed regressions. |
| `legacy.fc28bd248cdebb3a` | Jogo instalado com anti-cheat que pode recusar este ajuste: {0}.  | Installed game has an anti-cheat that may reject this tweak: {0}.  |
| `legacy.fc5be47dc6694cda` | Impede que {0} abram junto com o Windows (igual ao Gerenciador de Tarefas). | Prevents {0} from launching with Windows, like the Startup Apps page in Task Manager. |
| `legacy.fc6ebe0750fe34fc` | Estado de Dimensionamento no Lado de Recepção | Receive Side Scaling State |
| `legacy.fcabe04ec982ca45` | requer um desktop (em notebook afeta bateria e temperatura) | requires a desktop PC (on laptops, it affects battery life and temperature) |
| `legacy.fccf7d2819dcc192` | Revisar os ajustes para os jogos detectados (GPU dedicada e prioridade de rede)? | Review settings for detected games (dedicated GPU and network priority)? |
| `legacy.fd85d371db9edd1d` | Acima do normal | Above normal |
| `legacy.fdd1c2fad46402fe` | Taxa de atualização variável do Windows desligada | Windows variable refresh rate is disabled |
| `legacy.fddcf986af5be61d` | Medindo a carga de DPC/ISR por 20 segundos (deixe o PC parado)... | Measuring the load of DPC/ISR for 20 seconds (leave PC stopped)... |
| `legacy.fe1310c556ab02d9` | Inicialização em {0:0}s. | Boot time: {0:0}s. |
| `legacy.fe39b94724bcc314` | --jogo <id> [[--confirmar]] [[--vrr]] | --game <id> [[--confirm]] [[--vrr]] |
| `legacy.fe8d8d2b815b8186` | O winget (Instalador de Aplicativo) não foi encontrado para reinstalar {0}. Instale-o pela Microsoft Store e use Reverter tudo de novo; o backup continua guardado. | winget (App Installer) was not found to reinstall {0}. Install it from Microsoft Store and run Revert all again; the backup is still available. |
| `legacy.fede15636137bfc3` | [grey]Gargalo no jogo: {0}.[/] | [grey]In-game bottleneck: {0}.[/] |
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
| `metrics.area.audio` | Áudio | Audio |
| `metrics.area.cpu` | CPU | CPU |
| `metrics.area.display` | Monitor | Display |
| `metrics.area.energy` | Energia | Energy |
| `metrics.area.frames` | Frames | Frames |
| `metrics.area.gpu` | GPU | GPU |
| `metrics.area.latency` | Latência | Latency |
| `metrics.area.memory` | Memória | Memory |
| `metrics.area.network` | Rede | Network |
| `metrics.area.storage` | Armazenamento | Storage |
| `metrics.area.streaming` | Streaming | Streaming |
| `metrics.area.system` | Sistema | System |
| `metrics.captureSpikeProcess` | {0}; CPU {1}%; I/O {2}; quadro {3} ms — correlação temporal, não causa comprovada | {0}; CPU {1}%; I/O {2}; frame {3} ms — temporal correlation, not confirmed cause |
| `metrics.captureSpikeUnavailable` | Quadro {0} ms; processo provável indisponível perto deste pico | Frame {0} ms; likely process unavailable near this peak |
| `metrics.coreParkingAc` | AC mínimo de núcleos liberados: {0}% | AC minimum unparked cores: {0}% |
| `metrics.coreParkingDc` | Bateria mínimo de núcleos liberados: {0}% | DC minimum unparked cores: {0}% |
| `metrics.coverage` | Cobertura | Coverage |
| `metrics.ecoQosProcesses` | EcoQoS declarado em {0} de {1} processos consultáveis | EcoQoS declared by {0} of {1} readable processes |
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
| `monitor.energySessionEnded` | A sessão local do PresentMon terminou. O FPS/W ficará indisponível até o jogo reiniciar. | The local PresentMon session ended. FPS/W will stay unavailable until the game restarts. |
| `monitor.energyStartFailed` | FPS/W indisponível: não foi possível iniciar o PresentMon ({0}). | FPS/W unavailable: PresentMon could not start ({0}). |
| `monitor.hint` | Atualiza a cada segundo. Pressione qualquer tecla para sair. | Refreshes every second. Press any key to exit. |
| `monitor.max` | Máx. | Max |
| `monitor.mean` | Média | Mean |
| `monitor.min` | Mín. | Min |
| `monitor.no` | não | no |
| `monitor.noJson` | O --monitor não tem saída JSON. Use --csv para gravar as leituras. | --monitor has no JSON output. Use --csv to record the readings. |
| `monitor.noSources` | Nenhuma fonte de leitura ficou disponível neste PC. | No reading source is available on this PC. |
| `monitor.noStreamingFindings` | Nenhum alerta de streaming com evidência suficiente nesta captura. | No streaming alert has enough evidence in this capture. |
| `monitor.now` | Agora | Now |
| `monitor.obsOptIn` | OBS habilitado por solicitação; somente leitura e conexão limitada a 127.0.0.1. | OBS was enabled by request; read-only and restricted to 127.0.0.1. |
| `monitor.streamingFindings` | Alertas de streaming | Streaming alerts |
| `monitor.yes` | sim | yes |
| `network.natMenu` | Consultar NAT/UPnP (somente leitura) | Read NAT/UPnP (read-only) |
| `network.stunEndpoint` | Endpoint reflexivo observado: {0}:{1}. Isso não determina o tipo de NAT. | Observed reflexive endpoint: {0}:{1}. This does not determine NAT type. |
| `network.stunMappingObserved` | STUN respondeu com um endpoint mapeado | STUN replied with a mapped endpoint |
| `network.stunNoResponse` | Sem resposta STUN; o servidor pode estar indisponível ou bloqueado pela rede. | No STUN response; the server may be unavailable or blocked by the network. |
| `network.stunNoResponseShort` | STUN sem resposta | STUN did not reply |
| `network.stunNotRequested` | STUN não consultado | STUN not queried |
| `network.stunOptIn` | Consultar um servidor STUN público? Ele receberá o endereço IP e a porta públicos mapeados para este PC. | Query a public STUN server? It will receive the public IP address and port mapped to this PC. |
| `network.upnpMappings` | {0} mapeamento(s) de porta UPnP visível(is) ao Windows neste PC | {0} UPnP port mapping(s) visible to Windows on this PC |
| `network.upnpUnavailable` | mapeamentos UPnP indisponíveis | UPnP mappings unavailable |
| `network.wlanCaptureConfirm` | Iniciar captura ETW local de 20 segundos? Deixe um jogo da matriz aberto; nenhum arquivo ETL, SSID ou conteúdo da rede será salvo. | Start a local 20-second ETW capture? Leave a game from the catalog open; no ETL file, SSID, or network content will be saved. |
| `network.wlanCaptureMenu` | Capturar varreduras Wi-Fi durante o jogo (20 s) | Capture Wi-Fi scans during a game (20 s) |
| `network.wlanElevationRequired` | A captura WLAN ETW requer que o NOVAIS boost esteja elevado. Nenhuma captura foi iniciada. | WLAN ETW capture requires NOVAIS boost to be elevated. No capture was started. |
| `network.wlanNoGame` | Nenhum processo de jogo conhecido foi observado. A amostra NW-12 ficará indisponível. | No known game process was observed. The NW-12 sample will be unavailable. |
| `network.wlanNoScans` | Nenhuma solicitação de varredura WLAN foi observada durante a captura. | No WLAN scan request was observed during the capture. |
| `network.wlanScanAdvice` | A coincidência temporal não prova que a varredura causou travadas. Confira o driver e repita a captura em uma partida se o problema persistir. | Temporal co-occurrence does not prove the scan caused stutter. Check the driver and repeat the capture in a match if the issue persists. |
| `network.wlanScanDetail` | O Windows registrou {0} solicitação(ões) de varredura WLAN enquanto um executável de jogo conhecido estava ativo. | Windows recorded {0} WLAN scan request(s) while a known game executable was active. |
| `network.wlanScanTitle` | Solicitação de varredura WLAN durante um jogo | WLAN scan request during a game |
| `notebook.battery.label` | Bateria | Battery |
| `notebook.graphics.label` | GPU híbrida/MUX | Hybrid GPU/MUX |
| `notebook.graphics.value` | painel interno: {0} · fonte: {1} | internal panel: {0} · source: {1} |
| `notebook.manufacturer.label` | Modo do fabricante | Manufacturer mode |
| `notebook.power.ac` | tomada | AC power |
| `notebook.power.battery` | bateria | battery |
| `notebook.power.label` | Fonte de energia | Power source |
| `notebook.power.unknown` | indisponível | unavailable |
| `obs.configureCleared` | Senha protegida removida; conexões sem autenticação podem usar --monitor --obs. | Protected password removed; unauthenticated OBS can use --monitor --obs. |
| `obs.configureFailed` | Não foi possível proteger a senha OBS ({0}). | Could not protect the OBS password ({0}). |
| `obs.configureHelp` | Guarda a senha local do obs-websocket com DPAPI CurrentUser; a integração continua desligada até usar --monitor --obs. | Stores the local obs-websocket password with DPAPI CurrentUser; integration stays off until --monitor --obs is used. |
| `obs.configureInteractive` | A configuração da senha OBS exige um terminal interativo. | OBS password setup requires an interactive terminal. |
| `obs.configurePrompt` | Digite a senha do obs-websocket local (a entrada não será exibida; Enter vazio remove a senha salva): | Enter the local obs-websocket password (input is hidden; empty Enter removes the saved password): |
| `obs.configureSaved` | Senha protegida para este usuário do Windows. Para conectar, use --monitor --obs. | Password protected for this Windows user. Use --monitor --obs to connect. |
| `obsCost.badRounds` | Use --rodadas com um número inteiro de 3 a 5. | Use --rodadas with a whole number from 3 to 5. |
| `obsCost.cancelled` | A captura foi cancelada; nenhum resultado A/B foi gerado. | Capture was cancelled; no A/B result was produced. |
| `obsCost.captureFailed` | A captura falhou ({0}); o resultado A/B foi cancelado. | Capture failed ({0}); the A/B result was cancelled. |
| `obsCost.ci` | IC 95% | 95% CI |
| `obsCost.commandHelp` | Compara 3 a 5 rodadas de FPS com OBS gravando localmente e parado; gera intervalo de confiança, sem transmissão. | Compares 3 to 5 rounds of FPS with OBS recording locally and stopped; reports a confidence interval, without streaming. |
| `obsCost.confirm` | Prepare o estado acima e confirme para capturar. | Prepare the state above and confirm to capture. |
| `obsCost.costNegative` | O 1% low melhorou nesta captura | The 1% low improved during this capture |
| `obsCost.costProven` | Custo no 1% low comprovado | 1% low cost was supported |
| `obsCost.delta` | Diferença gravando × parado | Recording vs stopped difference |
| `obsCost.gameMissing` | O jogo catalogado '{0}' não foi detectado. | Catalogued game '{0}' was not detected. |
| `obsCost.localOnly` | Use gravação local no OBS; não inicie transmissão para uma plataforma. O jogo precisa estar aberto. | Use local OBS recording; do not start a platform stream. The game must be running. |
| `obsCost.method` | O teste alterna {0} a {1} rodadas de 40 s; descarta os primeiros {3} s e analisa {2} s úteis. | The test alternates {0} to {1} rounds of 40 s; discards the first {3} s and analyzes {2} s of usable data. |
| `obsCost.metric` | Métrica | Metric |
| `obsCost.missingGame` | Informe o ID do jogo depois de --obs-custo. | Enter a game ID after --obs-custo. |
| `obsCost.noCostProven` | Sem custo comprovado: o IC inclui zero | No cost supported: the CI includes zero |
| `obsCost.noJson` | Este teste exige interação. Execute sem --json. | This test requires interaction. Run without --json. |
| `obsCost.p99` | Frametime p99 (ms) | Frame time p99 (ms) |
| `obsCost.presentMonMissing` | PresentMon {0} não foi encontrado. | PresentMon {0} was not found. |
| `obsCost.recording` | OBS gravando local | OBS recording locally |
| `obsCost.reportSaved` | Relatório medido salvo em {0}. | Measured report saved to {0}. |
| `obsCost.resultsTitle` | Comparação OBS — {0} | OBS comparison — {0} |
| `obsCost.step` | Rodada {0}/{1}: estado {2}, jogo {3}. | Round {0}/{1}: state {2}, game {3}. |
| `obsCost.stopped` | OBS parado | OBS stopped |
| `obsCost.summary` | Custo de {0:0.00}% no 1% low (IC 95%: {1:0.00}% a {2:0.00}%). {3}. Bootstrap: {4} reamostragens. | Measured 1% low cost: {0:0.00}% (95% CI: {1:0.00}% to {2:0.00}%). {3}. Bootstrap: {4} resamples. |
| `obsCost.title` | Custo da gravação OBS: {0} | OBS recording cost: {0} |
| `optimization.excluded` | Excluído do plano: {0} — {1} | Excluded from the plan: {0} — {1} |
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
| `problems.action` | Ação sugerida: {0} | Suggested action: {0} |
| `problems.actionColumn` | Ação | Action |
| `problems.communityTitle` | Evidência coletiva por classe (não medida neste PC) | Community evidence by class (not measured on this PC) |
| `problems.cost.high` | Impacto estimado no diagnóstico: alto ({0} pontos) | Estimated diagnostic impact: high ({0} points) |
| `problems.cost.low` | Impacto estimado no diagnóstico: baixo ({0} pontos) | Estimated diagnostic impact: low ({0} points) |
| `problems.cost.medium` | Impacto estimado no diagnóstico: médio ({0} pontos) | Estimated diagnostic impact: medium ({0} points) |
| `problems.empty` | Nenhum problema encontrado. | No problems found. |
| `problems.gainColumn` | Ganho medido neste PC | Gain measured on this PC |
| `problems.impactColumn` | Impacto | Impact |
| `problems.measuredGain` | Ganho medido neste PC: {0:F2}% (IC 95%: {1:F2}% a {2:F2}%). | Measured gain on this PC: {0:F2}% (95% CI: {1:F2}% to {2:F2}%). |
| `problems.measuredLoss` | Piora medida neste PC: {0:F2}% (IC 95%: {1:F2}% a {2:F2}%). | Measured loss on this PC: {0:F2}% (95% CI: {1:F2}% to {2:F2}%). |
| `problems.noProvenGain` | Sem ganho comprovado: o IC de 95% cruza zero. | No proven gain: the 95% CI crosses zero. |
| `problems.notMeasured` | Ganho não medido neste PC. | Gain not measured on this PC. |
| `problems.problemColumn` | Problema | Problem |
| `problems.title` | Problemas encontrados | Problems found |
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
| `repair.crashAfterAdjustment` | Um travamento de jogo registrado em {2:dd/MM/yyyy HH:mm} ocorreu após o backup mais recente do grupo {0} ({1:dd/MM/yyyy HH:mm}). | A game crash recorded at {2:MM/dd/yyyy HH:mm} happened after the latest backup of the {0} group ({1:MM/dd/yyyy HH:mm}). |
| `repair.crashApplyRevert` | Aplicar a reversão revisada desse grupo? | Apply the reviewed revert of this group? |
| `repair.crashCorrelationOnly` | A ordem no histórico sugere uma relação, mas não prova que o ajuste causou o travamento. | The history suggests a relationship, but it does not prove the adjustment caused the crash. |
| `repair.crashHistoryUnavailable` | Não foi possível consultar o histórico de ajustes: {0} | Could not inspect the adjustment history: {0} |
| `repair.crashOpenTerminal` | No terminal, use Modo Reparar para simular e revisar essa reversão. | Open Repair mode in the terminal to simulate and review this revert. |
| `repair.crashPreviewRevert` | Revisar a reversão simulada desse grupo? | Review a simulated revert of this group? |
| `repair.crashReverted` | O grupo selecionado foi revertido. Reinicie se algum ajuste exigia isso. | The selected group was reverted. Restart if any adjustment required it. |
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
| `repair.shader-cache.description` | Move para backup os caches DirectX e de drivers gráficos encontrados nas pastas convencionais deste usuário. O sistema, o driver e os jogos recriam os caches; na primeira partida, o carregamento pode demorar mais e ocorrerem travadas. Feche jogos e programas gráficos antes de aplicar. Pastas desconhecidas ou em outros locais não são incluídas. | Moves DirectX and graphics-driver caches found in this user's conventional folders to a backup. Windows, the driver and games rebuild these caches; the first game launch may take longer and stutter. Close games and graphics applications before applying. Unknown folders and other locations are not included. |
| `repair.shader-cache.name` | Cache de shaders acumulado | Accumulated shader cache |
| `repair.shader-cache.risk` | Médio. Os caches são reconstruídos e a primeira partida pode carregar mais devagar. O backup permanece no disco até a reversão. | Medium. Caches are rebuilt and the first launch may load more slowly. The backup remains on disk until reverted. |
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
| `runReport.field.antiCheats` | Anti-cheats detectados | Detected anti-cheats |
| `runReport.field.appVersion` | Versão do aplicativo | App version |
| `runReport.field.architecture` | Arquitetura | Architecture |
| `runReport.field.averageFpsAfter` | FPS médio depois | Average FPS after |
| `runReport.field.averageFpsBefore` | FPS médio antes | Average FPS before |
| `runReport.field.backupId` | ID do backup | Backup ID |
| `runReport.field.coefficientVariation` | CV do GN-02 | GN-02 CV |
| `runReport.field.comment` | Comentário | Comment |
| `runReport.field.confidenceInterval` | IC 95% | 95% CI |
| `runReport.field.continuing` | Continua | Continuing |
| `runReport.field.cost` | custo estimado | estimated cost |
| `runReport.field.cpu` | CPU | CPU |
| `runReport.field.currentRefreshRate` | taxa atual | current refresh rate |
| `runReport.field.dataSent` | Dados enviados | Data sent |
| `runReport.field.displays` | Monitores | Displays |
| `runReport.field.driver` | driver | driver |
| `runReport.field.duration` | Duração | Duration |
| `runReport.field.error` | Erro | Error |
| `runReport.field.excluded` | Excluídos | Excluded |
| `runReport.field.exclusionReason` | motivo | reason |
| `runReport.field.formFactor` | Tipo de PC | PC form factor |
| `runReport.field.gainIndex` | Índice GN-01 | GN-01 index |
| `runReport.field.game` | Jogo | Game |
| `runReport.field.gpu` | GPU | GPU |
| `runReport.field.healthScore` | Nota de saúde | Health score |
| `runReport.field.included` | Incluídos | Included |
| `runReport.field.installationId` | ID anônimo da instalação | Anonymous installation ID |
| `runReport.field.latencyAfter` | Latência depois | Latency after |
| `runReport.field.latencyBefore` | Latência antes | Latency before |
| `runReport.field.maximumRefreshRate` | máxima | maximum |
| `runReport.field.memoryChannels` | Canais de memória | Memory channels |
| `runReport.field.memoryProfile` | Perfil de memória | Memory profile |
| `runReport.field.memorySpeed` | Velocidade da memória | Memory speed |
| `runReport.field.metric` | Métrica | Metric |
| `runReport.field.mode` | Modo | Mode |
| `runReport.field.new` | Novo | New |
| `runReport.field.notMeasuredReason` | Ganho não medido | Gain not measured |
| `runReport.field.onBattery` | Na bateria | On battery |
| `runReport.field.onePercentLowAfter` | 1% low depois | 1% low after |
| `runReport.field.onePercentLowBefore` | 1% low antes | 1% low before |
| `runReport.field.payloadSha256` | Hash SHA-256 do JSON | JSON SHA-256 hash |
| `runReport.field.pcName` | Nome do PC | PC name |
| `runReport.field.power` | Energia | Power source |
| `runReport.field.problem` | Problema | Problem |
| `runReport.field.profile` | Perfil | Profile |
| `runReport.field.ram` | RAM | RAM |
| `runReport.field.rating` | Nota (1 a 5) | Rating (1 to 5) |
| `runReport.field.repairResult` | Reparo | Repair |
| `runReport.field.requiresRestart` | Requer reinício | Restart required |
| `runReport.field.resolved` | Resolvido | Resolved |
| `runReport.field.restorePointCreated` | Ponto de restauração criado | Restore point created |
| `runReport.field.restorePointSkipReason` | Motivo para não criar o ponto | Why a restore point was not created |
| `runReport.field.rounds` | Rodadas | Rounds |
| `runReport.field.savedValueCount` | Valores guardados | Values backed up |
| `runReport.field.selectedLevel` | Nível escolhido | Selected level |
| `runReport.field.sentAt` | Enviado em | Sent at |
| `runReport.field.stageDuration` | Tempo da etapa | Stage duration |
| `runReport.field.startedAt` | Início | Started at |
| `runReport.field.status` | Situação | Status |
| `runReport.field.storage` | Armazenamento | Storage |
| `runReport.field.userConsentGiven` | Consentimento registrado | Consent recorded |
| `runReport.field.valueAfter` | lido depois | read after |
| `runReport.field.valueBefore` | antes | before |
| `runReport.field.valueExpected` | esperado | expected |
| `runReport.field.verified` | confirmado | verified |
| `runReport.field.warning` | Aviso | Warning |
| `runReport.field.windowsBuild` | Build do Windows | Windows build |
| `runReport.field.windowsEdition` | Edição do Windows | Windows edition |
| `runReport.field.windowsVersion` | Windows | Windows |
| `runReport.metric.ramFree` | RAM livre | Free RAM |
| `runReport.metric.topProcessEntries` | Entradas de processos em segundo plano | Background process entries |
| `runReport.opinion.commentPrompt` | Comentário opcional (até 500 caracteres; Enter para pular): | Optional comment (up to 500 characters; press Enter to skip): |
| `runReport.opinion.commentTruncated` | O comentário passou de {0} caracteres e foi limitado a esse tamanho. | The comment exceeded {0} characters and was shortened to that limit. |
| `runReport.opinion.prompt` | Seu PC ficou melhor? Dê uma nota de 1 a 5 (Enter para pular): | Did your PC feel better? Rate it from 1 to 5 (press Enter to skip): |
| `runReport.opinion.ratingInvalid` | Digite um número de 1 a 5 ou pressione Enter para pular. | Enter a number from 1 to 5 or press Enter to skip. |
| `runReport.protection.noChange` | nenhum ajuste alterou o sistema nesta execução | no adjustment changed the system in this run |
| `runReport.protection.simulation` | ponto de restauração não criado: execução simulada | restore point not created: simulated run |
| `runReport.saved` | Relatórios da execução salvos em {0}. | Run reports saved to {0}. |
| `runReport.saveFallback` | A pasta compartilhada não está acessível; salvando os relatórios na pasta privada {0}. | The shared folder is unavailable; saving reports to the private folder {0}. |
| `runReport.section.consent` | Consentimento | Consent |
| `runReport.section.diagnosisAfter` | Diagnóstico depois | After diagnosis |
| `runReport.section.diagnosisBefore` | Diagnóstico antes | Before diagnosis |
| `runReport.section.errorsAndWarnings` | Erros e avisos | Errors and warnings |
| `runReport.section.hardwareAndSystem` | Hardware e sistema | Hardware and system |
| `runReport.section.identification` | Identificação | Identification |
| `runReport.section.measurement` | Medição | Measurement |
| `runReport.section.plan` | Plano | Plan |
| `runReport.section.protection` | Proteção | Protection |
| `runReport.section.repairs` | Reparos | Repairs |
| `runReport.section.testerOpinion` | Opinião do testador | Tester feedback |
| `runReport.section.tweakResults` | Resultado por ajuste | Results by tweak |
| `runReport.stage.apply` | aplicação | apply |
| `runReport.stage.run` | execução | run |
| `runReport.title` | Relatório da execução | Run report |
| `runReport.value.apply` | aplicação | apply |
| `runReport.value.detected` | detectado; não aplicado | detected; not applied |
| `runReport.value.level.competitive` | competitivo | competitive |
| `runReport.value.level.extreme` | extremo | extreme |
| `runReport.value.level.safe` | seguro | safe |
| `runReport.value.no` | não | no |
| `runReport.value.notAvailable` | indisponível | unavailable |
| `runReport.value.notMeasured` | ganho não medido | gain not measured |
| `runReport.value.redacted` | [removido] | [redacted] |
| `runReport.value.severity.critical` | crítico | critical |
| `runReport.value.severity.info` | informação | info |
| `runReport.value.severity.warning` | aviso | warning |
| `runReport.value.simulation` | simulação | simulation |
| `runReport.value.simulationSkipped` | execução simulada ou cancelada; não aplicado | simulated or cancelled run; not applied |
| `runReport.value.unverified` | não | no |
| `runReport.value.verified` | sim | yes |
| `runReport.value.yes` | sim | yes |
| `runReport.warning.backupReadFailed` | Não foi possível ler o backup ativo: {0} | Could not read the active backup: {0} |
| `runReport.warning.bootProtection` | Não foi possível agendar a proteção após reinício: {0} | Could not schedule protection after restart: {0} |
| `runReport.warning.simulation` | Esta execução foi simulada ou cancelada; nenhum ajuste pendente foi aplicado. | This run was simulated or canceled; no pending tweak was applied. |
| `servers.source` | Fonte oficial: {0} | Official source: {0} |
| `settings.aboveNormal` | Acima do normal | Above normal |
| `settings.backgroundCpuSets` | Segundo plano nos E-cores / CCD sem V-Cache | Background apps on E-cores / CCD without V-Cache |
| `settings.beta` | Relatórios do programa beta | Beta program reports |
| `settings.betaDelete` | Pedir exclusão dos dados beta | Request beta data deletion |
| `settings.browsers` | Limpar cache dos navegadores | Clean browser caches |
| `settings.community` | Base anônima de resultados (F21) | Anonymous results database (F21) |
| `settings.efficiency` | Modo de eficiência no segundo plano | Efficiency mode for background apps |
| `settings.errors` | Relatório de erros (exceção e rastreamento sanitizado) | Error reports (exception and sanitized stack trace) |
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
| `settings.pcName` | Nome escolhido para este PC | Name chosen for this PC |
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
| `shaderCache.ageUnknown` | idade indisponível | age unavailable |
| `shaderCache.backupAlreadyExists` | Já existe um backup de cache em {0}. Reverta a reparação anterior antes de iniciar outra. | A cache backup already exists at {0}. Revert the previous repair before starting another. |
| `shaderCache.backupMissing` | O backup necessário para restaurar o cache não foi encontrado: {0}. | The backup required to restore the cache was not found: {0}. |
| `shaderCache.backupPresent` | Backup salvo; os caches atuais têm {0} pasta(s), {1} arquivo(s) e {2} bytes. | Backup saved; current caches have {0} folder(s), {1} file(s) and {2} bytes. |
| `shaderCache.empty` | Nenhum cache conhecido encontrado; nada será alterado. | No known cache was found; nothing will change. |
| `shaderCache.metric.ageUnknown` | idade indisponível | age unavailable |
| `shaderCache.metric.empty` | Nenhum arquivo nas pastas convencionais | No files in the conventional folders |
| `shaderCache.metric.summary` | {0} arquivo(s) · {1} bytes · o mais antigo há {2} dia(s) | {0} file(s) · {1} bytes · oldest is {2} day(s) |
| `shaderCache.reparsePoint` | A pasta contém um link ou ponto de nova análise e foi ignorada para evitar acesso fora do cache: {0}. | The folder contains a link or reparse point and was skipped to prevent access outside the cache: {0}. |
| `shaderCache.restoreConflict` | A pasta {0} recebeu arquivos depois da limpeza. Feche os programas gráficos e mova esses arquivos antes de reverter; o backup original está preservado em {1}. | Folder {0} received files after cleanup. Close graphics applications and move those files before reverting; the original backup is preserved at {1}. |
| `shaderCache.summary` | {0} pasta(s), {1} arquivo(s), {2} bytes; arquivo mais antigo: {3} UTC | {0} folder(s), {1} file(s), {2} bytes; oldest file: {3} UTC |
| `shaderCache.target` | Pastas convencionais de cache de shaders deste usuário | Conventional shader-cache folders for this user |
| `shaderCache.unknownBackupPath` | O backup do cache contém caminhos desconhecidos ou foi alterado. Nenhuma pasta será removida. | The cache backup contains unknown paths or was changed. No folders will be removed. |
| `stability.gameCrash.area` | Falhas de jogos | Game failures |
| `stability.gameCrash.detail` | Executável: {0}. Evento mais recente: {1:g}. A proximidade temporal com um ajuste não comprova que ele causou a falha. | Executable: {0}. Latest event: {1:g}. Timing near an adjustment does not prove it caused the failure. |
| `stability.gameCrash.recommendation` | Compare o horário com o histórico de ajustes. Reverta somente um grupo recente relacionado ao jogo se a falha começou depois dele e confirme o resultado. | Compare the event time with adjustment history. Revert only a recent group related to the game if the failure began afterward, then confirm the result. |
| `stability.gameCrash.title.many` | Falhas em {0}: {1} eventos nos últimos {2} dias | Failures in {0}: {1} events in the last {2} days |
| `stability.gameCrash.title.one` | Falha em {0}: {1} evento nos últimos {2} dias | Failure in {0}: {1} event in the last {2} days |
| `stability.gpuTdr.detail` | Eventos Display 4101: {0}; eventos do driver NVIDIA: {1}; arquivos recentes em LiveKernelReports: {2}; dumps WATCHDOG identificados: {3}. As fontes podem descrever o mesmo incidente. | Display 4101 events: {0}; NVIDIA driver events: {1}; recent LiveKernelReports files: {2}; recognized WATCHDOG dumps: {3}. These sources may describe the same incident. |
| `stability.gpuTdr.eventsTitle.many` | Driver de vídeo reiniciou {0} vezes nos últimos {1} dias | Display driver reset {0} times in the last {1} days |
| `stability.gpuTdr.eventsTitle.one` | Driver de vídeo reiniciou {0} vez nos últimos {1} dias | Display driver reset {0} time in the last {1} days |
| `stability.gpuTdr.recommendation` | Confira horário e módulo nos eventos e relatórios. Reverta overclock ou ajuste recente de GPU e valide temperaturas, alimentação e versão do driver. | Check the event and report time and module. Revert recent GPU overclocks or adjustments, then validate temperatures, power, and driver version. |
| `stability.gpuTdr.reportsTitle` | Relatório(s) recente(s) de falha de vídeo: {0} | Recent display failure report(s): {0} |
| `stability.gpuTdr.unknown` | indisponível | unavailable |
| `stability.wheaCorrected.detail` | O Windows registrou erros corrigidos. Eles podem estar ligados a CPU, RAM, PCIe, placa-mãe ou firmware; o evento não identifica sozinho uma peça defeituosa. | Windows recorded corrected errors. They may involve the CPU, memory, PCIe, motherboard, or firmware; the event alone does not identify a defective part. |
| `stability.wheaCorrected.recommendation` | Confira o componente e os dados do evento no Visualizador de Eventos. Se os registros se repetirem, reverta ajustes recentes de CPU, memória ou PCIe e valide a estabilidade em configurações padrão. | Inspect the component and event details in Event Viewer. If entries recur, revert recent CPU, memory, or PCIe adjustments and validate stability at default settings. |
| `streaming.encoderSaturated.advice` | Reduza a carga do encoder ou use um preset menos exigente. O NOVAIS não altera o encoder nem o OBS. | Reduce encoder load or choose a less demanding preset. NOVAIS does not change the encoder or OBS. |
| `streaming.encoderSaturated.detail` | O uso do mesmo engine VideoEncode ficou em 95% ou mais por três amostras consecutivas. | The same VideoEncode engine reported 95% or higher utilization for three consecutive samples. |
| `streaming.encoderSaturated.title` | Encoder de vídeo próximo da saturação | Video encoder near saturation |
| `streaming.outputCongestion.advice` | Confira as estatísticas de rede e de codificação no OBS; este indicador não diagnostica a causa do congestionamento. | Check OBS network and encoding statistics; this indicator does not diagnose the cause of the congestion. |
| `streaming.outputCongestion.detail` | A saída acumulou {0} quadro(s) pulado(s) enquanto o OBS reportava {1:P0} de congestionamento de rede. Isso identifica a saída com congestionamento, não o motivo que o provocou. | The output accumulated {0} skipped frame(s) while OBS reported {1:P0} network congestion. This identifies congestion on the output, not what caused it. |
| `streaming.outputCongestion.title` | OBS registra congestionamento na saída de rede | OBS reports congestion on the network output |
| `streaming.priority.belowNormal` | abaixo do normal | below normal |
| `streaming.priority.idle` | ociosa | idle |
| `streaming.priority.normal` | normal | normal |
| `streaming.profileMetric.cost` | ST-03: custo medido no 1% low durante gravação local, via --obs-custo <game-id>; não inicia transmissão. | ST-03: measured 1% low cost during local recording via --obs-custo <game-id>; it does not start a stream. |
| `streaming.profileMetric.encoder` | ST-01: uso específico do encoder de vídeo, quando a fonte compatível estiver disponível. | ST-01: video encoder specific usage when a supported source is available. |
| `streaming.profileMetric.obs` | ST-02: estatísticas locais do OBS somente com --monitor --obs; saída e congestionamento não identificam sozinhos a causa. | ST-02: local OBS statistics only with --monitor --obs; output congestion alone does not identify the cause. |
| `streaming.profileMetricsTitle` | Métricas do perfil streamer | Streamer profile metrics |
| `streaming.sharedGpu.advice` | Revise a configuração de captura e de prioridade por conta própria. O NOVAIS apenas informa a leitura e não altera prioridades. | Review capture and priority settings yourself. NOVAIS only reports the reading and does not change priorities. |
| `streaming.sharedGpu.detail` | {0} e OBS têm atividade na mesma GPU ({1}); a prioridade do processo do jogo é {2}. | {0} and OBS have activity on the same GPU ({1}); the game process priority is {2}. |
| `streaming.sharedGpu.title` | OBS e jogo compartilham GPU com prioridade normal | OBS and game share a GPU at normal game priority |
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
| `tweakOutcome.reason.antiCheat` | proteção de anti-cheat | anti-cheat protection |
| `tweakOutcome.reason.experimental` | ajuste experimental ou sem evidência suficiente | experimental tweak or insufficient evidence |
| `tweakOutcome.reason.hardware` | hardware incompatível | incompatible hardware |
| `tweakOutcome.reason.level` | fora do nível escolhido | outside the selected level |
| `tweakOutcome.reason.managedPc` | PC gerenciado por uma organização (somente leitura) | PC managed by an organization (read-only) |
| `tweakOutcome.reason.unreadable` | não foi possível ler o estado | could not read the current state |
| `tweakOutcome.reason.userDeselected` | desmarcado pelo usuário | deselected by the user |
| `tweakOutcome.reason.windowsVersion` | versão do Windows incompatível | incompatible Windows version |
| `tweakOutcome.status.alreadySet` | já estava aplicado | already applied |
| `tweakOutcome.status.appliedUnverified` | aplicado, sem confirmação | applied, not verified |
| `tweakOutcome.status.appliedVerified` | aplicado e confirmado | applied and verified |
| `tweakOutcome.status.failed` | falhou e foi desfeito | failed and reverted |
| `tweakOutcome.status.reverted` | revertido | reverted |
| `tweakOutcome.status.skipped` | ignorado | skipped |
| `uninstall.removedNvidiaProfiles` | {0} perfil(is) NVIDIA próprios removido(s). | {0} NOVAIS boost NVIDIA profile(s) removed. |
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
