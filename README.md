# NOVAIS boost

Otimizador de PC para Windows 11, no terminal, feito para jogadores competitivos e streamers.
Mais FPS, menos input lag e frametime estável. Cada ajuste é simulado antes, tem backup e pode ser desfeito.

## Instalar em 1 minuto

1. Clone o repositório ou baixe o ZIP do código-fonte e extraia todos os arquivos.
2. No Windows 11 x64, dê dois cliques em `INSTALAR.cmd`. O instalador usa o Windows PowerShell que já vem com o
   sistema. Na primeira compilação, baixa o SDK em `.dotnet\` se precisar. Tenha internet e pelo menos 3 GB livres.
3. O instalador copia o app para `%LOCALAPPDATA%\Programs\NOVAIS boost`, cria os atalhos e abre o terminal do app.
   O NOVAIS boost pede administrador para entrar no menu. O primeiro build pode levar alguns minutos.

| Opção de `INSTALAR.cmd` | O que faz |
|---|---|
| `-SoDiagnostico -SemAtalhos` | Compila em `artifacts\diagnostic-publish` e roda só o diagnóstico, sem pedir administrador. |
| `-SemAtalhos` | Instala sem criar atalhos. |
| `-Atualizar` | Em um clone, faz `git pull --ff-only` e recompila. Para atualizar um ZIP, extraia o ZIP novo. |
| `-ComTestes` | Executa os testes antes de publicar. |
| `-Desinstalar` | Abre a desinstalação do aplicativo, oferece a reversão e pede confirmação para apagar os dados. Depois remove os arquivos instalados e os atalhos. |

O log do instalador fica em `artifacts\install.log`. O download de um release assinado está previsto na F31.

No Windows 10, a GUI mantém diagnóstico e simulação disponíveis, mostra o motivo de compatibilidade e desabilita os
botões Aplicar e Reverter. Alterações pelo produto exigem Windows 11 enquanto a decisão P-08 estiver pendente.

A GUI mostra dentro da janela as telas de jogos, Guardian, cronogramas, benchmark, backups, rede e configurações. Ações
interativas continuam exigindo os mesmos passos de confirmação apresentados no terminal.

O `--monitor` mostra o orçamento de VRAM quando o adaptador oferece a leitura DXGI e uso específico do encoder de vídeo por NVML ou pelo contador PDH VideoEncode. Uso geral da GPU via ADLX não é tratado como utilização do encoder. A integração obs-websocket fica desligada por padrão; para usar, proteja a senha local com `--obs-configurar` e rode `--monitor --obs`. A conexão é somente leitura em `127.0.0.1`; `GetStats` mantém os contadores agregados, enquanto `GetStreamStatus` permite avisar sobre congestionamento na saída de transmissão. O monitor também pode indicar OBS e jogo ativos na mesma GPU quando o jogo está em prioridade normal, sem mudar prioridade. `--obs-custo cs2` compara gravação OBS local com OBS parado usando 3 a 5 rodadas e informa IC 95% do 1% low medido nesse PC, sem iniciar transmissão. [Métricas e fontes](docs/METRICAS.md)

## Servidor beta (em desenvolvimento)

A Parte 7 implementa o receptor próprio de relatórios em `server/`: API .NET 10, PostgreSQL, projeção dos relatórios
redigidos e CLI `novais-server`. O app envia quando há convite e consentimento; a fila tenta novamente por até 30 dias.
O painel privado usa login com senha e TOTP. Ele cobre Visão geral, Execuções, PCs, Ajustes, Diagnóstico, Ganho, Erros,
Versões, Auditoria e Administração, sempre com consultas autenticadas. `audit.json` exporta somente achados agregados e
anonimizados. `scripts/audit.ps1` e `scripts/lab-ingest.ps1` aceitam essa evidência de campo separada do laboratório; ela
nunca valida o kit de laboratório nem promove ajustes. Fixtures sintéticas ficam somente nos testes de navegador. Nenhum
domínio, túnel ou servidor de produção foi configurado ou iniciado. Consulte
[a arquitetura](server/docs/ARQUITETURA.md), [as rotas](server/docs/API.md), [o painel](server/docs/PAINEL.md),
[a política de segurança](server/docs/SEGURANCA.md), [a privacidade](docs/PRIVACIDADE.md), [o guia beta](docs/BETA_TESTADOR.md),
[o roteiro de go-live assistido](server/docs/GO-LIVE.md)
e [o progresso](docs/PROGRESSO.md). A segurança implementada inclui CSP estrita, varreduras de dependências/imagens e E2E de
CI com PostgreSQL e dados sintéticos; a entrada em produção continua assistida e depende de P-13/P-14/P-16–P-18.

O servidor de teste fica desligado fora das sessões. A preparação do `.env`, os perfis Cloudflare/Tailscale, início e
encerramento, backups, atualização e desenvolvimento local estão em [server/docs/OPERACAO.md](server/docs/OPERACAO.md).

Para conferir e importar um `audit.json` exportado pelo painel, execute primeiro a validação sem gravação e depois a
importação redigida:

```powershell
pwsh -NoProfile -File scripts/lab-ingest.ps1 -ServerExportPath .\audit.json -ValidateOnly
pwsh -NoProfile -File scripts/lab-ingest.ps1 -ServerExportPath .\audit.json
pwsh -NoProfile -File scripts/audit.ps1 -Quick -Output .\auditoria-campo.md
```

A importação guarda apenas hash, horário e contagens em `fieldEvidence`; não preenche `labEvidence`, não muda a nota e não
promove ajustes. O último comando lê essa seção informativa, sem misturá-la às medições do laboratório.

## Como usar

Duas portas de entrada, com o mesmo motor, backup e reversão:

- **`NOVAIS boost GUI.exe`** — interface gráfica (tema escuro, marca NOVAIS roxo + boost branco) com o fluxo de 1 clique:
  Diagnosticar → Recomendado para o seu PC (nível 2, com a evidência medida/coletiva) → Revisar → Aplicar → Provar. Sem
  administrador ela diagnostica e simula; para aplicar, pede elevação. "Provar ajustes" abre o terminal.
- **`NOVAIS boost.exe`** — o terminal completo (todas as telas abaixo), usado também pelas tarefas agendadas e pelo Guardian.

**Idioma:** português ou inglês, automático pelo Windows ou em [11] Configurações (`language`: `auto`, `pt-BR`, `en-US`).
Nesta versão, o menu, o termo de uso, as Configurações, o `--doctor` e a interface gráfica estão traduzidos. As demais
telas continuam em português.

Execute `NOVAIS boost.exe` (pede administrador). O menu tem:

| # | Tela | O que faz |
|---|---|---|
| 1 | Diagnóstico completo | Lê o hardware, o log de eventos e os sensores e dá uma nota de 0 a 100 com os problemas encontrados |
| 2 | Otimização Universal | Níveis 1 (Seguro), 2 (Competitivo) e 3 (Extremo), ou ajustes individuais |
| 3 | Perfil do meu Hardware | Recomendações e checklist de BIOS para a sua CPU, GPU, RAM e placa-mãe |
| 4 | Jogos & Streaming | Detecta os jogos, preset competitivo nos arquivos do jogo, dicas, GPU dedicada e QoS por jogo, codificador do OBS |
| 5 | Process Guardian | Prioridades automáticas durante o jogo, processos inúteis, programas na inicialização |
| 6 | Cronogramas | Tarefas automáticas: reaplicar ajustes, limpeza semanal, SSD, saúde mensal, aviso de driver, teste de rede |
| 7 | Benchmark | Provar ajustes (teste A/B com estatística e relatório HTML), latência de DPC/ISR por driver (µs), FPS/1% low com PresentMon |
| 8 | Reverter / Backups | Desfaz tudo o que foi aplicado |
| 9 | Rede & Latência | Ping, jitter, perda, bufferbloat, DNS mais rápido, ajustes da placa de rede |
| 10 | Modo Reparar | Acha e desfaz o que "pacotes de FPS" e outros otimizadores deixaram alterado |
| 11 | Configurações | As opções do `settings.json` (Guardian, limpeza, atualizações, relatório de erros, fonte) |

Linha de comando:

```
NOVAIS boost.exe --doctor [--json]                     ambiente, dependências e tempos do WMI
NOVAIS boost.exe --diagnostico [--json]                diagnóstico somente leitura (sem administrador)
NOVAIS boost.exe --simular [--extremo] [--json]        mostra o que seria alterado, sem alterar nada
NOVAIS boost.exe --reparar [--json]                    procura alterações de outros otimizadores, sem alterar nada
NOVAIS boost.exe --teste-aplicacao [--confirmar]       prova reversões em uma VM descartável (kit interno)
NOVAIS boost.exe --guardian            Process Guardian (usado pela tarefa de logon)
NOVAIS boost.exe --tarefa <id>         reaplicar | limpeza | ssd | saude | drivers | rede
NOVAIS boost.exe --aplicar <1|2|3> --confirmar   aplica um nível sem perguntas (testes em VM; com backup)
NOVAIS boost.exe --reverter-tudo --confirmar     desfaz tudo sem perguntas
NOVAIS boost.exe --desinstalar         desfaz tudo e remove tarefas, perfis NVIDIA próprios e o plano de energia
NOVAIS boost.exe --voltar-versao       volta para a versão anterior à última atualização
NOVAIS boost.exe --versao
```

Na primeira vez, o menu mostra o **termo de uso**; sem aceite, só os modos somente leitura funcionam.
`--json` escreve um único documento no stdout. O `--doctor` verifica Windows, arquitetura, elevação, WMI, APIs da GPU,
SHA256 do PresentMon, disco, antivírus de terceiros, domínio, MDM e otimizadores conhecidos.
`--teste-aplicacao` só continua em Hyper-V, Windows Sandbox, VMware ou VirtualBox reconhecido. Sem `--confirmar`, apenas
mostra a prévia. O fluxo confirmado aplica e reverte os níveis e cada ajuste, e grava relatório JSON, Markdown e HTML;
use-o somente dentro de uma VM descartável com snapshot, pelo procedimento de `scripts/kit-vm.ps1`.
O diagnóstico e o `--doctor` procuram os mesmos vestígios de otimizadores. Quando há uma captura anterior,
o diagnóstico informa quais achados apareceram, sumiram ou mudaram em `report.changes` e na tela.
Se as mitigações do processador estiverem desativadas, o diagnóstico mostra o aviso `cpu-mitigations-off` e indica o Modo Reparar.
O histórico fica em `reports/history.jsonl`, em ProgramData quando elevado ou LocalAppData quando executado sem elevação.

## Primeiro uso, explicações e relatórios (F39)

- **Assistente do primeiro uso:** depois do termo, o app faz o diagnóstico, mostra o plano recomendado (nível seguro), pergunta uma vez se
  aplica (com ponto de restauração e backup) e uma vez se prova o resultado. No máximo 3 decisões. `--assistente` repete.
- **`--explicar <id>`:** para qualquer ajuste, reparo ou métrica mostra o que faz, a fonte oficial, a evidência (documentada, medida ou
  experimental), o risco, o que altera e como desfazer. Sem id, lista tudo; `--json` para scripts.
- **Janela gráfica:** além do fluxo de 1 clique, mostra Hardware, Modo Reparar, Métricas, Entrada e Explicar; as telas que pedem um teste
  em andamento abrem no terminal.
- **Acessibilidade:** estados em palavra e glifo, não só em cor; botões com nome para leitores de tela.
- **Relatórios:** a prova antes × depois gera um HTML com cartão-resumo e link para os resultados públicos; `--diagnostico --html` faz o
  mesmo para o diagnóstico. Sem scripts, sem internet, sem nome, e-mail, IP ou nome do PC.
- **Manual completo:** [docs/MANUAL.md](docs/MANUAL.md) · [docs/MANUAL.en.md](docs/MANUAL.en.md).

## Relatório da execução (F52)

`--otimizar`, aplicações pelo menu ou pela GUI, Modo Reparar e a prova A/B salvam o mesmo relatório de 12 seções em JSON, Markdown e HTML. O destino padrão é `%ProgramData%\NOVAIS boost\relatorios`; se a prévia sem elevação não tiver acesso, os três arquivos vão juntos para `%LOCALAPPDATA%\NOVAIS boost\reports`. O app mostra o caminho efetivo. Na GUI, a tela de resultado tem o botão **Abrir relatório**.

O relatório remove usuário, nome real do computador, caminhos pessoais, serial, MAC, IP e e-mail antes da gravação. Ele fica local; o app não envia esse arquivo. Depois de uma aplicação ou prova A/B, a opinião é opcional: nota de 1 a 5 e comentário de até 500 caracteres, com Enter/**Pular** para recusar. `--json` continua sem perguntas interativas.

## Programa beta (F53, F61)

O convite beta usa `--beta-convite <arquivo.json>` e contém apenas `server` (URL HTTPS base) e `code`, fornecidos pelo responsável. Importar não envia dados nem ativa consentimento. O app pede autorização explícita vinculada ao servidor; o consentimento beta pode ser revogado em [11] Configurações. O nome do PC é escolhido pelo testador, e o ID aleatório fica em `settings.json`. O token bearer da instalação é protegido com DPAPI CurrentUser fora desse arquivo. Nenhuma URL ou código real de beta faz parte deste repositório.

Com o consentimento beta ativo, relatórios redigidos são enviados ao servidor próprio. Se ele estiver desligado ou a rede falhar, os relatórios ficam em `%ProgramData%\NOVAIS boost\beta\fila` por até 30 dias e tentam novamente após 1 min, 10 min, 1 h, 6 h e, então, a cada 24 h. O Guardian também verifica a fila enquanto estiver ativo. `--beta-status` mostra o estado sem rede; `--beta-status --testar` consulta somente `/health`. Erros e resultados da base coletiva têm opções de consentimento separadas e usam o mesmo servidor do convite. Para exclusão, use [11] Configurações e confirme. Veja [docs/PRIVACIDADE.md](docs/PRIVACIDADE.md) e [docs/BETA_TESTADOR.md](docs/BETA_TESTADOR.md).

## Análise agregada do beta (F56)

`pwsh -NoProfile -File scripts/beta-analise.ps1 -InputPath .\dados -OutputPath .\docs\BETA.md` lê relatórios JSON exportados para `dados/`. Também aceita CSVs das duas abas da planilha (`Execuções` e `Ajustes`) juntos na mesma pasta. O relatório agrega falhas, estados “já estava”, GN-01 por classe ampla de hardware e comentários que marcam explicitamente um ID de regra como falso positivo; duas instalações diferentes com falha no mesmo ajuste recebem um `BUG-xx` no relatório. A análise não abre issue e não publica nomes, IDs de instalação ou comentários. Para revisar a ingestão A/B como evidência parcial P-03, execute `pwsh -NoProfile -File scripts/lab-ingest.ps1 -BetaReportsRoot .\dados -ValidateOnly`; após revisar as contagens, a ingestão normal registra apenas hash e métricas resumidas em `docs/audit-evidence.json`. Esse registro não valida o kit P-03 completo nem promove ajustes.

## Auditoria

`pwsh scripts/audit.ps1` mede o que dá para medir e escreve [docs/AUDITORIA.md](docs/AUDITORIA.md): nota das 26 áreas, evidência de cada critério e a pendência (P-xx) que falta.

## Distribuição

Os arquivos de uma release (SHA256, `latest.json`, SBOM, manifestos do winget e do Scoop) saem de `scripts/release-assets.ps1`, e o workflow
`release.yml` só publica com tag e exe assinado. Passo a passo e pendências em [docs/DISTRIBUICAO.md](docs/DISTRIBUICAO.md). Para usar outra
hospedagem das atualizações, defina `updates.manifestUrl` em `settings.json`.

## Segurança

- Antes de alterar qualquer coisa: ponto de restauração do Windows e backup do valor anterior
  em `C:\ProgramData\NOVAIS boost\backups`.
- Tudo é simulado e mostrado antes de aplicar. Um ajuste que falha no meio é desfeito na hora.
- Não desliga Secure Boot, TPM, assinatura de drivers nem o Defender, e não injeta nada em jogos
  (Vanguard, FACEIT, EAC, BattlEye e Ricochet). O nível 3 desliga a Integridade de memória (HVCI), que a Riot
  pode exigir de algumas contas: com o Valorant instalado, a revisão mostra um aviso antes de aplicar.
- Os níveis só incluem ajustes classificados como `documented` ou `measured` no catálogo. A lista "Ajustes individuais"
  mostra os experimentais e os resultados da prova local. Na ingestão de resultados de laboratório, qualquer classe com
  uma rodada pior marca o ajuste como `individualOnly`, retirando-o dos níveis; a decisão fica ligada ao SHA-256 da
  evidência para evitar duplicatas.
- MSI preserva os valores definidos pelo driver. USB e HDC ficam em um ajuste experimental separado. Ajustes que
  aumentam o consumo de energia, como os de rede e o plano de energia, exigem desktop.
- Logs diários em `C:\ProgramData\NOVAIS boost\logs`.
- **Proteção depois do reinício:** depois de ajustes que pedem reinício, uma tarefa de inicialização (SYSTEM) conta os boots.
  Se você não chegar à área de trabalho 2 vezes seguidas, o terceiro boot executa "Reverter tudo" sozinho (o que depende da
  sua conta, como apps da Store, termina no próximo logon). Ao entrar no Windows, a proteção se desliga.
- **Atualização automática:** ao abrir, o app lê o `latest.json` do GitHub Releases e oferece a versão nova. Antes de trocar o
  exe, confere o SHA256 e a assinatura digital (Authenticode, mesmo autor da versão atual); a anterior fica guardada para
  `--voltar-versao`. Versões sem assinatura nunca são instaladas automaticamente.
- **Relatório de erros** (opcional, desligado): só o tipo da exceção, a mensagem sem caminhos/nomes/IPs, a versão e o build
  do Windows, salvo em `reports\errors` e enviado só se houver um endereço configurado.

## Diagnóstico profundo

Além de RAM, disco, monitor, energia e rede, o diagnóstico procura os problemas que mais custam FPS e estabilidade:

| Verificação | De onde vem o dado |
|---|---|
| GPU em menos linhas PCIe do que suporta (slot errado, riser) | Propriedades PCI do dispositivo (`DEVPKEY_PciDevice_*`) |
| Pentes de RAM no mesmo canal e velocidade XMP/EXPO | SMBIOS tipo 17 primeiro. Uma tentativa de até 5 s em `Win32_PhysicalMemory` serve de reserva, dentro de um limite total de 6 s. Os canais usam `data/memory-slots.json` |
| Uso de RAM e listas de memória | `GetPerformanceInfo` para uso. `--doctor` lê memória livre e standby pelas listas nativas do Windows |
| Tipo de PC | Papel da plataforma, tampa, tipo de bateria e gabinete. O diagnóstico JSON mostra `pc.os.formFactor` e `pc.os.formFactorSource` |
| Erros de hardware WHEA, telas azuis, desligamentos inesperados, driver de vídeo reiniciado (TDR) | Log do Sistema dos últimos 30 dias e `%SystemRoot%\Minidump` |
| Microcódigo desatualizado nos Intel 13ª/14ª geração (mínimo 0x12B, recomendado 0x12F) | Registro do processador + `data/microcode.json` |
| GPU limitada por temperatura ou energia | NVML (driver NVIDIA) |
| CPU limitada sob carga (teste opcional de 20 s no fim do diagnóstico) | Contadores `% Performance Limit` e `% Processor Performance` |
| Jogo ou arquivo de paginação em HD, paginação desligada, TRIM desligado | Pastas dos jogos, `Win32_PageFileUsage`, `fsutil` |
| Taxa atual abaixo do maior modo anunciado; modos HDMI com máximo baixo (conferir especificações); VRR desligado só quando a compatibilidade for confirmada | `EnumDisplaySettings`, `QueryDisplayConfig` e configuração do Windows |
| Overlays demais abertos, outro otimizador instalado | Processos, programas instalados + `data/optimizers.json` |

**Nota v2:** cada categoria (estabilidade, memória, vídeo, armazenamento, monitor, energia, Windows, rede, programas) tem
um teto de pontos que pode tirar. Dez avisos de disco não zeram a nota, e a estabilidade é a que pesa mais. O relatório
JSON (`reports\diagnostico-*.json`) traz a fonte de cada dado e de cada problema.

Se o catálogo não identificar a CPU ou alguma GPU, o diagnóstico continua completo e a otimização fica no nível 1. Para ajudar a cadastrar o equipamento, gere `--doctor --json`, revise o conteúdo e compartilhe o relatório com o suporte.
O diagnóstico destaca `memory-unreadable` quando as duas fontes de módulos não fornecem dados suficientes para verificar XMP/EXPO.
Em **[11] Configurações**, `pc.formFactor` aceita `auto`, `desktop` ou `laptop` no `settings.json`. A escolha manual vale
quando o tipo de PC fica não identificado. Um notebook identificado mantém essa classificação e avisa se Desktop estiver
configurado. Modos sem elevação usam a detecção automática quando o arquivo está protegido pelo Windows.

Na telemetria, a F36 acrescenta contadores por núcleo/tipo de CPU, threads do processo em primeiro plano, clocks e limites
da GPU NVIDIA, orçamento de VRAM via DXGI, fila/latência do disco, saúde dos serviços e dispositivos, além de pontes
somente leitura para HWiNFO e LibreHardwareMonitor. ADLX e IGCL ficam atrás de bindings validados e nunca instalam driver;
CP-19/CP-20 aparecem como indisponíveis quando o Windows não expõe um perfil PMU seguro.

A F28 classifica 633 modelos de CPU (Intel, AMD e Qualcomm) e 550 pares PCI de GPU, com a fonte da identificação no
diagnóstico. Radeon e Intel Arc são lidas pelos SDKs oficiais dos drivers (ADLX 2.0 e IGCL 1.1), sem instalar nada; a Arc
fica somente leitura. O menu de jogos mostra a matriz de anti-cheat por edição, com fonte e data, e a simulação avisa quando
um ajuste conflita com as exigências do anti-cheat.

Windows 10 22H2 roda só os modos de leitura (doctor, diagnóstico, métricas, monitor, simulação, reparo em leitura e análise de
CSV), com aviso de fim de suporte; aplicar ajustes exige Windows 11. Cada ajuste declara em `compat.os` as versões do Windows
em que existe. PCs de empresa (domínio, Entra ID ou MDM como o Intune) ficam somente leitura, porque as políticas da empresa
brigariam com os ajustes. O diagnóstico avisa quando há antivírus de terceiros e nunca sugere desligá-lo. Há build experimental
para Windows ARM64 (Snapdragon X), sem as fontes de sensores exclusivas de x64.

Em notebooks, o `--monitor` também apresenta fonte AC/bateria, carga, descarga, autonomia estimada, status, desgaste e ciclos
quando o Windows fornece esses campos. Com jogo catalogado ativo, mostra FPS por watt somente quando a descarga do sistema
é observada na bateria; no A/B, o relatório traz o mesmo valor ou `—` quando a potência não foi medida. O Guardian retoma o perfil na tomada, reverte para o comportamento econômico na bateria
e não aplica um plano agressivo quando a fonte é desconhecida; modos do fabricante são recomendações somente leitura.

## Configuração dentro dos jogos

Em Jogos & Streaming, o NOVAIS boost aplica um preset competitivo direto no arquivo de configuração do jogo
(`data/games/<id>.json`), com a mesma revisão, backup e reversão dos outros ajustes:

| Jogo | Arquivo | O que muda | Evidência |
|---|---|---|---|
| Counter-Strike 2 | `Steam\userdata\<conta>\730\local\cfg\cs2_video.txt` (uma vez por conta Steam que já jogou) | V-Sync desligado, MSAA 2x, shader baixo | `experimental` (chaves vistas em arquivos de jogadores; a Valve não documenta) |
| Fortnite | `%LOCALAPPDATA%\FortniteGame\Saved\Config\WindowsClient\GameUserSettings.ini` | V-Sync desligado e limite de FPS para VRR | `documented` (UGameUserSettings do Unreal Engine) |
| Rainbow Six Siege | `Documentos\My Games\Rainbow Six - Siege\<conta>\GameSettings.ini` (uma vez por conta Ubisoft) | `FPSLimit` para VRR | `documented` (a Ubisoft documenta o `FPSLimit` em `[DISPLAY]`) |
| Apex Legends | `%USERPROFILE%\Saved Games\Respawn\Apex\local\videoconfig.txt` | V-Sync e sombras do sol desligados | `experimental` (chaves vistas em arquivos de jogadores) |

- **Regras:** recusa aplicar ou reverter com o jogo aberto (ele regrava o arquivo ao fechar), não mexe em arquivo
  somente leitura e falha fechada se a chave não existir ou aparecer repetida. Nunca cria arquivo nem chave.
- **Backup:** o arquivo inteiro vai para o backup antes da primeira mudança. Ao reverter, ele volta byte a byte; se o jogo
  regravou o arquivo depois, só as chaves do preset voltam, e o resto do que o jogo salvou fica.
- **Limite de FPS:** com G-Sync/FreeSync e Reflex, `Hz − Hz²/3600` (144 Hz → 138, 240 Hz → 224); com VRR sem Reflex,
  3 abaixo do Hz; sem VRR, o limite do jogo não é alterado (`FrameCap.For`).
- **Fora por enquanto:** VALORANT (as configurações ficam no servidor da Riot), Call of Duty (o nome e o formato do `.cst`
  mudam a cada título), Overwatch 2 (a Blizzard restringiu a edição manual do `Settings_v0.ini`) e League of Legends (sem fonte
  confiável para as chaves do `game.cfg`). Esses jogos mostram só as dicas.
- Opções de inicialização do Steam aparecem prontas para copiar (o `localconfig.vdf` não é editado).

## Process Guardian v2

- Acorda por evento quando um processo abre (`Win32_ProcessStartTrace`), sem varrer a lista de processos com o PC parado.
- Durante o jogo: prioridades, modo de eficiência e CPU Sets do segundo plano, plano de energia (opcional), lista standby
  (opcional) e alertas de RAM acima de 90%, VRAM acima de 95% (NVIDIA) e processo vazando memória (crescendo por 30 min).
  Os alertas aparecem na janela do Guardian e no log. Tudo volta ao normal quando o jogo fecha.
- O processo do jogo só é alterado se não tiver anti-cheat de kernel, ou com `guardian.touchProtectedGames`.
- Exclusões do Defender para as pastas dos jogos: opcional, no menu do Guardian, reversível (o Defender continua ligado).

## GPU por jogo

- **NVIDIA:** em Jogos & Streaming, cada jogo detectado pode ter o modo de energia em "Preferir desempenho máximo" no
  próprio perfil do driver (DRS), sem deixar a GPU em clock alto o tempo todo. Se o jogo não tiver perfil, um perfil
  "NOVAIS boost - jogo.exe" é criado; ao reverter, ele é apagado. Perfis predefinidos da NVIDIA nunca são apagados: só a
  configuração volta. Opcional: limite de FPS do driver para G-Sync (`experimental`). Os IDs foram conferidos no driver
  instalado (`NvAPI_DRS_GetSettingNameFromId`); o Low Latency Mode continua fora (use Reflex no jogo).
- **AMD:** a estrutura para ADLX está pronta (Anti-Lag ligado; Chill, Boost, Enhanced Sync e HYPR-RX desligados), mas a
  integração com o driver ainda não está nesta versão; a tela mostra as recomendações para fazer no AMD Software.
- **Intel Arc:** leitura via IGCL ainda não implementada.

## Entrada, áudio, rede e armazenamento

| Onde | O quê |
|---|---|
| Benchmark → 8 | **Teste de polling do mouse** (Raw Input numa janela invisível, 5 s): Hz medido, configuração provável e estabilidade. Avisa quando 4.000/8.000 Hz pesam numa CPU com menos de 8 núcleos |
| Diagnóstico | **Mapa USB**: mouse no mesmo controlador que webcam ou placa de captura. **SMART/NVMe**: temperatura, desgaste, erros de leitura e horas ligado (`MSFT_StorageReliabilityCounter`), cache de gravação. **Placa de rede**: RSS desligado e poucos buffers. **Afinidade de interrupções** forçada por outro otimizador. **Jogo em SSD SATA** com um NVMe disponível. BypassIO no cartão de hardware |
| Nível 1 | **Otimizações para jogos em janela** (`SwapEffectUpgradeEnable` dentro de `DirectXUserGlobalSettings`, sem apagar VRR/Auto HDR) |
| Nível 2 | **Áudio sem melhorias** nos dispositivos de reprodução ativos |
| Individual | Taxa máxima do monitor com confirmação e retorno automático em 15 s; **MPO desligado** (`experimental`, só para flicker; pode não ter efeito no 24H2/25H2). **Saída de áudio HDMI/DisplayPort** desativada, uma por placa (`experimental`) |
| Rede → 4 | **Ping até os servidores dos jogos**: relays oficiais da Valve (CS2, Dota 2) pela configuração pública do Steam, e a região da AWS para Fortnite, Apex e PUBG (`data/servers.json`) |
| Guardian | **Varredura de Wi-Fi em segundo plano pausada** durante o jogo (`guardian.wifiScanOff`, padrão ligado) e **OBS nos núcleos de segundo plano** (`guardian.obsCpuSets`, opt-in) |
| Jogos & Streaming | **Bitrate sugerido** pelo upload medido (Twitch, Kick, YouTube) e checklist de dois PCs / placa de captura |

Tipos de ação da F19: `directxSetting` (uma entrada de `DirectXUserGlobalSettings`) e `device` (ligar/desligar um dispositivo pelo `pnputil`).
Desligar o Nagle (`TcpAckFrequency`/`TCPNoDelay`) continua fora: não ajuda jogos modernos.

## Debloat

| Item | O que faz | Nível | Como voltar |
|---|---|---|---|
| Apps da Store (`data/bloat/appx.json`) | Remove só da sua conta: Clipchamp, Notícias, Clima, Solitaire, Obter Ajuda, Hub de Comentários, To Do, Power Automate, Family Safety (um ajuste por app, só os instalados) | 2 | Reverter reinstala pela Microsoft Store (`winget --source msstore`, precisa de internet). Se falhar, o backup fica guardado para tentar de novo |
| Edge em segundo plano | Políticas `BackgroundModeEnabled=0` e `StartupBoostEnabled=0` | 1 | Reverter |
| OneDrive e Teams | Só saem da inicialização (igual ao Gerenciador de Tarefas), nada é desinstalado | 1 | Reverter |
| Serviços de fabricantes (`data/bloat/oem.json`) | Atualização/diagnóstico de ASUS, MSI, Gigabyte, Corsair e Razer em **Manual** (nunca Desativado). Iluminação, ventoinhas e o serviço principal de cada app ficam fora | Individual (`experimental`) | Reverter |
| Serviços Xbox | Manual (o padrão do Windows), **nunca** em Ryzen X3D de 2 CCDs | 3 | Reverter |
| Efeitos visuais | "Melhor desempenho" mantendo fontes suavizadas e miniaturas | 1 | Reverter |
| Adiar atualizações de recurso | 90 dias (Windows Update para Empresas; não funciona no Home). Segurança continua chegando | 2 | Reverter |
| Hibernação | Desliga e libera o `hiberfil.sys` (mostra o tamanho). Só em desktop | Individual (`experimental`) | Reverter |
| Compressão de memória | Desliga com 32 GB+ (exige SysMain ligado) | Individual (`experimental`) | Reverter |

Nunca são removidos: Microsoft Store, Instalador de Aplicativo (winget), Xbox/Game Bar, Calculadora, Fotos, Terminal,
Segurança do Windows e as extensões de vídeo/imagem (`Debloat.NeverRemove`).

## Modo Reparar

Muitos jogadores já rodaram "pacotes de FPS" e otimizadores agressivos que deixam o Windows pior. O Modo Reparar
(menu 10, ou `--reparar` só para ver) procura e volta ao padrão do Windows:

| Reparo | Detecta | Restaura |
|---|---|---|
| Relógio de plataforma | `useplatformclock`, `useplatformtick`, `disabledynamictick`, `tscsyncpolicy` no BCD | Remove os elementos |
| Paginação | Nenhum arquivo de paginação | Gerenciado pelo sistema (um tamanho manual seu é mantido) |
| Serviços essenciais | WMI, BITS, Windows Update, áudio, DNS, DHCP, criptografia, agendador, log de eventos, firewall... **desativados** (`data/critical-services.json`) | Tipo de início padrão |
| Mitigações da CPU | `FeatureSettingsOverride` desligando Spectre v2/Meltdown | Remove o valor (valores que só ligam proteções extras ficam) |
| Defender e Windows Update | Políticas `DisableAntiSpyware`, `DisableRealtimeMonitoring`, `NoAutoUpdate`, `DisableWindowsUpdateAccess`... | Remove as políticas |
| Latência | `Win32PrioritySeparation` > 0x3F, `SystemResponsiveness` > 100, `LargeSystemCache`/`DisablePagingExecutive` ligados | Padrão do Windows |
| Pilha TCP | Ajuste automático da janela diferente de "normal", RSS desligado | `netsh int tcp set global` com o padrão |

A varredura é somente leitura e roda sem administrador (o BCD precisa de administrador para ser lido). Os reparos passam
pela mesma simulação, ponto de restauração e backup dos ajustes, e podem ser desfeitos em Reverter / Backups. Eles nunca
entram nos níveis, só agem em valores estragados e não desfazem nenhum ajuste do próprio NOVAIS boost (teste
`RepairsNeverUndoANovaisBoostTweak`). O diagnóstico avisa: "Encontramos N alterações de outros otimizadores".

Tipos de ação da F18: `appxPackage` (PackageManager, revert pelo winget) e `systemFeature` (hibernação e compressão de memória).
Requisitos novos em `compat.hardware`: `ram-32gb` e `not-home`.

Novos tipos de ação: `bcd` (bcdedit), `pagefile` (WMI) e `tcpGlobal` (netsh), além de `acceptRange` e
`acceptIfBitsClear` no registro e `accept` nos serviços, para que um reparo só aja em valores fora do padrão.

## Benchmark e prova de resultado

- **Provar ajustes** (menu 7 → 1): de 3 a 5 rodadas de 60 s **antes**, aplicar **um grupo** de ajustes (uma categoria:
  Energia, CPU, Rede...), reiniciar se o grupo pedir e repetir as rodadas **depois**. Os primeiros 10 s de cada rodada
  são descartados. O teste fica salvo entre um passo e outro, então dá para reiniciar no meio.
- **Veredito**: média, desvio padrão e intervalo de confiança de 95% por bootstrap (10.000 reamostragens das rodadas)
  para FPS médio, 1% low e 0,1% low em duas definições (média dos quadros mais lentos e percentil), e tempo de quadro P99.
  O veredito geral usa o FPS médio e a média dos 1% mais lentos. Veja as fórmulas em [Métricas de frame](docs/METRICAS.md).
  Travadas leves, médias e graves usam a mediana da captura e o piso configurável `benchmark.stutterMinimumMs` (8 ms por padrão).
- O resultado vira **evidência local** (`C:\ProgramData\NOVAIS boost\evidence.json`): um ganho real torna o ajuste
  `measured` neste PC (ele pode entrar nos níveis aqui), e uma piora tira o ajuste dos níveis aqui. Um grupo que deu
  "Dentro do ruído" ou "Piorou" pode ser revertido sozinho no fim do teste.
- **Relatório** `reports\benchmark-AAAAMMDD-HHMMSS.html`, auto-contido (sem internet, sem scripts), com a marca,
  o hardware, antes × depois com intervalos, gráfico de frametime e os ajustes aplicados.
- **Gargalo**: com os tempos de CPU e GPU do PresentMon, cada captura diz se o jogo está limitado pela GPU,
  pela CPU/sistema ou por um limite de FPS.
- **Latência de DPC/ISR por driver** (menu 7 → 2): gravação ETW de 20 s, somente leitura, com o top 10 de drivers pela
  chamada mais longa e pelo tempo total. Alerta acima de 500 µs, crítico acima de 1.000 µs, com a dica de cada driver.
- O **PresentMon 2.6.0** (Intel, MIT) vem na pasta `tools\` do pacote. O app confere o SHA256 antes de executá-lo.
  Licenças em [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## Métricas e telemetria

- **`--metricas`**: lista as 162 métricas do catálogo (`data/metrics.json`) com o estado de cada uma: 143 `native` (o app mede
  sozinho), 15 `bridge` (lê o HWiNFO ou o LibreHardwareMonitor quando você já usa um deles) e 4 `declared` (ainda sem fonte segura,
  com o motivo). Todas têm estado e fonte registrada. Mostra a cobertura por área. Com `--json`, sai em JSON. Não pede administrador.
- **`--explicar display.vrr`**: mostra como conferir G-SYNC, FreeSync e Adaptive Sync nos painéis oficiais. O guia é somente leitura; não confirma o VRR durante um jogo nem altera o driver.
- **`--monitor [--segundos N] [--csv arquivo.csv] [--obs]`**: painel ao vivo, atualizado a cada segundo, com CPU (PDH), memória e
  GPU NVIDIA (NVML), além do tamanho e da idade do cache convencional de shaders (releitura por minuto): valor atual, média,
  mínimo e máximo. Com um jogo do catálogo ativo, inicia uma sessão PresentMon separada para medir FPS/W quando houver descarga
  positiva da bateria. A opção `--obs` é opt-in e consulta somente `GetStats`/`GetStreamStatus` no OBS local; alertas dependem de amostras repetidas. `--csv` grava cada leitura com a fonte. Não pede administrador.
- **`--obs-custo <game-id> [--rodadas N]`**: alterna 3 a 5 capturas de OBS parado e gravação local, descarta aquecimento e compara FPS, 1% low e p99 pelo mesmo bootstrap A/B com IC 95%. Não inicia transmissão e salva o relatório JSON em `reports` do usuário.
- O diagnóstico em JSON e o relatório HTML do benchmark trazem a seção **Telemetria**, com a fonte de cada valor. Leitura
  ausente aparece como indisponível, nunca como zero.

## Frames e latência (F35)

- Cada captura mostra, além de FPS e lows: desvio padrão e coeficiente de variação do tempo de quadro, pacing
  (`MsAnimationError` do PresentMon ou a variação entre quadros), quadros que não chegaram à tela, quadros gerados
  (frame generation), fila de render e a **latência decomposta** (jogo → fila da GPU → render → tela).
- Alertas novos: fila de render com 2 quadros ou mais, mais de 5% de quadros perdidos e pacing irregular.
- O PresentMon roda com `--track_pc_latency` e `--track_frame_type`, que a versão 2.6 exige para gravar a latência
  do PC (Reflex) e o tipo de quadro.
- O teste de mouse mostra também o **polling pedido pelo teclado e pelo mouse USB** (`bInterval`, lido do hub como o
  USBView da Microsoft, sem driver).
- O teste de DPC/ISR mede também a **latência de agendamento** (pronto → rodando, p50 e p99), as **trocas de núcleo por
  segundo** e o controlador USB (`USBXHCI.SYS`).
- **`--analisar-csv arquivo.csv [--json]`** calcula tudo isso a partir de um CSV do PresentMon. O script
  `scripts\compare-capframex.ps1` compara o resultado com o CapFrameX (tolerância de 0,5%).
- O relatório HTML do benchmark ganhou distribuição, ritmo, quadros perdidos e a barra de latência de cada lado.

## Mais ganho real (F30)

- **`--otimizar [--confirmar]`**: diagnostica, escolhe só os ajustes com evidência (`documented` ou `measured`) compatíveis com
  este PC, mostra o que mudaria e, com `--confirmar`, aplica com backup e verifica relendo cada valor. Sem `--confirmar`, nada muda.
  O JSON usa `schemaVersion: 2`, registra resultados antes/esperado/depois e exclusões com motivo; relatórios da Parte 5 sem
  versão continuam legíveis como schema 1. `resultsKnownPercent` informa a cobertura e `executionComplete` fica falso quando
  algum ajuste do plano não tem resultado registrado.
- **`--jogo <id> [--confirmar] [--vrr]`**: guia e preset do jogo. Há guia com fonte oficial para 12 jogos; o preset só aplica
  quando a versão instalada é a que foi validada.
- **Assistentes de BIOS e de driver**: caminho do menu da BIOS por fabricante de placa (ASUS, MSI, Gigabyte, ASRock) e plataforma
  (AM4, AM5, LGA1700, LGA1851) para EXPO/XMP, Resizable BAR, iGPU, PBO e C-states; versão do driver da GPU contra a referência oficial,
  com link e guia de instalação limpa. O app nunca baixa nem instala driver ou BIOS.
- **Privacidade**: 29 políticas individuais (permissões de apps, Área de Transferência, Pesquisa, Spotlight, Edge), cada uma com a
  fonte oficial e reversão. Ficam fora dos níveis: você escolhe uma a uma. A tabela de equivalências está em `docs/PRIVACIDADE-AJUSTES.md`.
- **Modo Reparar com 16 reparos**: além dos anteriores, integridade e limites de inicialização (BCD), DEP, SmartScreen, UAC, firewall,
  Segurança do Windows escondida por política e manutenção agendada. Os reparos exibem o escopo antes de aplicar e permitem reversão.
- O reparo de cache SH-02 mede tamanho e idade das pastas convencionais e pode movê-las para backup reversível. Na primeira
  partida após a limpeza, o driver pode recompilar shaders e carregar mais devagar; arquivos novos bloqueiam a reversão até serem movidos.
- **Cache de shader**: depois que o driver da GPU muda, a limpeza roda uma vez e só com todos os jogos conhecidos fechados.
  Com um jogo aberto ela espera a próxima execução.

## Rede e entrada (F37)

- **Wi-Fi**: na tela de rede (menu 9), quando o adaptador é Wi-Fi, aparecem padrão (Wi-Fi 4 a 7), banda, canal, sinal em dBm e a
  velocidade do enlace, lidos pela API nativa do Windows (`WlanQueryInterface` e `WlanGetNetworkBssList`). Avisos: sinal fraco
  (abaixo de -67 dBm), a mesma rede disponível em 5 ou 6 GHz com sinal bom e canal disputado por 3 ou mais redes. O `--monitor`
  mostra o resumo ao vivo.
- **Rota até o servidor (menu 9 → 5)**: traceroute ICMP com perda e latência por salto. Perda só conta quando começa num salto e
  continua até o destino (o resto é o roteador limitando ICMP); o trecho (sua rede, provedor ou servidor) sai do endereço do salto.
- **Bufferbloat**: nota de A+ a F por download e por upload, valendo a pior das duas.
- **Servidores**: os 12 jogos têm entrada em `data/servers.json`, com a página oficial das regiões quando a empresa publica uma.
- **Rede durante a captura**: o benchmark mede ping, jitter e perda ao mesmo tempo que os quadros e avisa quando a maioria das
  travadas cai junto com picos de ping.
- **`--entrada [--json]`**: polling pedido por teclado e mouse, controladores USB compartilhados com câmera ou capturadora e
  aceleração do mouse, sem administrador.

## Manutenção

| Tarefa | Quando | O que faz |
|---|---|---|
| Limpeza semanal | sexta | Temporários, despejos de erro, logs, cache de miniaturas, itens da **Lixeira com mais de 30 dias** (pela data em que foram apagados), cache da Otimização de Entrega. Com opt-in: cache dos navegadores (Chrome, Edge, Brave) e dos launchers (Steam, Battle.net), só com o programa fechado. A pasta Prefetch nunca é apagada |
| Saúde mensal | dia 1 | Diagnóstico salvo, `DISM /RestoreHealth`, `sfc /scannow`, limpeza de componentes e ponto de restauração |
| Aviso de driver | quarta | Notificação quando o driver da placa de vídeo passou de 6 meses (não instala nada) |
| Teste de rede | quinta | Ping/jitter no log. Se você já aplicou "DNS mais rápido" e outro ficou 10 ms mais rápido, troca para ele (desfaz em Reverter tudo) |

Os alertas do Guardian, o aviso de driver e a troca de DNS aparecem como **notificação do Windows**.
Benchmark → 7 faz o **teste rápido de gargalo** (CPU, banda da memória e leitura do disco, ~30 s) e avisa quando a memória
ou o disco rendem menos da metade do esperado para a classe deles (`data/baselines.json`). Em Perfil do meu Hardware dá
para informar a **fonte (PSU)**: com uma fonte abaixo do recomendado para a placa de vídeo, o diagnóstico avisa.

## Base anônima de resultados (opcional)

Com o opt-in, cada "Provar ajustes" envia o resultado relativo (classe ampla de CPU/GPU, RAM, build do Windows e ajustes
testados). Quando houver pelo menos 30 amostras válidas e o IC 95% não cruzar zero, a base poderá mostrar uma estimativa
coletiva identificada como não medida neste PC. A medição local continua separada e tem prioridade. O envio depende do
aceite e de um endereço configurado para o backend.
Política: [docs/PRIVACIDADE.md](docs/PRIVACIDADE.md).

## Programa beta (acesso por convite)

Os relatórios beta incluem um nome de PC escolhido pelo testador e um ID aleatório da instalação; por isso são
pseudonimizados, não anônimos. Importar um convite não ativa o envio: cada relatório exige consentimento e confirmação do
destino e do JSON exato. O receptor ainda depende de implantação pelo responsável. O [guia do testador](docs/BETA_TESTADOR.md)
explica como preparar o PC, criar um ponto de restauração, revisar os relatórios e reverter os ajustes.

## Configurações

Arquivo opcional `C:\ProgramData\NOVAIS boost\settings.json` (só administradores podem alterar a pasta):

```json
{ "guardian": { "gamePriority": "aboveNormal" } }
```

| Opção | Valores | Padrão |
|---|---|---|
| `guardian.gamePriority` | `aboveNormal` ou `high` | `aboveNormal` (prioridade "Acima do normal" para o jogo) |
| `guardian.touchProtectedGames` | `true`/`false` | `false`: jogos com anti-cheat de kernel (Vanguard, EAC, BattlEye, Ricochet...) nunca têm o processo alterado |
| `guardian.efficiencyMode` | `true`/`false` | `true`: processos pesados em segundo plano vão para o modo de eficiência (EcoQoS) durante o jogo |
| `guardian.backgroundCpuSets` | `true`/`false` | `true`: em Intel híbrido, o segundo plano vai para os E-cores; em X3D de 2 CCDs, para o CCD sem V-Cache |
| `guardian.gameCpuSets` | `true`/`false` | `false` (experimental): fixa o jogo nos P-cores / CCD com V-Cache; nunca um jogo protegido |
| `guardian.powerPlanDuringGame` | `true`/`false` | `false`: plano NOVAIS boost só com o jogo aberto (nunca em X3D de 2 CCDs) |
| `guardian.standbyPurge` | `true`/`false` | `false`: limpa a lista standby só com menos de 1 GB livre e mais de 2 GB em standby, no máximo a cada 5 min |
| `guardian.lower` / `efficiency` / `ignore` | lista de processos | vazias: baixar prioridade, modo de eficiência ou nunca mexer |
| `guardian.wifiScanOff` | `true`/`false` | `true`: pausa a varredura de redes Wi-Fi em segundo plano enquanto o jogo roda |
| `guardian.obsCpuSets` | `true`/`false` | `false`: OBS/Streamlabs nos E-cores / CCD sem V-Cache durante o jogo |
| `cleanup.browsers` / `cleanup.launchers` | `true`/`false` | `false`: limpar o cache dos navegadores / launchers na limpeza semanal |
| `updates.check` | `true`/`false` | `true`: procurar versão nova ao abrir o menu |
| `updates.manifestUrl` | endereço https | `null`: o `latest.json` do GitHub Releases. Mude se as releases ficarem em outra hospedagem |
| `errorReports.enabled` / `endpoint` | `true`/`false`, `https://...` | desligado: relatório de erros sem dados pessoais |
| `termsAccepted` | data | preenchido ao aceitar o termo de uso |
| `community.enabled` / `endpoint` | `true`/`false`, `https://...` | desligado: base anônima de resultados |
| `pc.psuWatts` / `pc.psuRating` | 200 a 3000 / `bronze`, `gold`... | não informado: potência e certificação da fonte, usadas nos avisos |

