# Lançamento do NOVAIS boost

## 1. Antes de cada versão

1. `pwsh .\scripts\changelog.ps1 -Version X.Y.Z` e revise o `CHANGELOG.md`.
2. `pwsh .\scripts\build.ps1 -Version X.Y.Z` com a assinatura (abaixo): compila sem avisos, roda os testes, publica, assina e
   gera `SHA256.txt` e `latest.json`.
3. Numa VM: `pwsh .\scripts\vm-test.ps1 -IUnderstandThisIsAVm` (nível 3 → reverter → registro igual ao de antes).
4. Rode o checklist de testes manuais abaixo em uma **máquina virtual** com Windows 11 limpo e em pelo menos
   um PC real de cada tipo: AMD + NVIDIA, Intel + NVIDIA, AMD + Radeon, notebook.
5. `git tag vX.Y.Z`, crie o release `vX.Y.Z` no GitHub e envie `NOVAIS boost.exe`, `latest.json`, `SHA256.txt` e o `.zip` da pasta.
6. Envie o exe à Microsoft (WDSI, seção 3).

### Instalação a partir do ZIP (F24 e F25)

- [ ] Em uma VM Windows 11 x64 limpa, com internet, pelo menos 3 GB livres e sem SDK do .NET, Git ou PowerShell 7,
      extraia o ZIP dos fontes em uma pasta com acento e espaço, como `Área de Trabalho\NOVAIS boost`.
