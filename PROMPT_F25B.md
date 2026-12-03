Leia `AGENTS.md`, `PLANO_DE_ACAO.md` (Parte 3) e `ANALISE_COMPLETA.md` por completo antes de começar.

Tarefa: implementar **somente a F25b (pendências da validação da F24/F25)**, no branch `parte3-f24-f25`. São 4 itens,
nesta ordem, porque o P2 reaproveita o código nativo do P1. Não comece a F26. Leia o código antes de mudar e mantenha o
estilo dele.

## Contexto (o que a validação encontrou)

| # | Pendência | Evidência |
|---|---|---|
| P1 | A RAM tenta o WMI duas vezes (8 s + 12 s) antes do SMBIOS: até 20 s a mais num PC com WMI quebrado | `MemoryProbe.ReadModules` |
| P2 | O Guardian lê a RAM pelo `Win32_PerfFormattedData_PerfOS_Memory`, que estoura 5 s a frio no PC de desenvolvimento: o alerta de RAM > 90% falha e o loop trava 5 s a cada leitura | `GuardianSystem.cs:34`, `GuardianService.cs:126` |
| P3 | Gabinete "Other/Unknown" conta como notebook: um desktop montado perde os ajustes de desktop sem saber por quê | `HardwareProbe.IsPortableOrUnknown` |
| P4 | O download do SDK local (`.dotnet\`) do instalador nunca foi testado: todas as máquinas de teste já têm o SDK | `scripts/bootstrap.ps1` |

## Antes de codar
- `dotnet build NovaisBoost.slnx -c Release -warnaserror` e `dotnet test NovaisBoost.slnx -c Release` verdes
  (hoje: 0 avisos, 466 testes).
- Confirme o layout das estruturas nativas do P2 e do P3 na documentação da Microsoft e, para
  `SYSTEM_MEMORY_LIST_INFORMATION`, nos headers públicos do phnt (System Informer). Registre a fonte num comentário.

## P1 — RAM: SMBIOS primeiro, WMI só como reserva

O `Win32_PhysicalMemory` é montado a partir da própria tabela SMBIOS tipo 17. Ler a tabela direto
(`GetSystemFirmwareTable 'RSMB'`) dá os mesmos dados em menos de 50 ms, sem depender do WMI.

1. Nova ordem em `ReadModules`: **SMBIOS primeiro**. Se algum módulo permitir checar o perfil (`CanCheckProfile`), pare
   aí com a fonte `SMBIOS tipo 17`. Senão, faça **uma** tentativa no WMI com limite de 5 s e fique com o melhor dos dois.
   Se os dois falharem, use `memory-unreadable` (como hoje).
2. Orçamento total da leitura de módulos: no máximo 6 s, mesmo no pior caso.
3. Testes (com fakes, sem `Thread.Sleep`):
   - SMBIOS suficiente → WMI nunca é chamado;
   - SMBIOS vazio ou truncado → WMI chamado uma vez, com timeout ≤ 5 s;
   - os dois vazios → `memory-unreadable`;
   - a regra de canais (`ram-same-channel`) funciona com `DeviceLocator`/`BankLocator` vindos do SMBIOS.
4. Atualize o teste `ModuleProbeRetriesAndUsesFirmwareOnlyAfterWmiFails` para a ordem nova (renomeie).

## P2 — Guardian sem WMI no loop

1. Novo `NativeMemory` no App, compartilhado pelo diagnóstico e pelo Guardian:
   - `ReadUsage()`: `K32GetPerformanceInfo` (mova o código que já existe em `MemoryProbe.cs`);
   - `ReadLists()`: `NtQuerySystemInformation(SystemMemoryListInformation = 80)` → `SYSTEM_MEMORY_LIST_INFORMATION`.
     Livre = (ZeroPageCount + FreePageCount) × página. Standby = soma de `PageCountByPriority[0..7]` × página.
     Habilite `SeProfileSingleProcessPrivilege` do mesmo jeito que `PurgeStandbyList` já faz.
2. Cálculo puro no Core (`MemoryStats.From(...)`), com testes: conversão de páginas, overflow, valores zerados.
3. Guardian:
   - `UsedPercent` sempre do `GetPerformanceInfo`;
   - se `ReadLists()` falhar, standby fica desconhecido e a limpeza da standby **não roda** (falha fechada), com uma
     única linha de log por sessão;
   - nenhuma consulta WMI dentro de `Memory()`, e a função toda abaixo de 50 ms.
4. Auditoria: as outras consultas `Win32_PerfFormattedData_*` (`DeepProbe.cs:511`, teste de CPU sob carga, e
   `NetworkTools.cs:21`, carga de DPC) usam o mesmo provedor lento a frio. Dê a elas um timeout explícito e uma
   falha que não trave a tela, e documente.
5. `--doctor`:
   - nova verificação **"Listas de memória (standby)"**, que lê o `ReadLists()` em modo somente leitura. Ela prova
     no PC real que o Guardian consegue ler a standby, sem rodar o Guardian;
   - a verificação `Win32_PerfFormattedData_PerfOS_Memory` passa de vermelho para **amarelo** quando falha, com o
     texto "não é usada pelo app; contadores de desempenho lentos ou corrompidos". Só sugira, nunca execute,
     `lodctr /R` ou `winmgmt /resyncperf`.

## P3 — Tipo de PC por vários sinais, não só pelo gabinete

1. Core: `enum FormFactor { Desktop, Laptop, Unknown }` e `FormFactorClassifier.Classify(sinais)` puro. Sinais:
   - `PowerDeterminePlatformRoleEx(POWER_PLATFORM_ROLE_V2)`, o perfil que o próprio firmware declara na tabela ACPI;
   - `CallNtPowerInformation(SystemPowerCapabilities)` → `LidPresent`, `SystemBatteriesPresent`, `BatteriesAreShortTerm`
     (um no-break aparece como bateria de curta duração);
   - `ChassisTypes` (como hoje).
2. Regras:
   - **Laptop** se houver tampa, ou bateria de longa duração, ou gabinete portátil, ou papel Mobile/Slate;
   - **Desktop** se nenhum desses sinais aparecer e o papel ou o gabinete forem de desktop/workstation;
   - **Unknown** no resto.
3. `Unknown` continua bloqueando os ajustes de desktop (segurança primeiro), mas agora **com motivo visível**: no
   diagnóstico ("Tipo de PC: não identificado"), no card de hardware e no motivo de cada ajuste pulado na simulação.
4. Novo `pc.formFactor` em `settings.json` (`auto` | `desktop` | `laptop`), editável em [11] Configurações:
   - vale só quando a detecção dá `Unknown`;
   - se a detecção der `Laptop` (tampa ou bateria real), `desktop` é ignorado com aviso.
5. `OsInfo` ganha `FormFactor` e a fonte da decisão, e `IsLaptop` passa a derivar dele (sem quebrar quem usa).
   `GuardianEnvironment.CanUseDesktopPlan` usa o mesmo classificador.
6. Testes em tabela:
   - gabinete 3 → Desktop;
   - gabinete "Other" + papel Desktop + sem tampa → Desktop;
   - no-break (bateria de curta duração) → Desktop;
   - tampa → Laptop;
   - tudo desconhecido → Unknown;
   - override aceito em Unknown e ignorado em Laptop.

## P4 — Testar de verdade o SDK local do instalador

1. `bootstrap.ps1 -ForcarSdkLocal`: ignora o `dotnet` do sistema e sempre usa ou instala o `.dotnet\`. É uma opção de
   teste, documentada só no `docs/LANCAMENTO.md`.
2. CI: no job `installer`, rode `INSTALAR.cmd -SoDiagnostico -SemAtalhos -ForcarSdkLocal` e falhe se:
   - `.dotnet\dotnet.exe` não existir;
   - o log não tiver a linha da instalação do SDK.
3. `scripts/sandbox-test.ps1`, um teste num "PC de cliente" limpo usando o **Windows Sandbox**, que não tem SDK, Git
   nem PowerShell 7:
   - gera o ZIP com `git archive HEAD` (isso também prova que o `.gitattributes` entrega o `.cmd` com CRLF);
   - cria um `.wsb` que mapeia o ZIP somente leitura e uma pasta de resultados gravável;
   - o `LogonCommand` extrai o ZIP em `...\Área de Trabalho\NOVAIS boost` dentro do Sandbox, roda
     `INSTALAR.cmd -SoDiagnostico -SemAtalhos` e grava `resultado.json` (código de saída, tempo, SDK local presente,
     CRLF do `.cmd`, últimas 30 linhas do log);
   - o script espera o resultado por até 15 min, mostra um resumo e sai com código 0 só se tudo passar.
4. Se o recurso do Windows Sandbox não estiver ativo, o script **só explica** como ativar (Recursos do Windows) e sai
   com código 3. Não ative nada.

## Critérios de aceite
- `dotnet build -warnaserror` sem warnings e `dotnet test` 100% verde. `LevelsOnlyContainProvenTweaks`,
  `EachSystemTargetBelongsToASingleTweak`, `RepairsNeverUndoANovaisBoostTweak` e `LaptopNeverGetsBatteryHostileTweaks`
  passam.
- Neste PC: `--diagnostico --json` traz `moduleSource = "SMBIOS tipo 17"` e os 2 pentes DDR5. O `--doctor` mostra
  "Listas de memória (standby)" em verde, com valores próximos aos do Monitor de Recursos (diferença de até 10%; anote
  os números). O `formFactor` sai `Desktop`, com a fonte da decisão.
- `INSTALAR.cmd -SoDiagnostico -SemAtalhos` continua passando neste repositório.
- Regra 7 do `AGENTS.md`: não rode o Guardian, nenhum `--aplicar`, nenhuma limpeza de standby nem nenhum ajuste real
  nesta máquina. Tudo que altera o sistema é testado com fakes. O `sandbox-test.ps1` só roda se o Sandbox já estiver
  ativo.

## Ao terminar
Atualize o README (fontes da RAM, tipo de PC e `pc.formFactor`), o `docs/LANCAMENTO.md` (Sandbox, `-ForcarSdkLocal`,
notebook × desktop × no-break) e uma linha "F25b" na tabela P3.2 do `PLANO_DE_ACAO.md`.
Pare e me entregue:
- arquivos alterados, agrupados por P1–P4;
- os números medidos neste PC (tempo do diagnóstico, standby lida × Monitor de Recursos, `formFactor` e fonte);
- como testar e o que ficou pendente.

Se algo estiver ambíguo, escolha a opção mais segura e registre a decisão; não pare para perguntar.
Não faça commit: eu valido e faço os commits por pendência.
