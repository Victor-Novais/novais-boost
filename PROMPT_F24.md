Leia `AGENTS.md`, `PLANO_DE_ACAO.md` e `ANALISE_COMPLETA.md` por completo antes de começar, com atenção às seções 5.2,
6 e 7 (F24 e F25) da análise.

Tarefa: implementar **somente as Fases F24 (Instalador universal + `--doctor`) e F25 (Correções críticas)** do NOVAIS
boost. Não comece a F26 nem outra fase. F0 a F23 já existem (algumas parciais): leia o código antes de mudar qualquer
coisa e mantenha o estilo dele.

## Antes de codar
- Rode `dotnet --version` (o `global.json` exige o SDK 10.0.404 ou mais novo da mesma faixa).
- Rode `dotnet build NovaisBoost.slnx -c Release -warnaserror` e `dotnet test NovaisBoost.slnx -c Release` para
  confirmar que a base está verde (hoje: 0 avisos, 368 testes).
- **Passo 0 — plano:** acrescente ao `PLANO_DE_ACAO.md` a "Parte 3 do roadmap (F24 a F32)" a partir da seção 7 do
  `ANALISE_COMPLETA.md`: tabela de fases, marcos v1.4/v1.5/v2.0 e a tabela de status P3.2 com F24 a F32 pendentes.
  Atualize também a seção "Próximo passo".

## Entregas da F24 — Instalador universal

1. **`INSTALAR.cmd` na raiz** (só ASCII no arquivo, para não depender da página de código do `cmd`):
   `cd /d "%~dp0"`, chama `powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\bootstrap.ps1" %*`
   e faz `pause` só em caso de erro.