- [ ] Cronometre do clique em `INSTALAR.cmd` até o aplicativo aberto. Meta de menos de 5 minutos. Verifique o SDK
      local em `.dotnet\`, os arquivos em `%LOCALAPPDATA%\Programs\NOVAIS boost` e os atalhos no Menu Iniciar e na
      Área de Trabalho. Repita com o app fechado. Meta de menos de 1 minuto na segunda execução.
- [ ] Rode `INSTALAR.cmd -SoDiagnostico -SemAtalhos`. Confira código `0`, o EXE em `artifacts\diagnostic-publish`,
      `artifacts\install.log`, os módulos de RAM ou o aviso em destaque `memory-unreadable` e a ausência de UAC.
- [ ] No executável publicado, rode `--doctor` e as opções `--doctor --json`, `--diagnostico --json`, `--simular --json`
      e `--reparar --json`. Confira um documento JSON no stdout de cada modo e o SHA256 verde do PresentMon no `--doctor`.
- [ ] Na VM, rode `INSTALAR.cmd -Desinstalar`, recuse apagar os dados e verifique a remoção dos atalhos e da pasta instalada.
      Confirme que `%ProgramData%\NOVAIS boost` continua disponível com os backups.
- [ ] Em um notebook na tomada e na bateria, a simulação bloqueia o plano de desktop, MSI, os ajustes de energia da placa
      de rede, a moderação de interrupções e o modo de desempenho máximo da GPU.

### Validação do SDK e da detecção de hardware (F25b)

- [ ] Em um checkout sem `.dotnet\`, rode `INSTALAR.cmd -SoDiagnostico -SemAtalhos -ForcarSdkLocal`. Mesmo com SDK
      do sistema, o instalador instala o SDK local. Confira `.dotnet\dotnet.exe` e a linha `Instalando o SDK do .NET`
      em `artifacts\install.log`. Com o SDK local presente, a segunda execução deve reutilizá-lo.
- [ ] Com o Windows Sandbox já ativo, rode `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sandbox-test.ps1`.
      O teste arquiva o `HEAD` e verifica o diagnóstico, a instalação do SDK local e o CRLF do `INSTALAR.cmd`.
      Confira `artifacts\sandbox-*\results\resultado.json`. Com o Sandbox indisponível, o script informa como
      habilitá-lo em Recursos do Windows e retorna código 3.
- [ ] Compare a standby de `--doctor --json` com **Monitor de Recursos → Memória**, com diferença de até 10% entre
      amostras próximas. O Guardian usa o mesmo leitor e suspende a limpeza de standby se ela ficar indisponível.
      Os testes de CPU sob carga e de DPC/ISR têm limite de 2 s por consulta WMI de contadores e encerram a medição
      com aviso se o provedor falhar. Os comandos `lodctr /R` e `winmgmt /resyncperf` são apenas referências do `--doctor`.
- [ ] Use `--diagnostico --json` e `--simular` em notebook, desktop montado e desktop com no-break. Confira a origem
      em `pc.os.formFactorSource`, o motivo dos ajustes de desktop pulados quando o tipo for desconhecido e o aviso
      ao selecionar Desktop em um notebook identificado na tela **[11] Configurações**.

### Portão V da F33

- [ ] Em um PowerShell elevado, consulte `Get-WindowsOptionalFeature -Online -FeatureName Containers-DisposableClientVM`.
      Se precisar habilitar o Windows Sandbox, execute `Enable-WindowsOptionalFeature -Online -FeatureName Containers-DisposableClientVM -All`
      e reinicie antes de prosseguir. [Documentação do Windows Sandbox](https://learn.microsoft.com/en-us/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-install).
- [ ] Publique com `pwsh .\scripts\build.ps1`. Com o Windows Sandbox já disponível, rode
      `powershell -NoProfile -File .\scripts\vm-smoke.ps1 -LaunchSandbox`. O script prepara `f33-sandbox.wsb` com
      os caminhos desta máquina. Abra `artifacts\f33-vm\resumo.md` depois que o teste terminar.
- [ ] Em uma VM Windows limpa, copie a pasta publicada e o script. Rode
      `powershell -NoProfile -File .\vm-smoke.ps1 -ExePath "C:\Pacote\NOVAIS boost.exe" -ResultsDirectory C:\Resultados\F33`.
      Guarde o resumo e os JSON. Para conferir os parâmetros sem executar o app, acrescente `-WhatIf`.
- [ ] Em uma VM Windows 11 com checkpoint, compare `--doctor --json` e `--diagnostico --json` com um plano de energia de teste
      de nome conhecido. Confira o mesmo vestígio nas duas saídas e meça o tempo do primeiro `--doctor`.
- [ ] Rode dois diagnósticos, com uma mudança reversível na VM entre eles. Confirme o histórico JSONL, a nota anterior e
      os achados adicionados, removidos ou alterados na tela e em `report.changes`. Em hardware híbrido, confira que a integrada
      omite `pcie` e que a dedicada ainda reporta o link quando a leitura estiver disponível.
- [ ] Em um endpoint de áudio da VM, compare uma conta com e outra sem acesso à subchave `FxProperties`. O ajuste deve
      aparecer somente para endpoints cujo acesso à gravação passou na detecção. Na conta padrão, rode
      `--simular --extremo --json` e confirme que o ID `audio-enhancements` está ausente. Repita em uma conta com
      permissão de escrita no endpoint para confirmar que a detecção consegue oferecer o ajuste.
- [ ] Use o menu de revisão e uma ação reversível na VM. Interrompa a reversão antes do backup, entre escritas e após a
      última escrita. Inicie de novo, execute “Reverter tudo” e compare com o estado original. Confira a indicação de
      operação pendente e o fechamento do backup. Os testes com fakes cobrem os 18 tipos de ação.
- [ ] Valide o PresentMon do build de desenvolvimento com o cache presente e ausente, e execute uma captura em VM com
      acesso a GPU ou em bancada separada. Confira os dois tipos de low FPS e as classes de travadas na tela, JSON e HTML.
- [ ] Confira os artefatos de cobertura e mutação e a duração da CI no PR. Exija Core ≥ 90% de linhas, App ≥ 75%,
      mutação ≥ 83% (incluindo `Distribution`, `Community`, `GuidedSetup`, `Explain` e `DiagnosticHtml`) e CI em menos de 15 min.

### Portão V da F34

- [ ] Em um Windows limpo, rode `--metricas` e `--metricas --json`. Confira 162 métricas, nenhuma sem estado, e a mesma
      cobertura nas duas saídas.
- [ ] Rode `--monitor --segundos 600 --csv monitor.csv` com o Gerenciador de Tarefas aberto. A memória do processo deve
      ficar estável depois do primeiro minuto. Sem GPU NVIDIA, a linha `nvml` aparece como `Unavailable`.
- [ ] Em notebook desconectado da tomada, rode `--monitor --segundos 60 --csv monitor-bateria.csv` durante um jogo catalogado;
      confirme FPS/W só quando houver descarga medida. Repita na tomada, com taxa ausente e sem jogo; EN-01 deve aparecer como `—`.
- [ ] Faça o A/B na mesma cena de notebook em bateria e confira EN-01 nos dois lados. Uma taxa positiva de carga, lacuna de
      amostras, AC ou fonte desconhecida deve deixar o lado correspondente indisponível.
- [ ] Abra `monitor.csv` numa planilha: uma linha por leitura, com fonte e qualidade, sem fórmulas ativas.
- [ ] Rode `--diagnostico --json` e confira a seção `telemetry`, com a fonte de cada valor e `SY-20` listando o antivírus.
- [ ] Faça uma prova de ajustes curta e confira a tabela "Telemetria" no HTML do benchmark.

### Portão V da F35

- [ ] Grave uma captura de 60 s num jogo com Reflex (CS2 ou Fortnite) e confira a latência do PC, a barra de latência e a
      fila de render na tela e no HTML.
- [ ] Repita num jogo sem Reflex: LT-01 deve aparecer como indisponível, sem zero.
- [ ] Com frame generation ligado (DLSS-FG, FSR-FG ou AFMF), confira a contagem de quadros gerados.
- [ ] Abra o mesmo CSV no CapFrameX e rode `scripts\compare-capframex.ps1` com os valores "Average" e "P1".
      Meta: diferença ≤ 0,5%.

### Portão V da F47

- [ ] Em um PC Windows 11 de validação, faça uma prova A/B com três a cinco pares e PresentMon registrando latência PC em
      todas as rodadas. Confira GN-01, GN-02 e o IC no terminal e no HTML. Repita sem latência PC e confirme que GN-01/02
      aparecem indisponíveis.
- [ ] Repita com rodadas estáveis cujo IC cruza zero e com rodadas que ultrapassam 3% de variação. O relatório deve dizer
      “sem ganho comprovado” ou pedir repetição e ocultar percentuais/IC como ganho.
- [ ] No diagnóstico, compare a ordem, impacto, ação e estado de medição em terminal, GUI, HTML e JSON. Confirme que a
      evidência coletiva só aparece com opt-in, N ≥ 30, IC válido e aviso “não medido neste PC”.
- [ ] No teste de mouse, confira o `bInterval` do teclado e do mouse contra o USBView (Windows SDK).
- [ ] No teste de DPC/ISR (administrador), confira a linha de agendamento e a do controlador USB.

### Portão V da F27

- [ ] Em um notebook com dGPU/MUX, na tomada e na bateria, rode `--diagnostico --json` e `--monitor --segundos 60 --csv bateria.csv`;
      confira fonte, carga, descarga, autonomia, status, desgaste e ciclos, com `source` preenchido e sem alteração de energia.
- [ ] Repita em um notebook somente com iGPU e confirme que campos não expostos aparecem como indisponíveis, nunca como zero inventado.
- [ ] Com um jogo fictício e `powerPlanDuringGame: true`, desconecte a tomada: o plano salvo volta, EcoQoS é aplicado ao trabalho
      em segundo plano e, ao reconectar, o perfil de jogo volta. Se a fonte ficar desconhecida, nenhum plano agressivo é ativado.
- [ ] Confira a recomendação ASUS/Lenovo/HP/Dell/MSI sem que o app escreva no utilitário do fabricante.

### Portão V da F28

- [ ] Execute `pwsh .\scripts\f28-smoke.ps1 -Exe 'C:\NOVAIS\NOVAIS boost.exe'`. O script valida os relatórios de leitura e a disponibilidade dos níveis.
- [ ] Rode `--diagnostico --json` em um Ryzen, um Intel e, quando disponível, um Snapdragon X. Confira `pc.cpu.classification`
      com o modelo, a família e a fonte. No menu de perfil, confira a orientação de firmware para cada equipamento.
- [ ] Em um Ryzen X3D, confira separadamente o resultado da leitura de L3 do Windows pelos efeitos exibidos em `--simular`.
      Em um X3D com caches assimétricos, a simulação deve bloquear o plano personalizado.
- [ ] Em um notebook com Radeon 780M e dGPU, confira os pares `pc.gpus[].pciId` com os IDs de hardware do Gerenciador
      de Dispositivos. A classificação deve exibir a fonte, distinguir as duas GPUs e omitir o campo `pcie` na integrada.
- [ ] Em VM com GPU fora do catálogo, confira `pc.coverage.safeOnly` em `--diagnostico --json` e `effectiveLevel: "safe"`
      em `--simular --extremo --json`. Rode `--doctor --json` e confira os modelos em `system.cpuModels` e `system.gpuModels`.
- [ ] Na Radeon e na Arc do P-03, rode `--monitor --segundos 60 --csv sensores.csv`. Confira origem ADLX ou IGCL nos sensores
      disponíveis e compare clocks, temperatura, potência e VRAM com o painel oficial. Valide os quatro controles ADLX e o
      backup numa sessão de laboratório antes de habilitar a escrita para usuários.
- [ ] Rode `python3 scripts/check-anticheat.py` e confira os requisitos das entradas sinalizadas nas fontes listadas.
      Na VM, simule ajustes com um jogo protegido na lista de jogos. Verifique os avisos da matriz e a disponibilidade do nível 1.
      No laboratório, registre título, edição, modo, build do Windows, requisito informado pelo jogo e resultado em `docs/VALIDACAO.md` (P-09).

### Portão V da F29

- [ ] Em cada VM da matriz (`docs/MATRIZ_WINDOWS.md`), rode `pwsh .\scripts\vm-matrix.ps1 -IUnderstandThisIsAVm -Exe 'C:\NOVAIS\NOVAIS boost.exe'`
      e guarde `artifacts\vm-matrix\<build>-<edição>-<arquitetura>.json`. Todas as células precisam terminar com "OK" (P-01).
- [ ] No Windows 10 22H2: o aviso de fim de suporte aparece nos modos de leitura, `--json` não traz o aviso e `--aplicar 1 --confirmar`
      termina com código 1 sem criar ponto de restauração.
- [ ] No Windows 10 22H2, abra a GUI: o motivo de compatibilidade permanece visível e Aplicar/Reverter ficam desabilitados;
      Diagnóstico e Recomendado continuam disponíveis.
- [ ] Em `--simular --json` no Windows 11 23H2 (22631), `recall-off` aparece indisponível por build mínima 26100.
- [ ] Numa VM ingressada em domínio de teste ou inscrita num MDM de teste: o menu mostra o aviso de PC gerenciado e nenhum nível aplica.
- [ ] Com um antivírus de terceiros instalado na VM, `--diagnostico --json` traz `third-party-antivirus` com o nome do produto.
- [ ] Num Snapdragon X (P-03), rode o exe `win-arm64` da CI: `--doctor` mostra a arquitetura em amarelo e o diagnóstico funciona
      sem fontes NVIDIA/AMD/Intel.

### Portão V da F30

- [ ] Em uma VM com snapshot, rode `--otimizar` (simulação) e `--otimizar --confirmar`; confira o relatório, o backup e
      `Reverter tudo` voltando ao estado original.
- [ ] Rode `scripts\vm-damage.ps1 -IUnderstandThisIsAVm` e confirme que `--reparar` acha cada um dos 16 reparos e que aplicar zera
      a lista. Reinicie e confira que o Windows sobe saudável.
- [ ] Em Windows Pro e em Home, confira que as políticas de privacidade com `editions` só aparecem nas edições que as aceitam.
- [ ] Troque o driver da GPU na VM com um jogo aberto: a tarefa `reaplicar` não pode limpar o cache; feche o jogo e rode de novo:
      limpa uma vez.
- [ ] Para cada preset de jogo: aplicar e reverter com o jogo real e comparar o arquivo byte a byte (P-03 e P-09).

### Portão V da F37

- [ ] Num notebook ou PC com Wi-Fi, abra o menu Rede (9 → 1) e confira SSID, padrão, banda, canal e sinal contra `netsh wlan show interfaces`
      e contra o painel do roteador. Repita em 2,4 e 5 GHz.
- [ ] Rode 9 → 5 para um jogo da Valve e para outro: compare o traceroute com `tracert` ao mesmo endereço (mesmos saltos, latências
      parecidas). Teste com cabo e com Wi-Fi.
- [ ] Gere carga de upload (um envio grande para a nuvem) durante 9 → 1 e confira que a nota de upload piora.
- [ ] Capture 60 s num jogo enquanto alguém baixa um arquivo grande: o relatório deve citar o ping alto.
- [ ] `--entrada` com um mouse a 1000 Hz e outro a 125 Hz: confira o polling contra o USBView do Windows SDK.
- [ ] Ligue "Aprimorar precisão do ponteiro" e confira o aviso.

### Portão V da F31

- [ ] Com o certificado (P-05) nos segredos, dispare o workflow `Release` com uma tag de teste num fork. Confira `Get-AuthenticodeSignature` no exe baixado e `SHA256SUMS.txt`.
- [ ] Numa VM limpa, rode `scripts/bootstrap.ps1` com a release publicada: deve instalar sem compilar. Troque um byte do exe baixado e confira que o instalador compila do código em vez de instalar.
- [ ] Instale uma versão antiga e deixe a atualização automática trocar para a nova; use `--voltar-versao`.
- [ ] `winget validate --manifest` e `winget install --manifest` com os arquivos gerados; `scoop install` do manifesto.
- [ ] Envie o exe ao WDSI e ao VirusTotal e registre o resultado (meta: no máximo 1 detecção em 70).

### Portão V da F39

- [ ] VM limpa, sem `settings.json`: abra `NOVAIS boost.exe`, aceite o termo e confira que o assistente faz só duas perguntas depois
      do termo (aplicar e provar). Recuse a primeira: nada deve mudar. Rode `--assistente` e aceite: confira o ponto de restauração.
- [ ] `--explicar hags-on`, `--explicar repair-uac`, `--explicar FR-07` e um id inexistente (código de saída 2, com sugestões).
- [ ] Janela gráfica: "Começar guiado", depois cada botão de tela. Conferir que Jogos, Guardian etc. abrem o terminal.
- [ ] Acessibilidade: abra com `NO_COLOR=1` e confira que o diagnóstico, a latência de DPC/ISR e a prova continuam legíveis; navegue a
      janela só com Tab/Enter e com o Narrador (ou NVDA) ligado.
- [ ] Gere um relatório de prova e `--diagnostico --html`; abra os dois num PC sem internet e num celular; envie o arquivo a alguém.

### Portão C da F43

- [x] `--metricas --json` lista 141 itens, cada um com estado e fonte; contagem verificada: 123 `native`, 15 `bridge`, 3 `declared`.
- [x] `--explicar display.vrr` mostra as orientações e links oficiais NVIDIA, AMD e Intel em pt-BR e en-US; o JSON lista as mesmas três fontes.
- [x] Testes verificam a prioridade de `refresh-rate` e a ordem dos demais achados pelo custo nos formatos que consomem o relatório.
- [x] `display.refresh_max` tem backup, teste de modo, confirmação e rollback temporizado cobertos com fake; nenhuma API nativa foi chamada no PC de desenvolvimento.
- [ ] Em VM/monitor de laboratório (P-03), confira a taxa, aplique `display.refresh_max`, confirme imagem normal em até 15 s e teste o timeout; revise backup e log. Não executar neste PC de desenvolvimento.
- [ ] Em VM limpa (P-01), meça memória privada do Guardian e abertura do menu; não iniciar o Guardian nesta máquina de desenvolvimento.

### Portão C da F44.2

- [ ] Em cada fabricante do P-03, confira SH-02 no `--monitor --segundos 60 --csv` e compare os bytes/idade com as pastas convencionais reconhecidas; registre os caminhos e o driver em `lab/<maquina>/<data>/`.
- [ ] Em VM descartável com snapshot, aplique `repair-shader-cache`, confira que o backup preserva nomes e conteúdo byte a byte, depois reverta e compare novamente.
- [ ] Com o cache ativo novamente, crie um arquivo de fixture dentro da pasta antes de reverter; a reversão deve parar, preservar o arquivo novo e deixar o backup original intacto.

### Portão C da F44.3

- [ ] Em VM Windows 11 com jogos detectados, compare `HW-01` com WHEA-Logger 17/19/47, `HW-02` com Display 4101 e os arquivos WATCHDOG/LiveKernelReports, e `HW-03` com Application Error 1000 / Application Hang 1002. O filtro deve cobrir exatamente os 30 dias anteriores.
- [ ] Confirme que o relatório não soma 4101 e dumps como incidentes separados nem dispara TDR com dumps de outras pastas de componentes; valide crashes apenas por caminho de jogo ou nome de executável não ambíguo.
- [ ] Não gere travamentos nem injete eventos de hardware. Registre o resultado somente de logs históricos da VM em `lab/<maquina>/<data>/`.

### Portão C da F44.4/F44.5

- [ ] Em PCs de laboratório (P-03), compare timer, MSISupported, CPMinCores e a consulta EcoQoS com as fontes locais. A leitura MSI informa suporte declarado, não o modo de interrupção ativo; nenhum valor deve ser alterado.
- [ ] Faça capturas PresentMon de jogos e confira os picos anotados em `SY-28` contra CPU/I/O do Gerenciador de Tarefas ou PerfMon. A pista não deve ser exibida como causa comprovada; registre processo indisponível quando faltar amostra.
- [ ] Em VM descartável, confira um crash histórico posterior ao backup de um grupo e revise a simulação de reversão. Confirme que cancelar em qualquer pergunta não escreve; ao aprovar, o Engine usa o backup existente e registra a reversão.
- [ ] Não gere travamentos artificiais nem execute ajustes reais na máquina de desenvolvimento.

## 2. Checklist de testes manuais (com administrador)

Faça um snapshot da VM antes. Para cada item, confira o log em `C:\ProgramData\NOVAIS boost\logs`.

- [ ] `--simular --extremo` roda sem erros e lista os ajustes esperados.
- [ ] Nível 1 → Aplicar todos → ponto de restauração criado → plano "NOVAIS boost" aparece em Opções de energia.
- [ ] Nível 2 e 3 → aplicar → reiniciar → Windows inicia normalmente, rede e áudio funcionam.
- [ ] NVIDIA: após aplicar, o Painel de Controle NVIDIA mostra "Preferir desempenho máximo" e "Alto desempenho".
- [ ] Reverter tudo → reiniciar → `--simular` volta a mostrar a mesma lista de antes (nada sobrou).
- [ ] Plano NOVAIS boost removido e plano anterior ativo após reverter.
- [ ] Interromper o PC (desligar a VM) no meio de um lote → ao abrir, "Reverter tudo" conclui a reversão.
- [ ] Cronogramas → Ativar todas → as 7 tarefas aparecem em `\NOVAIS boost` no Agendador; "Executar" em cada uma
      termina com código 0 e sem janela aparecendo.
- [ ] Guardian: abrir um jogo → log mostra o jogo em **AboveNormal** e o navegador em BelowNormal; fechar o jogo → prioridades voltam.
- [ ] Guardian com `{ "guardian": { "gamePriority": "high" } }` em `C:\ProgramData\NOVAIS boost\settings.json` → jogo em High;
      com um valor inválido (ex.: `"realTime"`) → jogo em AboveNormal e aviso no log.
- [ ] Limpar agora: mostra os tamanhos, apaga só arquivos antigos, não apaga nada fora das pastas listadas.
- [ ] **Guardian v2:** parado, o processo do Guardian fica perto de 0% de CPU (Gerenciador de Tarefas por 5 min).
- [ ] Com o VALORANT ou o Fortnite abertos, o log diz "anti-cheat protegido" e o jogo mantém a prioridade Normal; com o CS2, vai a AboveNormal.
- [ ] Navegador aberto durante o jogo: aparece como "Eficiência" no Gerenciador de Tarefas e volta ao normal ao fechar o jogo.
- [ ] Intel 12ª+ / X3D de 2 CCDs: com `backgroundCpuSets`, o navegador roda só nos E-cores / no CCD sem V-Cache durante o jogo (Process Explorer > Afinidade de CPU Sets).
- [ ] Em desktop compatível com o plano e `powerPlanDuringGame: true`, o plano NOVAIS boost entra com o jogo e o anterior volta ao fechar.
- [ ] `standbyPurge: true` com pouca RAM livre: o log mostra a limpeza no máximo a cada 5 min.
- [ ] Exclusões do Defender: aplicar → aparecem em Segurança do Windows > Exclusões; reverter → somem. Com a Proteção contra
      Adulteração bloqueando, a mensagem explica como fazer manualmente.
- [ ] **NVIDIA por jogo:** com um jogo sem perfil (ex.: um .exe qualquer cadastrado), aplicar → o NVIDIA Profile Inspector mostra
      o perfil "NOVAIS boost - jogo.exe" com "Prefer maximum performance"; reverter → o perfil some. Num jogo com perfil
      predefinido (CS2), reverter mantém o perfil e só a configuração volta.
- [ ] Limite de FPS do driver (experimental): conferir no Painel de Controle NVIDIA que "Taxa de quadros máx." mostra o valor.
- [ ] Radeon: a tela de Jogos mostra as recomendações do AMD Software e não tenta aplicar nada.
- [ ] **Presets dos jogos (CS2 e Fortnite):** com o jogo fechado, Jogos & Streaming → revisar presets → aplicar → abrir o jogo e
      conferir V-Sync, MSAA/shader (CS2) e limite de FPS (Fortnite) no menu. Reverter tudo → o arquivo fica idêntico ao original
      (`Get-FileHash` antes e depois).
- [ ] Com o jogo aberto, aplicar e reverter são recusados com "Feche o jogo".
- [ ] Fortnite com `GameUserSettings.ini` somente leitura → nada é alterado e a mensagem explica o motivo.
- [ ] Ao validar com o arquivo real, troque o fixture em `tests/NovaisBoost.Tests/Fixtures/presets/<jogo>/` pelo arquivo real
      (sem dados pessoais) e preencha `testedVersion` no preset.
- [ ] VRR: 144 Hz com G-Sync → Fortnite em 138 FPS; respondendo "não" ao G-Sync, o limite do jogo não muda.
- [ ] **Modo Reparar, só em VM:** snapshot → `pwsh .\scripts\vm-damage.ps1 -IUnderstandThisIsAVm` → reiniciar →
      `--reparar` lista BCD, paginação, BITS e Windows Update, mitigações, políticas, latência e TCP → menu [10] → restaurar →
      reiniciar → `--reparar` sem itens, e a VM inicia, tem áudio, rede e Windows Update funcionando.
- [ ] Depois do reparo, Reverter tudo devolve exatamente o estado "estragado" (confira com `bcdedit /enum {current}` e `netsh int tcp show global`).
- [ ] O `vm-damage.ps1` se recusa a rodar num PC físico.
- [ ] Num PC limpo, `--reparar` não encontra nada; com os ajustes do NOVAIS boost aplicados (níveis 1 a 3), também não.
- [ ] O diagnóstico mostra "Encontramos N alterações de outros otimizadores" quando há itens.
- [ ] Diagnóstico (com e sem administrador): o cartão de hardware mostra o PCIe da GPU (Gen e linhas), a temperatura (NVIDIA)
      e a conexão de cada monitor (HDMI/DisplayPort). Sem administrador, nada quebra (só a contagem de minidumps fica de fora).
- [ ] GPU num slot x4/x8 ou com riser → "Placa de vídeo em PCIe x8 (suporta x16)" como crítico. No slot certo, nada aparece.
- [ ] Dois pentes no mesmo canal (ex.: A1 e A2) → aviso; em A2 e B2 → nada. Conferir com o nome dos slots de placas ASUS, MSI e Gigabyte.
- [ ] PC com telas azuis ou erros WHEA recentes (VM com `NotMyFault` ou log real) → os avisos de estabilidade aparecem com a contagem.
- [ ] Intel 13ª/14ª geração com BIOS antiga → aviso de microcódigo com a versão atual e a mínima.
- [ ] Teste de CPU sob carga (20 s) no fim do diagnóstico: termina, as ventoinhas voltam ao normal e um notebook na bateria mostra o limite.
- [ ] Paginação desligada numa VM → crítico; voltando para "gerenciado pelo sistema" → some.
- [ ] Com RTSS, Discord e o overlay da NVIDIA abertos → info de overlays. Com Razer Cortex ou Process Lasso instalados → info de otimizador.
- [ ] O JSON em `reports\diagnostico-*.json` tem `sources` e `source` em cada problema novo.
- [ ] Benchmark de carga de DPC/ISR (%) e captura avulsa de FPS geram resultados e a comparação antes × depois.
      A tela de carga mostra só porcentagem; microssegundos aparecem só na opção de latência por driver (ETW).
- [ ] O pacote tem `tools\PresentMon-2.6.0-x64.exe` (assinado pela Intel) e o app o usa sem pedir download.
      Trocar o arquivo por outro faz o app recusá-lo (aviso de SHA256 no log).
- [ ] Captura avulsa num jogo mostra a linha de frametime (sparkline), o gargalo (GPU, CPU/sistema ou limite de FPS)
      e, em jogos com Reflex, a latência do PC.
- [ ] Provar ajustes com 3 rodadas: antes → aplicar um grupo → (reiniciar se pedir; ao abrir de novo, o teste continua) →
      depois → veredito com intervalo de confiança, `evidence.json` atualizado e relatório HTML em `reports\`.
- [ ] O relatório HTML abre no navegador sem internet, como usuário comum (não elevado), e mostra marca, hardware,
      tabela antes × depois e o gráfico.
- [ ] Com veredito "Dentro do ruído" ou "Piorou", "Reverter só este grupo" desfaz apenas os ajustes do grupo; os anteriores continuam.
- [ ] Um ajuste experimental com "Ganho real" passa a aparecer no nível dele neste PC, com "Medido neste PC" na revisão.
- [ ] Latência de DPC/ISR por driver (ETW), numa VM e num PC real: lista drivers (ex.: `nvlddmkm.sys`, `ndis.sys`,
      `storport.sys`) com máximo e total. Com o LatencyMon aberto ao mesmo tempo, os dois continuam funcionando.
- [ ] Rede: teste de ping e bufferbloat terminam; DNS mais rápido → aplicar → reverter volta ao DNS anterior (DHCP).
- [ ] Jogos com anti-cheat (Valorant, Fortnite, CS2/FACEIT, COD) abrem e jogam normalmente com o nível 3 aplicado.
      Se o Valorant mostrar "VAN: RESTRICTION" (HVCI), Reverter tudo religa a Integridade de memória e o jogo volta a abrir.
- [ ] Com o Valorant instalado, a revisão do nível 3 mostra o aviso de Vanguard no ajuste "Desligar VBS / Integridade de memória".
      Sem o Valorant, o aviso não aparece.
- [ ] `--simular` e `--simular --extremo` não listam ajustes experimentais. Em Ajustes individuais, eles aparecem marcados
      "experimental · efeito não comprovado" e a revisão mostra "Efeito não comprovado".
- [ ] GPU GTX (ou RX 5000): o nível 1 mostra "Ligar o agendamento de GPU por hardware" como "não se aplica". RTX 30+ recebe o ajuste.
- [ ] Plano na bateria (desktop com no-break que informa bateria ao Windows): com o plano NOVAIS boost ativo,
      `powercfg /q 4e6f7661-6973-426f-6f73-740000000001 54533251-82be-4824-96c1-47b60b740d00` mostra estado mínimo
      100% na tomada e 5% na bateria, e boost 2 (agressivo) na tomada e 4 (eficiente agressivo) na bateria.
      A suspensão seletiva USB fica desligada na tomada e ligada na bateria.
- [ ] Com um backup antigo que contém `mmcss-gaming`, Reverter tudo devolve os valores do MMCSS e a tarefa "reaplicar"
      não o reaplica (registra no log).

- [ ] **Debloat (F18), só em VM:** Ajustes individuais → remover cada app da Store → some do menu Iniciar → Reverter tudo →
      cada app volta pela Microsoft Store. Sem internet, a reversão falha com a mensagem da Store e funciona depois de reconectar.
- [ ] Antes do primeiro release, conferir cada `storeId` de `data/bloat/appx.json` com `winget show --id <id> --source msstore`.
- [ ] Serviços de fabricantes: num PC com Armoury Crate / iCUE / MSI Center, aplicar → reiniciar → RGB e ventoinhas funcionam
      e o app do fabricante abre. Conferir no `services.msc` os nomes de `data/bloat/oem.json` (nomes errados são ignorados).
- [ ] Ryzen 7950X3D/9950X3D: "Serviços Xbox sob demanda" aparece como "não se aplica" e a Game Bar continua funcionando.
- [ ] Edge: fechar o Edge → nenhum `msedge.exe` no Gerenciador de Tarefas; reverter → o modo em segundo plano volta.
- [ ] OneDrive e Teams fora da inicialização: reiniciar → não abrem; abrir manualmente → sincronizam.
- [ ] Hibernação: aplicar → `hiberfil.sys` some e o espaço aparece livre; reverter → `powercfg /a` mostra Hibernação disponível.
- [ ] Compressão de memória (32 GB+): aplicar → reiniciar → `Get-MMAgent` mostra `MemoryCompression False`; com SysMain desligado,
      a mensagem explica que ele precisa estar ligado.
- [ ] Windows Pro: "Adiar atualizações de recurso" → `gpedit`/Configurações mostram o adiamento de 90 dias. No Home, "não se aplica".

- [ ] **Manutenção v2 (F23):** Lixeira com itens de ontem e de 2 meses atrás → Limpar agora → só os antigos somem.
- [ ] `cleanup.browsers: true` com o Chrome aberto → o cache dele é ignorado (log); fechado → é limpo e o Chrome abre normalmente, logado.
- [ ] A pasta `C:\Windows\Prefetch` continua intacta depois da limpeza.
- [ ] `--tarefa saude` termina; o log mostra DISM /RestoreHealth e sfc /scannow (ok ou aviso com CBS.log).
- [ ] `--tarefa drivers` com driver de vídeo antigo → notificação "Driver de vídeo antigo"; com driver novo → nada.
- [ ] `--tarefa rede` sem "DNS mais rápido" aplicado → só registra ping no log; com ele aplicado → só troca se outro for 10 ms mais rápido.
- [ ] Notificações do Windows: o alerta de RAM do Guardian aparece como toast com o nome "NOVAIS boost".
- [ ] Teste rápido de gargalo: termina em ~30 s, o arquivo temporário some de `ProgramData\NOVAIS boost\temp`, e um PC com um pente
      só ou XMP desligado mostra "Memória lenta".
- [ ] Perfil do meu Hardware → informar fonte de 550 W numa RTX 4080 → aviso de fonte no diagnóstico; `settings.json` ganha `pc`.

- [ ] **F19:** Benchmark → 8 com mouse de 1.000 Hz → ~1.000 Hz e estabilidade alta; num mouse de 4K/8K Hz, comparar com o software do fabricante.
- [ ] Diagnóstico num PC com webcam/placa de captura no mesmo controlador do mouse → "Mouse no mesmo controlador USB"; trocando a porta → some.
- [ ] Cartão de hardware mostra temperatura, desgaste e horas dos SSDs NVMe (como administrador) e a linha BypassIO.
- [ ] Otimizações para jogos em janela: aplicar → Configurações > Sistema > Tela > Gráficos > "Otimizações para jogos em janela" ligado;
      a opção de VRR continua como estava; reverter → volta ao estado anterior.
- [ ] Áudio sem melhorias: aplicar → Configurações > Som > dispositivo → "Melhorias de áudio" desligado; reverter → volta. Se o Windows negar
      a escrita, o ajuste falha sozinho e o resto do lote continua.
- [ ] Saída HDMI da placa de vídeo desativada → some do Gerenciador de Dispositivos (desativado); reverter → volta e o som pelo monitor funciona.
- [ ] Rede → 4 → CS2: lista relays da Valve com ping (São Paulo primeiro no Brasil); Fortnite: regiões da AWS com ping por TCP.
- [ ] Guardian em notebook com Wi-Fi: abrir um jogo → log "varredura Wi-Fi pausada"; fechar → "religada".
- [ ] `guardian.obsCpuSets: true` num Intel híbrido ou X3D de 2 CCDs com OBS aberto → OBS só nos E-cores / CCD sem V-Cache durante o jogo.
- [ ] Jogos & Streaming com OBS instalado → teste de upload termina e mostra o bitrate sugerido.

- [ ] **F20 — proteção depois do reinício (VM):** aplicar o nível 2 → aparecem `\NOVAIS boost\protecao-boot` (SYSTEM) e
      `protecao-logon` → reiniciar e entrar → as duas tarefas somem e o log diz "PC iniciou normalmente".
- [ ] Simular falha: aplicar o nível 2 → reiniciar duas vezes **sem entrar** (desligar na tela de bloqueio) → no terceiro boot o
      log mostra "Desfazendo tudo"; ao entrar, notificação de reversão e `--simular` igual ao estado inicial.
- [ ] `--aplicar 2` sem `--confirmar` → recusa com código 2; `vm-test.ps1` termina com "OK".
- [ ] Atualização: publicar um release de teste assinado com versão maior → ao abrir, oferta de atualização → aceitar → o exe é
      trocado e `NOVAIS boost.anterior.exe` existe → `--voltar-versao` volta. Com o SHA256 errado no `latest.json`, recusa.
      Com o exe atual sem assinatura, recusa.
- [ ] Termo de uso: primeira abertura mostra o termo; recusar → sai; `--diagnostico` continua funcionando sem aceite.
- [ ] [11] Configurações: mudar uma opção → `settings.json` atualizado e válido.
- [ ] Relatório de erros ligado: forçar um erro (ex.: settings.json bloqueado) → `reports\errors\erro-*.json` sem nome de usuário,
      caminhos ou nome do PC.
- [ ] Desinstalar: tarefas removidas, plano "NOVAIS boost" removido, perfis NVIDIA "NOVAIS boost - *" removidos e, se escolhido,
      a pasta `ProgramData\NOVAIS boost` apagada.
- [ ] A CI no GitHub (Actions) passa no push.

- [ ] **F21:** `cd backend && npm test` passa. Com o Worker publicado e `community.endpoint` no settings.json: a tela de consentimento
      aparece uma vez e "Ver exatamente o que seria enviado" mostra o JSON sem nada pessoal; recusar → nada é enviado (log).
- [ ] Aceitar → "Provar ajustes" → o log mostra "resultado enviado (201)"; `GET /v1/evidence` lista o ajuste depois de 3 envios.
- [ ] Sem endereço configurado, a tela de consentimento não aparece e nada é enviado.

- [ ] **F22:** `NOVAIS boost GUI.exe` abre no tema escuro com a marca; sem administrador, Diagnosticar e Recomendado funcionam e
      Aplicar pede elevação; como administrador, Aplicar cria o ponto de restauração e o backup e Reverter tudo desfaz.
- [ ] Windows em inglês (ou `language: en-US`): menu, termo, Configurações e a interface gráfica em inglês.

### Portão V da etapa Q

- [ ] Na VM (P-01), rode `& '.\NOVAIS boost.exe' --simular --extremo --json` em pt-BR e en-US. Confira `pending[].evidence` e abra Ajustes individuais para verificar o aviso de evidência dos experimentais.
- [ ] Confira as anotações de cobertura da App na CI para Windows 2022 e Windows 2025. Cada execução precisa de pelo menos 75%.

### Portão C da F41.2

- [ ] No job `core-linux`, os quatro fluxos portáveis do App (`ProofWaitsForRebootBeforeCapturingAfter`,
      `InputCommandIsReadOnlyAndReturnsJsonWithFindings`, `EmbeddedScreensRenderAsPlainTextAndTerminalOnesAreHandedOff` e
      `UpdateKeepsTheCurrentExeWhenTheNewOneCannotBePutInPlace`) passam com fakes de reinício, USB, registro e troca de arquivo.

### Portão C da F41.3

- [ ] Rode as suítes Core e App com `pt-BR` e `en-US` forçados. As mensagens do comando devem usar o idioma injetado;
      `Strings.Language` deve voltar ao valor do chamador depois de `Program.Run`.

### Portão C da F41.4

- [ ] Rode o workflow `mutation.yml` no branch da fase. O Stryker deve medir os cinco módulos citados pela tarefa, passar
      com pelo menos 83% e publicar os relatórios; os testes de limite e dados ausentes devem permanecer ativos.

### Portão C da F41.5

- [ ] Rode `pwsh .\scripts\audit.ps1 -Quick` e confirme que A22 exige fonte oficial em todo ajuste selecionável por
      nível. Cada item experimental sem fonte deve ter `individualOnly: true` e ficar fora dos níveis.
- [ ] Confira que `game-mode` só grava `AutoGameModeEnabled`, `unused-services` não desativa `RemoteRegistry` e os
      serviços Xbox desativados são elegíveis para voltar a `Manual`.

### Portão C da F41.6

- [ ] Rode `pwsh -NoProfile -File scripts/tests/mutation-evidence.tests.ps1`; score abaixo de 83% e log sem score devem
      ser recusados, `WhatIf` não pode gravar e propriedades não relacionadas precisam ser preservadas.
- [ ] Rode `mutation.yml` manualmente; confira o artefato Stryker, `docs/audit-evidence.json` no PR do bot e a CI.
- [ ] Rode `scripts/perf-budget.ps1` com os executáveis `win-x64` da fase e da `main` de partida. Confirme os limites de doctor, p95 do diagnóstico e crescimento do pacote.

### Portão C da F42.1/F42.2/F42.5/F42.6

- [ ] `hardcoded-text-baseline.json` permanece `{}`; os catálogos `pt-BR` e `en-US` têm 1.572 chaves e placeholders compatíveis (`scripts/i18n-review.ps1`).
- [ ] `dotnet build NovaisBoost.slnx -c Release -warnaserror` termina sem avisos; Core e App passam na CI em Windows 2022 e 2025, e o Core passa em Linux.
- [ ] `scripts/audit.ps1` marca A25 aprovado e A21 com mutação ≥ 83%; a evidência inclui o ID do run do Stryker.
- [ ] A revisão editorial humana do inglês (P-10) é registrada em `docs/REVISAO_EN.md` antes da distribuição.

### Portão C da F42.3/F42.4

- [ ] Abra cada tela de menu na janela. Jogos, Guardian, Cronogramas, Benchmark, Backups, Rede e Configurações devem mostrar os dados sem abrir o terminal.
- [ ] Navegue por teclado entre todas as telas e confirme nome de automação e textos de estado com palavra e glifo.
- [ ] Se o GitHub recusar `createPullRequest` ao token do workflow, confira a opção **Allow GitHub Actions to create and approve pull requests** em **Settings → Actions → General → Workflow permissions**. A medição e o branch de evidência podem ter sido publicados antes da recusa. [Permissões de workflow](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository#preventing-github-actions-from-creating-or-approving-pull-requests).
- [ ] Rode `--monitor --segundos 2 --csv monitor.csv` e confira `GP-14` quando o adaptador oferecer o orçamento DXGI. Rode `--diagnostico --json` e confira `SY-22` com fonte no cache local ou nos marcadores de reinício.

## 3. Assinatura de código (evita alerta do SmartScreen e falso positivo de antivírus)

Um otimizador que mexe no registro e roda como administrador **precisa** ser assinado.

1. Compre um certificado de assinatura de código **EV** ou **OV** (Sectigo, DigiCert, SSL.com) ou use o
   **Azure Trusted Signing** (mais barato, exige empresa/CNPJ verificado).
2. Instale o Windows SDK (para o `signtool.exe`).
3. Certificado: `pwsh .\scripts\build.ps1 -Version X.Y.Z -CertificateThumbprint <thumbprint>`.
   Azure Trusted Signing: `pwsh .\scripts\build.ps1 -Version X.Y.Z -TrustedSigningMetadata .\signing.json -TrustedSigningDlib <Azure.CodeSigning.Dlib.dll>`,
   com `signing.json` = `{ "Endpoint": "https://<região>.codesigning.azure.net", "CodeSigningAccountName": "...", "CertificateProfileName": "..." }`
   e login feito com `az login`.
4. Envie o exe assinado para análise da Microsoft (https://www.microsoft.com/wdsi/filesubmission) como
   "software developer" para evitar detecções heurísticas do Defender.

## 4. Distribuição e atualização

- Publique a pasta `artifacts\publish` inteira (`NOVAIS boost.exe`, `tools\`, `SHA256.txt`, `THIRD_PARTY_NOTICES.md`)
  em um GitHub Release (ou no seu site), como `.zip`. O `build.ps1` baixa o PresentMon da versão fixa e para se o SHA256
  não conferir. Para atualizar o PresentMon, troque a versão e o hash no `build.ps1` e em `PresentMonTool` (Core).
- Atualização automática: o app lê `https://github.com/Victor-Novais/novais-boost/releases/latest/download/latest.json`
  (gerado pelo `build.ps1`). Por isso o `latest.json` e o exe precisam estar no release marcado como "Latest". Se o repositório
  for privado, o download falha e o app só registra no log; torne os releases públicos (ou troque `Updates.ManifestUrl`).

