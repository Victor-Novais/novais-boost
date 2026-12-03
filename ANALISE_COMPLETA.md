# NOVAIS boost — Análise completa e plano de evolução (02/12/2026)

> Raio-X do projeto em `main` (`a251270`, depois da F23), feito com leitura do código, build, testes e execução real
> dos modos somente leitura (`--diagnostico` e `--simular`) no PC de desenvolvimento. Nada foi aplicado.
>
> **Meta pedida:** nota 9 ou mais em todas as métricas, sem foco em visual (o produto é o terminal), rodando em
> **qualquer PC** (desktop e notebook) e com **um executável na raiz** que instala, compila e roda depois de um `git clone`.

---

## 1. Veredito em uma frase

**Nota geral hoje: 6,0/10.** A engenharia de segurança (backup, reversão, simulação, anti-cheat, reparo) já é de nível
9 e lidera o mercado. O que puxa a nota para baixo é: **nenhum ajuste foi provado em benchmark** (0 `measured`),
**nada foi validado em hardware real** (portão V nunca executado), **notebook quase não é otimizado**, só roda em
**Windows 11 x64** e **não existe instalador**: no PC de um cliente, hoje é preciso ter o SDK do .NET e saber compilar.

---

## 2. Estado atual (medido hoje)

| Item | Valor |
|---|---|
| Build | `dotnet build -warnaserror`: **0 avisos, 0 erros** (SDK 10.0.404) |
| Testes | **368 passando** (363 Core + 5 App), 0 falhas |
| Código | Core ~3.900 linhas · App ~6.700 linhas · testes ~4.400 linhas · GUI ~320 linhas |
| Catálogo | 41 ajustes JSON (33 `documented`, 8 `experimental`, **0 `measured`**) + ajustes dinâmicos (MSI, placa de rede, QoS, GPU por jogo, áudio, apps da Store) + 7 reparos |
| Perfis de hardware | 20 (X3D 1/2 CCDs, Zen 3/4/5, Intel 12–14 e Ultra 200S, RTX/GTX, Radeon, Arc, DDR4/DDR5, 16/32 GB, notebook, ASUS/MSI/Gigabyte) |
| Jogos | 12 com dicas + OBS; preset no arquivo do jogo em 4 (CS2, Fortnite, R6, Apex), com fixtures reconstruídos, não com arquivos reais |
| Plataforma | Windows 11 (build ≥ 22000), `win-x64`, exe único auto-contido, sem assinatura |

### 2.1 O que o diagnóstico achou no seu PC (Ryzen 5 7600X · RTX 4070 · B650M · Win 11 25H2)

**Nota de saúde 64/100.** Perdas: vídeo −16, estabilidade −7, armazenamento −7, Windows −4, energia −2.

| Severidade | Achado | Ganho potencial |
|---|---|---|
| Atenção | **Resizable BAR desligado** na RTX 4070 | 0–10% conforme o jogo (só na BIOS) |
| Atenção | 2 desligamentos sem aviso (Kernel-Power 41) em 30 dias | Estabilidade |
| Atenção | Driver de vídeo de 19/01/2026 | Correções e perfis de jogos novos |
| Atenção | C: com 13% livre | Desempenho do SSD e do Windows Update |
| Info | BIOS 2613 de 04/2024 | Estabilidade de RAM/CPU (AGESA) |
| Info | Plano "SilvaBoostFps - Ultimate Performance" de outro otimizador | Conflito de ajustes |
| Info | Afinidade de interrupções forçada no NVMe e no AHCI (outro otimizador) | Normalmente pior que o padrão |
| Info | iGPU Radeon ativa junto com a RTX | Jogo/OBS na GPU errada |
| **Falha** | **"Não foi possível ler: RAM: Tempo limite expirou"** | **A checagem de EXPO e de canais (o maior ganho possível num Zen 4) não rodou** |

A simulação do nível 2 mostrou **28 ajustes já aplicados** neste PC e 15 pendentes (debloat, efeitos visuais, plano
de energia, adiar updates). Ou seja: **aqui, o que o NOVAIS boost ainda pode mudar sozinho tem efeito quase nulo em
FPS.** Os ganhos que sobram (ReBAR, EXPO, BIOS, espaço em disco) dependem de você agir na BIOS ou no Windows. É assim
na maioria dos PCs, e é por isso que o diagnóstico e o reparo valem mais que os ajustes de registro.