2. **`scripts/bootstrap.ps1`**, compatível com o **Windows PowerShell 5.1** (o que vem no Windows):
   - Sem `??`, ternário, `&&`/`||`, `-Parallel` nem nada que seja só do PowerShell 7. Salve o arquivo em **UTF-8 com
     BOM**: o 5.1 lê .ps1 sem BOM como ANSI e estraga os acentos. Mensagens em português do Brasil.
   - Passos: (0) `Unblock-File` nos scripts, TLS 1.2, log em `artifacts\install.log`; (1) pré-checagem: Windows 11
     (build ≥ 22000), arquitetura x64 (ARM64 → mensagem "ainda não suportado, previsto na F29"), 3 GB livres, internet;
     (2) SDK: usa o `dotnet` do sistema se atender ao `global.json`, senão baixa o `dotnet-install.ps1` oficial
     (`https://dot.net/v1/dotnet-install.ps1`) e instala em `.dotnet\` na raiz com `-JSonFile global.json -InstallDir
     .dotnet -NoPath` (sem admin, sem mexer no PATH nem no sistema); (3) compila chamando o `build.ps1`; (4) instala em
     `%LOCALAPPDATA%\Programs\NOVAIS boost` e cria atalhos no Menu Iniciar e na Área de Trabalho (abrindo pelo Windows
     Terminal quando existir); (5) abre o `NOVAIS boost.exe` (o próprio app pede o UAC).
   - Parâmetros: `-Atualizar` (`git pull --ff-only` se for um clone, e recompila), `-ComTestes`, `-SoDiagnostico`
     (compila e roda só `--diagnostico`, sem UAC), `-SemAtalhos`, `-Desinstalar` (roda `--desinstalar`, depois apaga a
     pasta instalada e os atalhos; nunca apaga `%ProgramData%\NOVAIS boost` sem perguntar).
   - Idempotente: rodar de novo só recompila. Toda falha mostra o que fazer e as últimas linhas do log.
   - O passo "baixar o release assinado" da seção 6.3 fica como TODO documentado: ainda não existe release assinado (F31).

3. **`scripts/build.ps1`**: novos `-SkipTests` e `-Runtime` (padrão `win-x64`), aceitar um `-Dotnet <caminho>` (o
   bootstrap passa o `.dotnet\dotnet.exe`) e funcionar no PowerShell 5.1 e no 7. O comportamento atual sem parâmetros
   não muda (o teste `BuildScriptDownloadsThePinnedPresentMon` continua passando).

4. **`.gitignore`**: `.dotnet/` e `dist/`.

5. **`NOVAIS boost.exe --doctor`** (somente leitura, sem admin; `--json` para saída em JSON):
   versão/edição/build do Windows, arquitetura, admin, WMI respondendo (com o tempo de cada consulta), NVAPI/NVML
   carregando, PresentMon presente com o SHA256 certo, espaço livre, antivírus de terceiros (`root\SecurityCenter2`),
   PC em domínio/MDM, outros otimizadores (`data/optimizers.json`) e o resultado verde/amarelo/vermelho de cada item.
   Lógica de classificação pura no Core, com testes; coleta no App.

6. **CI**: um job no `.github/workflows/ci.yml` que roda `INSTALAR.cmd -SoDiagnostico -SemAtalhos` no `windows-latest`
   e falha se o exe não for gerado.

7. **README**: seção "Instalar em 1 minuto" no topo (clonar ou baixar o ZIP → `INSTALAR.cmd`).

## Entregas da F25 — Correções críticas

1. **RAM com tempo limite (25.1)**: no PC de desenvolvimento, o `--diagnostico` mostra "Não foi possível ler: RAM:
   Tempo limite expirou" e as regras de EXPO e de canais não rodam. Ache a causa em `HardwareProbe.cs`/`Wmi.cs`
   (timeout, consulta lenta, ordem das consultas), aumente o limite só onde for preciso, faça uma nova tentativa e
   acrescente a leitura de reserva por SMBIOS tipo 17 (`GetSystemFirmwareTable('RSMB')`, parser puro no Core com teste
   sobre bytes de exemplo). Quando nenhuma fonte responder, crie a regra `memory-unreadable` (Aviso) no diagnóstico,
   em destaque, dizendo que o EXPO/XMP não pôde ser verificado.

2. **Modo MSI (25.2)** em `DeviceTweaks.cs`: nunca sobrescrever um `MSISupported=0` gravado pelo driver. Só GPU, NVMe e
   rede ficam `documented`. USB/HDC vão para um ajuste separado `msi-mode-other`, `experimental`. Extraia a decisão
   para uma função pura testável (valor ausente / 0 / 1 × classe do dispositivo).

3. **Notebook e bateria (25.3)**: audite os ajustes dinâmicos (`nic-power`, `nic-interrupt-moderation`, USB) e os do
   catálogo. Todo ajuste que gasta bateria declara `compat.hardware: desktop` ou um novo `laptop-ac-only` (só sugerir;
   a lógica de tomada × bateria fica para a F27). Teste novo: `LaptopNeverGetsBatteryHostileTweaks`.

4. **Testes da camada App (25.4)**: pelo menos 40 testes novos em `tests/NovaisBoost.App.Tests` cobrindo o que dá
   para cobrir sem tocar o Windows real (CommandLine, parsers de saída do powercfg/netsh/bcdedit, `--doctor`,
   `--json`, SettingsView). Os que precisam de API do Windows ficam marcados para rodar só na CI.

5. **`--json` (25.5)** em `--diagnostico`, `--simular` e `--reparar`: saída só com JSON no stdout (sem banner), para
   o laboratório da F26 e para suporte.

## Critérios de aceite
- `dotnet build -warnaserror` sem warnings e `dotnet test` 100% verde.
- `LevelsOnlyContainProvenTweaks`, `EachSystemTargetBelongsToASingleTweak` e `RepairsNeverUndoANovaisBoostTweak` passam.
- `INSTALAR.cmd -SoDiagnostico -SemAtalhos` funciona **neste repositório**, cujo caminho tem acento, espaço e OneDrive
  (`Área de Trabalho`), tanto no `powershell.exe` 5.1 quanto no `pwsh`.
- `--diagnostico` neste PC lê a RAM (ou mostra `memory-unreadable` em destaque, nunca só a linha cinza).
- `--doctor`, `--doctor --json`, `--diagnostico --json`, `--simular --json` e `--reparar --json` rodam sem erro.
- Nenhum ajuste real executado nesta máquina (regra 7 do `AGENTS.md`): só modos somente leitura e fakes. O bootstrap
  pode instalar o SDK local em `.dotnet\`, mas não pode rodar `--aplicar` nem abrir o menu durante os testes.

## Ao terminar
Atualize o README, o `docs/LANCAMENTO.md` (checklist: instalar numa VM Windows 11 limpa a partir do ZIP, sem SDK, sem
git e sem pwsh, em menos de 5 min) e a tabela P3.2 do `PLANO_DE_ACAO.md` com o status de F24 e F25.
Pare e me entregue: arquivos alterados, a causa do timeout da RAM, como testar, decisões tomadas e o que ficou pendente.
Se algo estiver ambíguo, escolha a opção mais segura e registre a decisão; não pare para perguntar.
Não faça commit: eu reviso antes.