## 5. O que fica fora de propósito (decisões de segurança)

- Sem overclock automático, sem alteração de BIOS (só checklist), sem desligar mitigações de CPU,
  sem limpadores de registro, sem desligar o arquivo de paginação, sem remover a Xbox Game Bar.
- "Low Latency Mode" e tamanho do cache de shader da NVIDIA não são alterados: o driver não aceita os valores
  usados por guias antigos, e o padrão atual (cache de 16 GB) já é bom. Use NVIDIA Reflex no jogo.
- Instalação limpa de driver (estilo DDU/NVCleanstall) não é automatizada: exige Modo de Segurança e
  baixar drivers de terceiros. O NOVAIS boost avisa quando o driver está antigo.

## 6. Checklist da v3.0 (F49/F50, preparação sem publicação)

Estado desta revisão (05/12/2026): P-01 a P-11 continuam `⛔ pendentes`; nenhum resultado em `lab/` será presumido.

### Código e evidência

- [ ] F41–F49 estão mescladas em `main`; F50 contém o código de ingestão/auditoria/retirada dos níveis após piora e P-xx externos seguem explicitamente pendentes quando não há dados.
- [ ] `dotnet build NovaisBoost.slnx -c Release -warnaserror` termina com 0 avisos; CI passa em Windows 2022/2025, pt-BR/en-US, Core Linux, instalador e ARM64.
- [ ] Suítes Core/App, cobertura mínima (Core ≥ 90%, App ≥ 75%), Stryker ≥ 83% e budgets da F38 passam na CI.
- [ ] `scripts/audit.ps1` regenera `docs/AUDITORIA.md`; confira os 26 resultados, critérios da Parte 5, P-xx e valores por estado/fontes de `--metricas`.
- [ ] Baseline de textos fixos permanece vazio; `pt-BR` e `en-US` têm as mesmas chaves e placeholders; GUI mantém ≥13 telas embutidas.
- [ ] `CHANGELOG.md`, `README.md`, `docs/METRICAS.md`, `docs/DECISOES.md`, `docs/PENDENCIAS_USUARIO.md` e P5.2 refletem os artefatos e pendências atuais.