---

## 3. Quanto ele realmente melhora o PC (expectativa honesta)

Faixas típicas de testes públicos independentes e da documentação dos fabricantes. **Não foram medidas neste projeto
ainda**: são as hipóteses que o laboratório de prova (F26) precisa confirmar.

| Cenário do PC | FPS médio | 1% low / travadas | Latência | De onde vem o ganho |
|---|---|---|---|---|
| Desktop moderno, Windows limpo, drivers em dia | +0 a 3% | +0 a 5% | ≈ igual | Ajustes de registro, serviços, plano de energia (perto do ruído) |
| Desktop **mal configurado** (XMP/EXPO off, 60 Hz, x8 no PCIe, RAM em 1 canal, jogo na iGPU, ReBAR off) | **+10 a 40%** | **+15 a 50%** | menor | **Diagnóstico** + o usuário corrige na BIOS/Windows |
| PC com 8 GB e muito bloat aberto | +5 a 15% | **+20 a 60%** | menor | Guardian, debloat, inicialização, standby |
| PC "estragado" por pacote de FPS | volta ao normal | **some a travada** | volta ao normal | **Modo Reparar** (HPET/BCD, paginação, serviços) |
| **Notebook** na bateria, em modo silencioso ou com o jogo na iGPU | **+20 a 80%** | grande | menor | Tomada, modo do fabricante, dGPU/MUX. **Hoje o app quase não atua aqui** |
| Jogo com preset ruim (V-Sync, sombras, sem limite para VRR) | +10 a 50% | grande | **−10 a −30 ms** | **Preset no arquivo do jogo** + Reflex/Anti-Lag + limite de FPS |

**Conclusão:** o produto entrega mais onde tem menos cobertura (notebook, presets de jogo, GPU AMD/Intel) e menos onde
tem mais cobertura (ajustes de registro). O plano abaixo inverte isso.

---

## 4. Scorecard: todas as métricas do mercado

Critério: **10 = o máximo que um otimizador seguro, sem driver de kernel e sem quebrar anti-cheat, consegue entregar.**
Assim, 9 é atingível em todas as linhas.

