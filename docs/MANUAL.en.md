# NOVAIS boost manual

This manual covers installation, every screen, every command, the FAQ and troubleshooting. The Portuguese version is [MANUAL.md](MANUAL.md). Command-line flags keep their Portuguese names in both languages (for example `--diagnostico`); the screens follow the language set in Settings.

The app's golden rule: **nothing changes on your Windows without a backup first, without showing what will change and without your confirmation.** Everything that is applied can be undone.

## 1. Installation

1. Download `NOVAIS boost.exe` (terminal) and, if you want the window, `NOVAIS boost GUI.exe` from the releases page. Both are single files with no installer and no dependencies.
2. Check the SHA256 published next to the download (`Get-FileHash "NOVAIS boost.exe"` in PowerShell) before running it.
3. Run it. The menu and the tasks ask for administrator rights (UAC); the read-only modes (`--diagnostico`, `--doctor`, `--metricas`, `--explicar`…) run without them.
4. Requirements: Windows 11 (Windows 10 only gets the read-only modes), 64-bit.

To remove it: `NOVAIS boost.exe --desinstalar` undoes every tweak and deletes the app's scheduled tasks, profiles and power plan; then delete the file.

## 2. Guided first run

On first launch the app shows the **terms of use** and then the **assistant**, which takes you from the diagnosis to proof of the result with **at most 3 decisions**:

| Step | Who decides |
|---|---|
| Accept the terms of use | you |
| Diagnosis of your PC | automatic |
| Recommended plan (safe level, fits any PC) | automatic |
| Review what will change, item by item | automatic (the list is shown on screen) |
| Apply with a restore point and backup | you |
| Prove it with a before × after test | you |

To repeat the assistant: `NOVAIS boost.exe --assistente`. In the window, the **Start guided** button runs diagnosis, plan and review by itself; you only click Apply and then Prove.

## 3. The menu screens

| # | Screen | What it does |
|---|---|---|
| 1 | Full diagnostic | Reads hardware, event log and sensors and gives a 0–100 score. Every problem comes with what to do. |
| 2 | Universal optimization | Levels 1 (Safe), 2 (Competitive) and 3 (Extreme), or individual tweaks. Always shows the simulation first. |
| 3 | My hardware profile | Recommendations and a BIOS checklist for your CPU, GPU, RAM and motherboard. |
| 4 | Games & streaming | Detects games, applies the competitive preset and shows each game's guide. |
| 5 | Process Guardian | Automatic priorities while gaming, useless processes, startup programs. |
| 6 | Schedules | Automatic tasks: reapply tweaks, weekly cleanup, SSD, monthly health, driver notice, network test. |
| 7 | Benchmark | Prove tweaks (A/B with statistics and HTML report), DPC/ISR latency, FPS and 1% low with PresentMon, mouse polling test. |
| 8 | Revert / Backups | Undoes everything that was applied, or goes back to one specific backup. |
| 9 | Network & latency | Ping, jitter, loss, bufferbloat, route to the game server, Wi-Fi, faster DNS. |
| 10 | Repair mode | Finds and undoes what other optimizers left changed. |
| 11 | Settings | `settings.json` options: Guardian, cleanup, updates, error reports, language, chosen PC name, anonymous database, beta consent and deletion requests. |

**Levels.** 1 is safe for any PC. 2 adds tweaks for competitive play. 3 includes items that lower Windows security (such as Memory integrity); use it only on a PC dedicated to gaming. Tweaks marked *experimental* never enter the levels.

**Evidence.** Each tweak shows where the recommendation comes from: *documented* (official source), *measured* (A/B test on this PC or in the anonymous database) or *experimental*. Use `--explicar <id>` for the details.

## 4. The graphical window

The window has the one-click flow (Start guided, Diagnose, Recommended, Review, Apply, Prove, Revert all) and a row with the other screens. Diagnostic, Hardware profile, Repair mode, Metrics, Input and Explain appear inside the window. Screens that need a running test or typed answers (Games, Guardian, Schedules, Benchmark, Backups, Network, Settings) open in the terminal app with one click. Without administrator rights the window only diagnoses and simulates.

Keyboard navigation: `Tab` and `Shift+Tab` move between buttons, `Enter` or `Space` activates them. Buttons and cards have names for screen readers.

## 5. Commands

All commands run in the terminal: `NOVAIS boost.exe <command>`. `--ajuda` lists them all.