### Gates externos (não executados por este checklist)

- [ ] P-01: validar em VM descartável com snapshot por `scripts/kit-vm.ps1`; conferir restauração, builds reproduzíveis e checkpoints.
- [ ] P-03: validar em hardware representativo com `scripts/kit-lab.ps1`; incluir monitor/OBS somente leitura e A/B repetível, sem transmitir.
- [ ] P-09: testar presets em conta dedicada com `scripts/kit-jogos.ps1`; confirmar reversão byte a byte e nunca usar conta principal.
- [ ] P-04, P-05, P-06/P-11, P-07, P-08 e P-10 foram resolvidos por seus responsáveis; conferir `docs/PENDENCIAS_USUARIO.md`.
- [ ] Cada evidência externa foi revisada e processada por `pwsh .\scripts\lab-ingest.ps1 -ValidateOnly`; só então executar a ingestão com confirmação e regenerar a auditoria.

### Preparação de artefatos

- [ ] Depois dos gates aplicáveis, gerar versão `3.0.0` pela pipeline de release documentada em `docs/RELEASE_3.0.md`; verificar Authenticode, SHA256, SBOM, manifestos e instalação/rollback numa VM.
- [ ] Conferir URLs públicas, política de privacidade, suporte e licença antes de preparar qualquer draft.
- [ ] Não criar tag, publicar release, enviar pacote ao winget/Scoop, publicar Worker ou fazer deploy como parte desta revisão. A publicação permanece com o responsável pelo produto.