| # | Métrica | Hoje | Meta | Por que a nota de hoje | Fase que leva a 9+ |
|---|---|---|---|---|---|
| 1 | FPS médio | 5 | 9 | Ajustes de registro dão pouco; o ganho grande (EXPO, ReBAR, preset do jogo) depende do usuário ou de poucos jogos | F30 |
| 2 | 1% / 0,1% low (consistência) | 6 | 9 | Guardian, standby, MPO e HAGS ajudam; falta limpar o cache de shader corrompido, preset por jogo e limite de FPS em mais jogos | F30 |
| 3 | Latência de input/sistema | 6 | 9 | MSI mode, timer, mouse; Reflex/Anti-Lag só como dica; sem medir click-to-photon por padrão | F30 |
| 4 | Latência DPC/ISR | 7 | 9 | ETW por driver é excelente, mas nunca rodou numa VM ou num PC real | F26 |
| 5 | Rede para jogos | 6,5 | 9 | Ping/jitter/bufferbloat/DNS/QoS; DNS não muda o ping do jogo; falta diagnóstico de Wi-Fi (canal, banda, sinal) e roteador | F30 |
| 6 | Leveza (CPU/RAM do Guardian, tamanho) | 7 | 9 | Por evento, mas o consumo parado nunca foi medido (B9) | F26 |
| 7 | Medição (benchmark) | 8 | 9,5 | PresentMon embutido, IC 95% por bootstrap, A/B por grupo, HTML. Falta um cenário repetível guiado por jogo | F26 |
| 8 | Evidência por ajuste | 4 | 9 | **0 ajustes `measured`**; a base coletiva não foi publicada | F26, F32 |
| 9 | Diagnóstico | 8 | 9,5 | Muito profundo (PCIe, WHEA, microcódigo, NVML...). **Bug: a RAM deu timeout e o EXPO não foi checado**; sem temperatura de CPU | F25, F27 |
| 10 | Modo Reparar | 8,5 | 9,5 | Exclusivo no mercado; falta validar com `vm-damage.ps1` | F26 |
| 11 | Reversibilidade e backup | 9 | 9,5 | Ponto de restauração, backup por valor, reversão no meio do lote, proteção de boot | F26 (validação) |
| 12 | Anti-cheat | 8,5 | 9,5 | Sem driver, sem injeção, jogo protegido não é tocado; aviso de HVCI/Vanguard | F28 |
| 13 | Validação em hardware real | **2** | 9 | Portão V nunca executado (F12–F23) | F26 |
| 14 | Cobertura desktop (CPU/GPU) | 6 | 9 | Perfis só para Zen 3+ e Intel 12+; X3D detectado pelo nome; nada para Ryzen 1000–3000, Intel 6ª–11ª | F28 |
| 15 | Cobertura de notebook | **3** | 9 | Plano de energia e power throttling bloqueados em notebook; perfil "Notebook" com 0 ajustes; sem MUX, sem modo do fabricante, sem tomada × bateria | F27 |
| 16 | GPU AMD e Intel | 4 | 8,5 | ADLX e IGCL são só estrutura; precisa de Radeon/Arc física | F28 |
| 17 | Windows e arquitetura | 4 | 8,5 | Só Windows 11 x64. Windows 10 e ARM64 (Snapdragon) ficam de fora | F29 |
| 18 | Jogos (config dentro do jogo) | 4,5 | 9 | 4 jogos, nenhum validado com arquivo real | F30 |
| 19 | Instalação e primeiro uso | **2,5** | 9 | Sem instalador; precisa do SDK e do `pwsh`; no cliente, `git clone` não basta | F24 |
| 20 | Distribuição e confiança | 3 | 9 | Exe sem assinatura (SmartScreen); a atualização automática recusa versão sem assinatura, então está desligada na prática | F31 |
| 21 | Engenharia e testes | 8 | 9,5 | 368 testes, CI, 0 avisos. Camada App (~6.700 linhas) com só 5 testes | F25 |
| 22 | Transparência | 9 | 9,5 | Simulação, evidência por ajuste, fonte de cada dado no JSON | — |
| 23 | Automação (Guardian e cronogramas) | 8 | 9,5 | Nível Process Lasso; falta tomada × bateria e validar EcoQoS/CPU Sets | F27, F26 |
| 24 | Debloat e privacidade | 7 | 9 | Seguro e reversível, porém menos granular que O&O ShutUp/WinUtil | F30 |
| 25 | Idioma | 5 | 9 | Só menu, termo, Configurações e GUI em inglês | F32 |
| | **Média** | **6,0** | **9,1** | | |

### 4.1 Comparação rápida com o mercado

| Ferramenta | Onde ela ganha do NOVAIS boost hoje | Onde o NOVAIS boost já ganha |
|---|---|---|
| Chris Titus WinUtil | Instala com 1 comando (`irm … \| iex`), debloat granular, roda em Win10 | Reversão real, benchmark, diagnóstico, anti-cheat |
| Hone.gg | Instalador assinado, 1 clique, marketing | Transparência, prova estatística, reparo |
| Process Lasso | Validado em milhões de PCs, notebook, tomada × bateria | Integrado com o resto (diagnóstico, prova, perfis) |
| Atlas/ReviOS | Ganho maior em PC fraco (Windows recortado) | Não exige reinstalar, não quebra anti-cheat nem updates |
| G-Helper / Legion Toolkit | Controle do modo do fabricante em notebook | Todo o resto |

---

## 5. Viabilidade: rodar em QUALQUER PC

### 5.1 Matriz de cobertura atual