| Command | What it does |
|---|---|
| (none) | Opens the menu (asks for administrator). |
| `--assistente` | Repeats the first-run assistant. |
| `--beta-convite <arquivo.json>` | Imports `server` (HTTPS base URL) and `code` from the invitation; sending stays off until you allow it. |
| `--beta-status [--testar]` | Shows consent, installation and queue without network use; `--testar` checks only `GET /health`. |
| `--diagnostico [--json]` | Read-only diagnostic. |
| `--doctor [--json]` | Checks the installation and the environment. |
| `--metricas [--json]` | Lists the 162 metrics, the state of each and the coverage. |
| `--monitor [--segundos N] [--csv file.csv] [--obs]` | Live panel; shader-cache size and age are refreshed once per minute. With a catalogued game active, FPS/W appears only with measured battery discharge. `--obs` connects read-only to local OBS after explicit opt-in; encoder and output-congestion rules need enough samples. |
| `--obs-configurar` | Protects the local obs-websocket password with DPAPI CurrentUser without echoing it. Empty Enter removes the password. |
| `--obs-custo <game-id> [--rodadas N]` | Compares the game with OBS stopped and recording locally; alternates 3 to 5 rounds and saves a report with a 95% CI; does not stream to a platform. |
| `--entrada [--json]` | Mouse and keyboard polling, shared USB controllers, mouse acceleration. |
| `--explicar [id] [--json]` | Explains a tweak, repair or metric. Without an id, lists them all. |
| `--analisar-csv file.csv [--json]` | FPS, lows, pacing and latency from a PresentMon CSV. |
| `--laboratorio <scenario> --grupo <id> [--rodadas N]` | Repeatable A/B plan; read-only. |
| `--simular [--extremo] [--json]` | Shows what the optimization would change, without changing anything. |
| `--otimizar [--confirmar]` | Diagnoses and simulates; `--confirmar` applies with a backup. |
| `--jogo <id> [--confirmar] [--vrr]` | Guide and preset for one game. |
| `--reparar [--json]` | Looks for changes made by other optimizers, changing nothing. |
| `--guardian` | Runs the Process Guardian (used by the logon task). |
| `--tarefa <id>` | Runs a scheduled task (reaplicar, limpeza, ssd, saude, drivers, rede, protecao-boot, protecao-logon). |
| `--aplicar <1\|2\|3> --confirmar` | Applies a level without questions (VM tests; always with a backup). |
| `--reverter-tudo --confirmar` | Undoes everything without questions. |
| `--desinstalar` | Undoes everything and removes the app's tasks, profiles and power plan. |
| `--voltar-versao` | Goes back to the version before the last update. |
| `--versao` | Shows the version. |

`--json` writes a single JSON document to stdout and applies to the read-only modes. An unknown id in `--explicar` exits with code 2 and suggests similar ids.

## 6. How the app protects your PC

- **Dry-run by default:** you see what would change before anything is touched.
- **Backup before applying:** a Windows restore point plus an export of each item's previous value.
- **Undo:** every tweak has a way back. Backups menu, or `--reverter-tudo --confirmar`.
- **Log:** every action is written to `%ProgramData%\NOVAIS boost\logs`.
- **Never does:** turn off Secure Boot, TPM, driver signing or Defender; clean the registry; turn off the paging file; automatic overclocking; touch anti-cheat (Vanguard, FACEIT, EAC, BattlEye, Ricochet).

## 7. FAQ

**Will it raise my FPS?** It depends on the PC. The app only claims a gain after measuring (A/B test in the Benchmark menu) and shows the result with statistics. Tweaks without measurement appear as *documented*.

**Can I use it with anti-cheat?** Yes. The app injects no code and installs no drivers. Tweaks that may conflict with an anti-cheat warn you during review.

**What does the anonymous database send?** Only if you turn it on: CPU/GPU model, RAM, Windows build, tested tweaks and the relative result. Never name, e-mail, IP, PC name or program list. Details in [PRIVACIDADE.md](PRIVACIDADE.md).

**How do I know where a tweak comes from?** `NOVAIS boost.exe --explicar <id>` shows what it does, the official source, the risk, whether it needs a restart, what it changes and how to undo it.

**Why does Windows 10 only show reports?** The tweaks were validated for Windows 11. On Windows 10 the diagnostic, `--doctor`, metrics and the other read-only modes are available.

**How do I share my result?** After the before × after proof the app builds an HTML report with a summary card; you can send the file.

## 8. Troubleshooting

| Symptom | What to do |
|---|---|
| The menu does not open or closes by itself | Run `--doctor` and look at the yellow and red lines. Check the log in `%ProgramData%\NOVAIS boost\logs`. |
| "Use the interactive terminal" | The terms of use must be accepted in a terminal with a keyboard; read-only modes work without that. |
| A tweak failed | Read the message on screen and the log. The other tweaks of the batch continue and the backup covers what was done. |
| I want to go back to how it was | Menu 8 (Backups) or `--reverter-tudo --confirmar`. As a last resort, use the restore point created before applying. |
| Another optimizer changed something | Menu 10 or `--reparar`: it lists only values that differ from the Windows default. |
| FPS metrics are missing | Download PresentMon from the Benchmark menu; the app checks its SHA256. |
| Antivirus blocked the exe | Check the download's SHA256. The app is not signed with a commercial certificate in this version: see [PENDENCIAS_USUARIO.md](PENDENCIAS_USUARIO.md). |
| Wi-Fi shows "unavailable" | The PC has no Wi-Fi adapter or it is off; route and ping keep working. |

To report a problem, attach the day's log and the output of `--doctor --json`.