## 7. Relatório por ajuste da Parte 6 (F51)

- [ ] Em uma VM descartável com snapshot, rode `--otimizar --json` sem `--confirmar`: confira `schemaVersion: 2`, os motivos
  tipados em `plan.excluded` e `executionComplete: false` enquanto houver ajustes pendentes.
- [ ] Após revisar o plano e confirmar em VM, confira o JSON em `reports\otimizacao-*.json`: cada ajuste planejado tem um
  estado, valores antes/esperado/depois, e `resultsKnownPercent` é 100 com `executionComplete: true`; se faltar resultado,
  confirme `executionComplete: false` e o ID em `missingResults`.
- [ ] Confirme que falhas aparecem como resultado conhecido `failed`, continuam visíveis como falhas e são revertidas; depois
  confira o backup e a reversão na VM. Nunca rode o teste de aplicação real na máquina de desenvolvimento.
- [ ] O teste `OptimizationReportTests.PartFiveOptimizationJsonRemainsReadableWithoutASchemaVersion` aceita um JSON legado
  sem `schemaVersion` como schema 1. Não publique o programa beta nem faça deploy do receptor como parte desta checagem.

## 8. Relatório da execução da Parte 6 (F52)

- [ ] Rode `--otimizar --json` sem `--confirmar`: stdout deve ser um JSON único com `runReportFiles`, e os caminhos devem
  apontar para os três arquivos JSON/Markdown/HTML com as mesmas 12 seções. A simulação não pode escrever no sistema.