| Alvo | Hoje | Problema | Correção (fase) |
|---|---|---|---|
| Desktop AMD Zen 3/4/5, Intel 12ª–14ª/Ultra, RTX/GTX | ✅ bom | X3D/2 CCDs detectados pelo nome (regex) | Topologia real por API (F28) |
| Desktop Ryzen 1000–3000, Intel 6ª–11ª | 🟡 genérico | Sem perfil; só ajustes universais | Perfis + caminho "hardware desconhecido" (F28) |
| Radeon / Intel Arc | 🟡 só dicas | ADLX/IGCL não integrados | F28 (precisa do hardware) |
| **Notebook gamer (dGPU)** | 🔴 fraco | `power-plan` e `power-throttling-off` exigem `desktop`; perfil sem ajustes; sem MUX/Optimus; `nic-power` sem trava de bateria | **F27** |
| **Notebook só com iGPU** (Iris Xe, Radeon 680M/780M) | 🔴 fraco | Classificação de GPU integrada só pelo nome; sem dica de RAM dual channel/UMA para iGPU | **F27/F28** |
| Windows 11 Home | ✅ | `not-home` já trata o adiar updates | — |
| **Windows 10 22H2** | 🔴 bloqueado | `Program.cs` sai se o build < 22000 | F29 (modo compatível) |
| **ARM64 (Snapdragon X)** | 🔴 não testado | Publicado só `win-x64`; PresentMon x64 | F29 |
| PC de empresa (domínio, Intune/MDM) | 🟡 risco | Políticas podem brigar com GPO | F29: detectar e ficar somente leitura |
| Antivírus de terceiros | 🟡 risco | Pode bloquear registro/serviços, ou acusar falso positivo | F29 + F31 |
| Caminho com acento/espaço/OneDrive | ✅ | Funciona (este repositório está em `Área de Trabalho` no OneDrive) | Manter nos testes do instalador |

### 5.2 Bugs e riscos reais encontrados nesta análise

1. **RAM com tempo limite no diagnóstico** (visto no seu PC): `Win32_PhysicalMemory` estourou o timeout e o
   diagnóstico seguiu sem EXPO e sem canais, mostrando a falha só numa linha cinza no fim. Esse é o problema que mais
   custa FPS no mercado. *Correção:* timeout maior, nova tentativa, leitura alternativa por SMBIOS
   (`GetSystemFirmwareTable('RSMB')`) e um aviso de destaque quando a checagem não puder rodar.
2. **MSI mode força `MSISupported=1` mesmo quando o driver gravou `0`** (`DeviceTweaks.cs:69`). Um `0` explícito no
   INF costuma ser o fabricante desligando MSI por um bug conhecido. Além disso, o ajuste está como `documented`.
   *Correção:* pular `0` explícito, lista de classes permitidas por fabricante e `experimental` para o que não for
   GPU/NVMe.
3. **Notebook sem otimização de energia:** os dois ajustes mais importantes para notebook são bloqueados nele. O
   plano usa o modelo Ultimate com `PCIe ASPM = 0` também em `dc`, o que gasta bateria.
4. **Camada App sem testes:** ~6.700 linhas de adaptadores (WMI, registro, NVAPI, powercfg) com 5 testes de fumaça.
5. **Nenhuma validação real:** F12 a F23 marcadas como prontas sem o portão V.
6. **28 ajustes já aplicados no PC de desenvolvimento:** a linha de base daqui não serve para medir ganho. Para medir,
   use uma VM ou um segundo PC (regra 7 do `AGENTS.md`).

---

## 6. Executável na raiz: instalar, compilar e rodar com um clique

### 6.1 Objetivo

No PC do cliente: `git clone …` (ou baixar o ZIP) → dois cliques em **`INSTALAR.cmd`** → o NOVAIS boost abre.
Sem instalar nada no sistema além do próprio app, sem exigir PowerShell 7 e sem conhecimento técnico.

> Por que `.cmd` e não `.exe`: um `.exe` na raiz teria que ser compilado antes (o problema do ovo e da galinha) e
> binário versionado no git é má prática. O `.cmd` abre com dois cliques em qualquer Windows e só chama o script.

### 6.2 Arquivos

```
INSTALAR.cmd                  ← na raiz, dois cliques
scripts/bootstrap.ps1         ← compatível com Windows PowerShell 5.1 (vem no Windows)
scripts/build.ps1             ← ganha -SkipTests e -Runtime (win-x64 | win-arm64)
```

`INSTALAR.cmd`:

```bat
@echo off
setlocal
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\bootstrap.ps1" %*
if errorlevel 1 pause
```

### 6.3 Fluxo do `bootstrap.ps1`

| Passo | O que faz | Falha → mensagem |
|---|---|---|
| 0 | `Unblock-File` nos scripts (ZIP baixado tem "Mark of the Web"), TLS 1.2 no PowerShell 5.1, log em `artifacts\install.log` | — |
| 1 | **Pré-checagem:** Windows 11 (ou 10 22H2 quando a F29 chegar), arquitetura (x64/ARM64), 3 GB livres, internet | Diz exatamente o que falta |
| 2 | **Atalho rápido:** se existir release assinado no GitHub Releases com a mesma versão do código, baixa o exe, confere SHA256 + Authenticode e pula a compilação | Cai para o passo 3 |
| 3 | **SDK do .NET:** usa o do sistema se for ≥ `global.json`; senão baixa o `dotnet-install.ps1` oficial (`https://dot.net/v1/dotnet-install.ps1`) e instala o SDK **local** em `.dotnet\` (sem admin, sem mexer no sistema) | Mostra o link de instalação manual |
| 4 | **Compilar:** `build.ps1 -SkipTests -Runtime <arq>` com o `dotnet` local (testes só com `-ComTestes`) | Mostra as últimas linhas do log |
| 5 | **Instalar:** copia `artifacts\publish` para `%LOCALAPPDATA%\Programs\NOVAIS boost`, cria atalhos no Menu Iniciar e na Área de Trabalho (abrindo pelo Windows Terminal quando existir) | — |
| 6 | **Rodar:** abre o `NOVAIS boost.exe` (o próprio app pede o UAC) ou `--diagnostico` com `-SoDiagnostico` | — |

Parâmetros: `-Atualizar` (`git pull` + recompilar), `-ComTestes`, `-SoDiagnostico`, `-Desinstalar` (chama `--desinstalar`
e remove a pasta e os atalhos). Idempotente: rodar de novo só recompila o que mudou.

**Pronto quando:** numa VM Windows 11 limpa (sem SDK, sem git, sem pwsh), baixar o ZIP → `INSTALAR.cmd` → o app abre
em menos de 5 min; rodar de novo leva menos de 1 min; o mesmo em caminho com acento e espaço; teste de CI que executa o
`bootstrap.ps1 -SoDiagnostico` no `windows-latest`.

---

## 7. Plano de ação e evolução (Parte 3: F24 a F32)

Regras da P2.0 continuam valendo (backup, dry-run, `detect/apply/revert` testado, fakes, 0 avisos, log de tudo).

| Fase | Nome | Duração | Métricas que sobem | Depende de |
|---|---|---|---|---|
| **F24** | Instalador universal + `--doctor` | 1–2 sem | Instalação 2,5 → 9 | — |
| **F25** | Correções críticas | 1 sem | Diagnóstico, Engenharia | — |
| **F26** | Portão V + laboratório de prova | 3 sem | Evidência 4 → 8, Validação 2 → 9, DPC, Leveza | F24 |
| **F27** | Notebook de primeira classe | 3 sem | Notebook 3 → 9 | F25 |
| **F28** | Cobertura universal de hardware | 3–4 sem | Desktop 6 → 9, GPU AMD/Intel 4 → 8,5, Anti-cheat | F25 (+ hardware) |
| **F29** | Windows 10, ARM64 e edições | 2–3 sem | Windows/arquitetura 4 → 8,5 | F24 |
| **F30** | Mais ganho real | 4 sem | FPS 5 → 9, 1% low, latência, jogos 4,5 → 9, rede, debloat | F26 |
| **F31** | Distribuição confiável | paralelo | Distribuição 3 → 9 | CNPJ/certificado |
| **F32** | Base coletiva ativa + inglês completo | 3 sem | Evidência → 9, Idioma 5 → 9 | F26, F31 |

**Total:** ~21 a 25 semanas para uma pessoa. Marcos: **v1.4** = F24 + F25 + F26 · **v1.5** = F27 + F28 + F29 ·
**v2.0** = F30 + F31 + F32.

### F24 — Instalador universal e autodiagnóstico (1–2 semanas)

| # | Tarefa | Pronto quando |
|---|---|---|
| 24.1 | `INSTALAR.cmd` + `scripts/bootstrap.ps1` (seção 6) | VM limpa → app aberto em < 5 min |
| 24.2 | `build.ps1`: `-SkipTests`, `-Runtime`, saída também em `dist\`, compatível com PowerShell 5.1 | Roda no `powershell.exe` do Windows |
| 24.3 | SDK local em `.dotnet\` (no `.gitignore`), respeitando o `global.json` | Nada instalado no sistema |
| 24.4 | `NOVAIS boost.exe --doctor`: versão do Windows, edição, arquitetura, admin, WMI respondendo, NVAPI/NVML/ADLX, PresentMon com SHA256 certo, espaço, antivírus de terceiros, domínio/MDM, otimizadores conflitantes | Relatório verde/amarelo/vermelho + `--json` |
| 24.5 | CI: job que roda o `bootstrap.ps1 -SoDiagnostico` | Verde no `windows-latest` |
| 24.6 | README: seção "Instalar em 1 minuto" | — |

### F25 — Correções críticas (1 semana)

| # | Tarefa | Onde |
|---|---|---|
| 25.1 | RAM: timeout maior + nova tentativa + leitura por SMBIOS (tipo 17) como reserva; regra nova "não foi possível checar EXPO" em destaque | `HardwareProbe.cs`, `Diagnostics.cs` |
| 25.2 | MSI mode: pular `MSISupported=0` explícito; só GPU/NVMe/rede como `documented`; USB/HDC `experimental` | `DeviceTweaks.cs` |
| 25.3 | Auditoria de notebook: todo ajuste dinâmico (`nic-power`, `nic-interrupt-moderation`, USB) declara `compat` para bateria | `DeviceTweaks.cs`, teste novo `LaptopNeverGetsBatteryHostileTweaks` |
| 25.4 | Testes da camada App: adaptadores com fakes de WMI/registro (meta: 60 testes) | `tests/NovaisBoost.App.Tests` |
| 25.5 | Saída `--json` em `--diagnostico`, `--simular` e `--reparar` (para o laboratório e para suporte) | `Program.cs` |

### F26 — Portão V e laboratório de prova (3 semanas)

O que transforma "acho que melhora" em "melhora X% com IC 95%".

| # | Tarefa | Detalhe |
|---|---|---|
| 26.1 | **Executar o portão V** de F12 a F23 | VM Windows 11 limpa + ao menos 2 PCs reais (seu desktop **depois de "Reverter tudo"** e um notebook) |
| 26.2 | **Matriz de laboratório** | Mínimo: desktop AMD + NVIDIA, desktop Intel + AMD/Intel GPU, notebook com dGPU, notebook só iGPU, PC fraco 8 GB |
| 26.3 | **Cenários repetíveis** | Benchmarks embutidos dos jogos (CS2 mapa de benchmark da comunidade, Fortnite replay, F1/SotTR/Cyberpunk benchmark) com roteiro fixo em `data/bench-scenarios.json` |
| 26.4 | **Promover para `measured`** | Cada grupo (energia, latência, serviços, debloat, GPU) com A/B de 5 rodadas em cada máquina; resultado publicado em `docs/RESULTADOS.md` |
| 26.5 | **Rebaixar o que não prova** | Ajuste que deu "Dentro do ruído" em todas as máquinas sai do nível (vira Custom) |
| 26.6 | **Medir o próprio app** | CPU do Guardian parado (meta < 0,1%), RAM (< 30 MB), tempo do diagnóstico (< 15 s), tamanho do exe |
| 26.7 | `scripts/vm-test.ps1` e `vm-damage.ps1` no ciclo de release | Diff de registro vazio após aplicar nível 3 e reverter |

### F27 — Notebook de primeira classe (3 semanas)

| # | Tarefa | Detalhe |
|---|---|---|
| 27.1 | **Plano de energia de notebook** | Baseado no **Equilibrado** (não no Ultimate), `ac` agressivo e `dc` econômico, ASPM ligado na bateria. Novo `compat`: `laptop-ac-only` |
| 27.2 | **Modo de energia do Windows** | Overlay "Melhor desempenho" na tomada (API de overlay do `powrprof`; **verificar** a estabilidade da API no 25H2) |
| 27.3 | **Guardian sabe tomada × bateria** | Ao tirar da tomada: volta a energia, EcoQoS mais agressivo e sem power throttling off. Ao ligar: perfil de jogo |
| 27.4 | **GPU híbrida/MUX** | Detectar Optimus/Advanced Optimus/MUX (adaptador que liga o painel interno: iGPU ou dGPU) e avisar "jogo rodando pela iGPU passa pela cópia de quadros: −10 a −20% de FPS" |
| 27.5 | **Modo do fabricante** | Detectar ASUS (Armoury Crate/G-Helper), Lenovo (Vantage/Legion), HP (Omen), Dell/Alienware, MSI e mostrar o modo atual quando houver leitura documentada; só recomenda, nunca grava sem API oficial |
| 27.6 | **Temperatura e throttling** | `% of Maximum Frequency` + `ACPI Thermal Zone` + NVML sob carga curta; alerta "notebook limitando por temperatura: base ventilada / limpeza" |
| 27.7 | **Bateria** | `powercfg /batteryreport` resumido (desgaste) no diagnóstico |
| 27.8 | **Notebook só com iGPU** | Regras para iGPU: RAM dual channel (dobra o FPS em iGPU), memória dedicada à iGPU (UMA) na BIOS, driver da Intel/AMD em vez do driver do fabricante antigo |
| 27.9 | Perfil "Notebook" com ajustes de verdade | Hoje tem 0 |

### F28 — Cobertura universal de hardware (3–4 semanas)

| # | Tarefa | Detalhe |
|---|---|---|
| 28.1 | **Topologia real da CPU** | `GetLogicalProcessorInformationEx`: CCDs pelo L3, P/E-cores pela `EfficiencyClass`, SMT; X3D pelo tamanho do L3 por CCD, não pelo nome |
| 28.2 | Perfis novos | Ryzen 1000–3000, Intel 6ª–11ª, mobile H/HX/U, APUs (8700G), Ryzen AI 300, Core Ultra 100/200V/200H, Snapdragon X |
| 28.3 | **Hardware desconhecido** | Caminho genérico: só nível 1 + diagnóstico, e um aviso "envie o `--doctor --json` para criarmos o perfil" |
| 28.4 | GPU por PCI ID, não pelo nome | `VEN_10DE`/`VEN_1002`/`VEN_8086` + device ID para integrada × dedicada (o nome falha em "Radeon 780M" e GPUs de notebook) |
| 28.5 | **ADLX real** (B6) e **IGCL somente leitura** (B7) | Precisa de Radeon e Arc físicas; sem elas, fica a dica |
| 28.6 | Anti-cheat por versão | Lista de jogos e anti-cheat atualizada (Javelin, Vanguard, Ricochet, mhyprot) com data de conferência |

### F29 — Windows 10, ARM64 e edições (2–3 semanas)

| # | Tarefa | Detalhe |
|---|---|---|
| 29.1 | **Windows 10 22H2** | Decisão de produto (fora do suporte desde 14/10/2025, mas ainda muito usado por jogadores). Proposta: diagnóstico, reparo e nível 1 com `compat.os: win10` por ajuste; Recall/Copilot/Widgets ignorados; aviso de fim de suporte |
| 29.2 | **ARM64** | `build.ps1 -Runtime win-arm64`; NVAPI/NVML desligados; PresentMon só se houver build ARM64 (**verificar**); perfis Snapdragon |
| 29.3 | **Domínio/MDM** | Detectar (`dsregcmd /status`, chaves de MDM) → só leitura, com explicação |
| 29.4 | **Antivírus de terceiros** | Detectar via `SecurityCenter2`; avisar sobre bloqueios e exclusões |
| 29.5 | Edições | Home/Pro/Education/LTSC/IoT: matriz de testes em VM |

### F30 — Mais ganho real (4 semanas)

| # | Tarefa | Ganho esperado |
|---|---|---|
| 30.1 | **Presets de jogo validados com arquivos reais** (CS2, Fortnite, R6, Apex) + Marvel Rivals, PUBG, Rocket League; COD `beta` por título; Valorant/LoL/OW2 como guia | O maior ganho por jogo |
| 30.2 | **Reflex/Anti-Lag no preset** quando o arquivo do jogo controla isso, + limite de FPS por monitor (`FrameCap.For`) em todos os presets | Latência −10 a −30 ms |
| 30.3 | **Cache de shader** | Limpar os caches DirectX/NVIDIA/AMD só depois de uma troca de driver (detectada) e nunca com o jogo aberto | Travadas após update |
| 30.4 | **Assistente de BIOS guiado** | Para cada achado (EXPO, ReBAR, iGPU, PBO), o caminho do menu por fabricante (ASUS/MSI/Gigabyte/ASRock) em `data/bios-paths.json` | O maior ganho "escondido" |
| 30.5 | **Assistente de driver** | Compara a versão com a última do fabricante (fonte oficial) e oferece o link + instalação limpa guiada (sem instalar sozinho) | Correções |
| 30.6 | **Modo 1 comando** | `--otimizar --confirmar`: diagnóstico → recomendado para este PC (só `measured`/`documented`) → backup → aplicar → relatório; `--jogo cs2` aplica o preset de um jogo | Uso real |
| 30.7 | **Wi-Fi** | Canal, banda (2,4 × 5/6 GHz), sinal, roteador com bufferbloat → recomendações | Jitter |
| 30.8 | **Debloat granular** | Mais itens de privacidade (no nível do O&O, só o que é documentado), lista revisável | Paridade |
| 30.9 | **Captura de click-to-photon** quando o jogo tem Reflex (já lido pelo PresentMon) no relatório padrão | Prova de latência |

### F31 — Distribuição confiável (em paralelo; depende de decisão de produto)

| # | Tarefa |
|---|---|
| 31.1 | **Assinatura**: Azure Trusted Signing (exige empresa com histórico ou elegibilidade de pessoa física, **verificar** para o Brasil) ou certificado OV |
| 31.2 | Envio de cada versão ao portal WDSI da Microsoft (falso positivo de antivírus) |
| 31.3 | **GitHub Releases** com `latest.json` (a atualização automática passa a funcionar) |
| 31.4 | **winget** (`winget install NOVAIS.boost`) e Scoop |
| 31.5 | O `INSTALAR.cmd` passa a preferir o release assinado (passo 2 da seção 6.3) |

### F32 — Base coletiva ativa e inglês completo (3 semanas)

| # | Tarefa |
|---|---|
| 32.1 | Publicar o Worker (`backend/`) e preencher `CommunityClient.DefaultEndpoint` |
| 32.2 | Painel público de evidências por classe de hardware (só agregados) |
| 32.3 | Extrair todos os textos (diagnóstico, ajustes, telas) para `data/i18n`; teste que falha com texto fixo em qualquer tela |
| 32.4 | Promoção automática `measured` com N ≥ 30 e IC > 0 já ligada a dados reais |

---

## 8. O que depende de você (não é código)

| Decisão ou recurso | Desbloqueia |
|---|---|
| Modelo de negócio e licença (grátis, freemium, open source) | F31, F32 (custos, LGPD) |
| Certificado de assinatura (CNPJ ou elegibilidade pessoal) | F31 e a atualização automática |
| Acesso a hardware: um notebook com dGPU, um com iGPU, uma Radeon, uma Arc | F26, F27, F28 |
| Suportar ou não o Windows 10 | F29.1 |
| Uma VM Windows 11 limpa (Hyper-V/Windows Sandbox) | F24, F26 |

## 9. Próximos 3 passos recomendados

1. **F24 + F25** (2–3 semanas): instalador na raiz, `--doctor`, correção da RAM e do MSI. É o que permite rodar em
   outros PCs sem você do lado e coletar dados com segurança.
2. **F26**: rodar o portão V e o laboratório numa VM + seu PC (depois de "Reverter tudo") + um notebook. É o que
   transforma as notas 2–4 de evidência e validação em 8–9.
3. **F27**: notebook, porque é onde está o maior ganho real ainda não entregue e a maior lacuna de cobertura.