Um arquivo inválido é ignorado (com aviso no log) e o padrão é usado.

## Desenvolvimento

Requer o SDK do .NET 10 (`winget install Microsoft.DotNet.SDK.10`).

```
dotnet build NovaisBoost.slnx -c Release -warnaserror
dotnet test  NovaisBoost.slnx -c Release
pwsh .\scripts\fetch-tools.ps1             # guarda o PresentMon em cache para os builds de desenvolvimento
pwsh .\scripts\build.ps1 -Version 1.0.0      # gera artifacts\publish\NOVAIS boost.exe
```

Cada execução do terminal lê o idioma de `settings.json` durante o comando e restaura o idioma do processo ao terminar;
os testes podem injetar `pt-BR` ou `en-US` sem depender do idioma do Windows.

Estrutura:

```
src/NovaisBoost.Core   regras puras e testáveis: motor de ajustes, backups, diagnóstico, perfis,
                       Guardian, benchmark, rede, cronogramas
src/NovaisBoost.App    acesso ao Windows (registro, serviços, WMI, NVAPI, powercfg, schtasks) e telas
data/tweaks/*.json     catálogo de ajustes (validado por tweak.schema.json)
data/profiles.json     perfis de hardware        data/processes.json  base de processos
data/cpus.json         famílias e modelos de CPU com fonte oficial
data/gpus.json         famílias de GPU por fabricante e dispositivo PCI
data/anticheat.json    requisitos de segurança por jogo e edição, com fonte e data de conferência
data/games.json        jogos e dicas
tests/NovaisBoost.Tests      testes xUnit do Core (sem tocar no Windows real)
tests/NovaisBoost.App.Tests  testes de telas e fluxos; quatro fluxos portáveis também rodam no job Linux, os que usam APIs nativas do Windows ficam na CI Windows
server/                  API beta, banco, painel e operação sob demanda; veja [documentação da API](server/docs/API.md)
.github/workflows/ci.yml     build e testes em Windows 2022/2025, Core e quatro fluxos App também no Ubuntu; cobertura Core 90% e App 75%
.github/workflows/mutation.yml  mutação semanal do Core crítico; atualiza audit-evidence.json em um PR e exige 83%
scripts/vm-test.ps1          só em VM: aplica o nível 3, reverte e compara o registro antes × depois
scripts/changelog.ps1        gera o CHANGELOG.md da versão a partir dos commits
```