- [ ] Na VM descartável, rode o fluxo confirmado de otimização e confira ponto de restauração, backup, resultado conhecido
  por ajuste e diagnóstico depois. Confirme que os três relatórios ficam juntos em `%ProgramData%\NOVAIS boost\relatorios`.
- [ ] Em modo sem elevação, confirme que a prévia salva em `%LOCALAPPDATA%\NOVAIS boost\reports` quando ProgramData negar
  acesso e exibe o caminho efetivo sem pedir UAC.
- [ ] No menu, execute uma aplicação aprovada, um reparo aprovado e uma prova A/B com dados de teste. Cada fluxo deve salvar
  os três formatos; tente Enter para pular opinião e uma nota com comentário de até 500 caracteres.
- [ ] Na GUI, aplique somente na VM; confira nota/comentário opcional, botão acessível **Abrir relatório** e que ele abre o
  HTML salvo. Teste fechar o diálogo de opinião sem salvar.
- [ ] Confira a seção de opinião, a redação de dados pessoais nas três saídas e o HTML sem script externo. Simulação e
  cancelamento não pedem opinião; `--json` permanece não interativo. Nenhum relatório é enviado pela rede nesta fase.

## 9. Identidade e consentimento beta (F53)

- [ ] Com perfil temporário e transporte falso, confirme que o nome escolhido aceita apenas 3–40 letras, números, espaços
  e hífens e nunca é preenchido pelo nome do Windows; renomear em [11] Configurações preserva o ID de instalação.
- [ ] Confirme que cada perfil recebe um GUID aleatório persistido e que `--beta-convite` aceita apenas endpoint HTTPS e
  código válido, sem fazer chamadas de rede nem ativar consentimento durante a importação.
- [ ] Sem consentimento ou após revogá-lo, confirme com transporte falso que nenhum pedido de relatório é enviado. A tela
  mostra as categorias e o endpoint antes do opt-in, que fica vinculado ao destino.
- [ ] Em Configurações, recuse a exclusão e confirme zero chamadas; depois confirme usando receptor falso e valide que o
  POST contém só a ação `delete`, o ID e o código. Não siga redirecionamentos e não use convite/código reais neste teste.

## 10. Aplicação completa em VM (F54)

- [ ] Use somente uma VM Windows descartável compatível (Hyper-V, Windows Sandbox, VMware ou VirtualBox) com snapshot
  recuperável. Não rode o kit nem `--teste-aplicacao` no PC físico de desenvolvimento.
- [ ] Confira a prévia do kit com `pwsh .\scripts\kit-vm.ps1 -WhatIf -VmFingerprintForTest 'Microsoft Corporation Virtual Machine' -IUnderstandThisIsAVm -SnapshotConfirmed`. A prévia não compila, executa o app nem grava evidência.
- [ ] Dentro da VM, no diretório do repositório, rode `pwsh .\scripts\kit-vm.ps1 -IUnderstandThisIsAVm -SnapshotConfirmed` e confirme as operações do kit. Ele compila duas vezes, roda `--teste-aplicacao --confirmar --json`, valida resultados e reversões e salva os relatórios em `lab/vm/<data>/application-test/`.
- [ ] Confira `application-test/report.json`, `.md` e `.html`: 12 seções, todos os ajustes individuais com resultado conhecido, leitura verificada e reversão limpa. `resultado.json` guarda os SHA-256 dos três arquivos.
- [ ] Complete a restauração e os checkpoints de energia do kit. Rode `pwsh .\scripts\lab-ingest.ps1 -ValidateOnly` para revisar; P-01 só fica validado quando todo o kit passar. A parcela da VM em A11/A13 não substitui os três PCs físicos exigidos por A13.
- [ ] Confirme que a máquina de desenvolvimento não recebeu alterações reais e que os relatórios não incluem nome de usuário, nome do computador, serial, MAC, IP, e-mail ou caminho pessoal.