Para adicionar um ajuste: crie um JSON em `data/tweaks/` seguindo o schema. O teste
`EachSystemTargetBelongsToASingleTweak` garante que dois ajustes não disputem o mesmo valor.

Todo ajuste declara o campo obrigatório `evidence`, que diz como sabemos que ele funciona:

| Valor | Quando usar | Onde aparece |
|---|---|---|
| `measured` | Ganho provado em benchmark (antes × depois). No PC do usuário, um "Ganho real" em Provar ajustes também conta | Níveis e ajustes individuais |
| `documented` | A Microsoft ou o fabricante documenta a opção e o efeito (política, opção das Configurações, painel do driver, palavra-chave NDIS); ajustes selecionáveis por nível têm URL oficial em `source` | Níveis e ajustes individuais |
| `experimental` | Sem comprovação oficial ou de benchmark; na dúvida fica em `individualOnly` | Só em "Ajustes individuais", com o aviso "Efeito não comprovado" |

O teste `LevelsOnlyContainProvenTweaks` falha se um nível (ou um perfil de hardware) incluir um ajuste `experimental`.
O audit exige uma URL oficial em todo ajuste selecionável por nível; a exceção é um valor individual marcado como `experimental` e `individualOnly`. Ajustes gerados no código (`DeviceTweaks.cs`, `StartupApps`, DNS) também informam a evidência.

`compat.hardware` bloqueia o ajuste quando o PC não atende ao requisito. `compat.antiCheat` (`Vanguard`, `FACEIT`,
`Easy Anti-Cheat`, `BattlEye`, `Ricochet`, `VAC`) não bloqueia: mostra um aviso na revisão quando um jogo com esse
anti-cheat está instalado.

Para renomear ou dividir um ajuste, crie ids novos e não reutilize o antigo. Os backups guardam o estado anterior de
cada valor, então "Reverter tudo" continua funcionando com o id antigo (teste `LegacyMmcssGamingBackupStillReverts`).

Guia de lançamento e checklist de testes: [docs/LANCAMENTO.md](docs/LANCAMENTO.md).