## 11. Receptor e fila de relatórios beta (F55)

- [ ] Rode `cd backend; npm test`. Os testes com D1 falso e mocks Drive/Docs/Sheets devem cobrir validação do envelope, limite de 256 KiB, limite diário de 20, gravação nas abas fixas `Execuções` e `Ajustes`, e exclusão isolada por ID nas duas abas. Nenhum teste acessa uma conta Google, Cloudflare ou endpoint real.
- [ ] Com transporte falso no App, confira que consentimento desligado não cria fila nem chama a rede; com consentimento ligado, a fila contém somente relatório redigido e nunca o código do convite.
- [ ] Confira que a próxima abertura interativa mostra o destino e o JSON exato por item, exige confirmação individual, mantém itens recusados e falhas offline/5xx, remove sucesso e descarta item após sete dias. A tela não espera a rede.
- [ ] Confirme que `action: delete` envia somente ação, GUID e código no corpo; sem confirmação não há chamada. No Apps Script, outros IDs e a planilha compartilhada ficam intactos; os arquivos desse ID vão para a Lixeira e o proprietário é responsável por esvaziá-la.

## 12. Kit do testador beta (F57)

- [ ] Confira que `docs/BETA_TESTADOR.md` exige executável e hash fornecidos pelo organizador, mantém SmartScreen e as proteções do Windows ativos e orienta a criar um ponto de restauração antes de qualquer aplicação.
- [ ] Confirme que o guia começa pelos comandos somente leitura, explica o nome escolhido para o PC, consentimento e confirmação do JSON por envio, local dos relatórios/fila, reversão e pedido de exclusão.
- [ ] Leia `docs/PRIVACIDADE.md` e confirme que a seção **Programa beta** descreve os campos, a pseudonimização, o prazo de sete dias, a ausência de `MachineName` e o fluxo de exclusão no Drive/Worker.
- [ ] Não distribua executável nem convite até P-05, P-12 e P-13 estarem resolvidos pelo responsável. Não publique ou implante o receptor durante a validação deste checklist.
- [ ] Para o Worker alternativo, configure o segredo somente por `wrangler secret put BETA_CODE` na conta aprovada e use endpoint terminado em `/v1/beta-report`. Antes de P-07 não crie conta, segredo, banco ou deploy. Aprove formalmente a retenção antes de colocar dados beta em D1.
- [ ] Confirme que nenhuma URL real, código de convite, conteúdo de relatório ou dado identificador foi gravado no repositório, testes, logs ou screenshots. Nunca envie relatório real como teste de implantação.

## 12. Planilha e análise beta (F56)

- [ ] Com os mocks do Apps Script, confirme os cabeçalhos fixos de `Execuções` e `Ajustes`, uma linha por tweak e execução, estados `unknown` para resultado ausente e motivo tipado para ajustes excluídos.
- [ ] Confirme que a exclusão por ID remove somente as linhas da instalação nas duas abas e preserva as linhas de outros IDs.
- [ ] Rode `pwsh -NoProfile -File scripts/beta-analise.ps1 -InputPath beta/samples -OutputPath $env:TEMP/beta-analysis.md`; a análise deve usar apenas fixtures de exemplo e não abrir rede nem editar catálogos.
- [ ] Confirme que a análise separa ganho agregado por classe da atribuição por ajuste; duas instalações com falha no mesmo tweak geram um `BUG-xx` no relatório sem criar issue no GitHub.
- [ ] Rode os testes de `scripts/lab-ingest.ps1` com relatórios JSON falsos: só A/B completo, consentido e com resultados aplicados/verificados conta como observação P-03; não promova ajustes automaticamente a partir do ganho agregado do relatório.
