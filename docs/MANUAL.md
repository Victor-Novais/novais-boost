# Manual do NOVAIS boost

Este manual descreve a instalação, cada tela, cada comando, as perguntas frequentes e a solução de problemas. Para a versão em inglês, veja [MANUAL.en.md](MANUAL.en.md).

Regra de ouro do app: **nada muda no seu Windows sem backup antes, sem mostrar o que vai mudar e sem você confirmar.** Tudo o que é aplicado pode ser desfeito.

## 1. Instalação

1. Baixe o `NOVAIS boost.exe` (terminal) e, se quiser a janela, o `NOVAIS boost GUI.exe` na página de lançamentos. Os dois são arquivos únicos, sem instalador e sem dependências.
2. Confira o SHA256 publicado ao lado do download (`Get-FileHash "NOVAIS boost.exe"` no PowerShell) antes de executar.
3. Execute. O menu e as tarefas pedem administrador (UAC); os modos somente leitura (`--diagnostico`, `--doctor`, `--metricas`, `--explicar`…) rodam sem ele.
4. Requisitos: Windows 11 (o Windows 10 só tem os modos somente leitura), 64 bits.

Para remover: `NOVAIS boost.exe --desinstalar` desfaz todos os ajustes e apaga tarefas agendadas, perfis e o plano de energia do app; depois apague o arquivo.

## 2. Primeiro uso guiado

Na primeira abertura o app mostra o **termo de uso** e depois o **assistente**, que leva do diagnóstico até a prova do resultado com **no máximo 3 decisões**:

| Passo | Quem decide |
|---|---|
| Aceitar o termo de uso | você |
| Diagnóstico do seu PC | automático |
| Plano recomendado (nível seguro, vale para qualquer PC) | automático |
| Revisar o que vai mudar, item por item | automático (a lista aparece na tela) |
| Aplicar com ponto de restauração e backup | você |
| Provar com um teste antes × depois | você |

Para repetir o assistente: `NOVAIS boost.exe --assistente`. Na janela gráfica, o botão **Começar guiado** faz diagnóstico, plano e revisão sozinho; você só clica em Aplicar e depois em Provar.

## 3. As telas do menu

| # | Tela | O que faz |
|---|---|---|
| 1 | Diagnóstico completo | Lê hardware, log de eventos e sensores e dá uma nota de 0 a 100. Cada problema vem com o que fazer. |
| 2 | Otimização Universal | Níveis 1 (Seguro), 2 (Competitivo) e 3 (Extremo), ou ajustes individuais. Sempre mostra a simulação antes. |
| 3 | Perfil do meu Hardware | Recomendações e checklist de BIOS para a sua CPU, GPU, RAM e placa-mãe. |
| 4 | Jogos & Streaming | Detecta jogos, aplica o preset competitivo e mostra o guia de cada jogo. |
| 5 | Process Guardian | Prioridades automáticas durante o jogo, processos inúteis, programas na inicialização. |
| 6 | Cronogramas | Tarefas automáticas: reaplicar ajustes, limpeza semanal, SSD, saúde mensal, aviso de driver, teste de rede. |
| 7 | Benchmark | Provar ajustes (A/B com estatística e relatório HTML), latência de DPC/ISR, FPS e 1% low com PresentMon, teste de polling do mouse. |
| 8 | Reverter / Backups | Desfaz tudo o que foi aplicado ou volta a um backup específico. |
| 9 | Rede & Latência | Ping, jitter, perda, bufferbloat, rota até o servidor do jogo, Wi-Fi, DNS mais rápido. |
| 10 | Modo Reparar | Acha e desfaz o que outros otimizadores deixaram alterado. |
| 11 | Configurações | Opções do `settings.json`: Guardian, limpeza, atualizações, relatório de erros, idioma, nome escolhido para o PC, base anônima, consentimento e pedido de exclusão beta. |

**Níveis.** 1 é seguro para qualquer PC. 2 acrescenta ajustes para quem joga competitivo. 3 inclui itens que reduzem a segurança do Windows (como a Integridade de memória); só use em PC dedicado a jogos. Ajustes marcados como *experimentais* nunca entram nos níveis.

**Evidência.** Cada ajuste mostra de onde vem a recomendação: *documentada* (fonte oficial), *medida* (teste A/B neste PC ou na base anônima) ou *experimental*. Use `--explicar <id>` para ver os detalhes.

## 4. A janela gráfica

A janela tem o fluxo de 1 clique (Começar guiado, Diagnosticar, Recomendado, Revisar, Aplicar, Provar, Reverter tudo) e uma fileira com as demais telas. Diagnóstico, Perfil do hardware, Modo Reparar, Métricas, Entrada e Explicar aparecem dentro da janela. As telas que exigem um teste em andamento ou respostas digitadas (Jogos, Guardian, Cronogramas, Benchmark, Backups, Rede, Configurações) abrem no aplicativo de terminal com um clique. Sem administrador a janela só diagnostica e simula.

Navegação por teclado: `Tab` e `Shift+Tab` percorrem os botões e `Enter` ou `Espaço` ativam. Os botões e cartões têm nome para leitores de tela.

## 5. Comandos

Todos os comandos abaixo rodam no terminal: `NOVAIS boost.exe <comando>`. `--ajuda` lista todos.

| Comando | O que faz |
|---|---|
| (nenhum) | Abre o menu (pede administrador). |
| `--assistente` | Repete o assistente do primeiro uso. |
| `--beta-convite <arquivo.json>` | Importa `server` (URL HTTPS base) e `code` do convite; o envio continua desligado até você permitir. |
| `--beta-status [--testar]` | Mostra consentimento, instalação e fila sem rede; `--testar` consulta apenas `GET /health`. |
| `--diagnostico [--json]` | Diagnóstico somente leitura. |
| `--doctor [--json]` | Verifica a instalação e o ambiente. |
| `--metricas [--json]` | Lista as 162 métricas, o estado de cada uma e a cobertura. |
| `--monitor [--segundos N] [--csv arquivo.csv] [--obs]` | Painel ao vivo; cache de shaders relido a cada minuto. Com jogo catalogado ativo, mostra FPS/W somente com descarga medida na bateria. `--obs` conecta em modo de leitura ao OBS local, somente após opt-in; mostra regras de encoder e congestionamento com amostras suficientes. |
| `--obs-configurar` | Protege a senha local do obs-websocket com DPAPI CurrentUser, sem exibir a digitação. Enter vazio remove a senha. |
| `--obs-custo <game-id> [--rodadas N]` | Compara o jogo com OBS parado e gravando local, alterna 3 a 5 rodadas e salva relatório com IC 95%; não transmite para plataforma. |
| `--entrada [--json]` | Polling de mouse e teclado, controladores USB compartilhados, aceleração do mouse. |
| `--explicar [id] [--json]` | Explica um ajuste, reparo, métrica ou guia. `display.vrr` mostra fontes oficiais para G-SYNC, FreeSync e Adaptive Sync. Sem id, lista todos. |
| `--analisar-csv arquivo.csv [--json]` | FPS, lows, pacing e latência de um CSV do PresentMon. |
| `--laboratorio <cenario> --grupo <id> [--rodadas N]` | Plano A/B repetível; só leitura. |
| `--simular [--extremo] [--json]` | Mostra o que a otimização mudaria, sem alterar nada. |
| `--otimizar [--confirmar]` | Diagnostica e simula; `--confirmar` aplica com backup. |
| `--jogo <id> [--confirmar] [--vrr]` | Guia e preset de um jogo. |
| `--reparar [--json]` | Procura alterações de outros otimizadores, sem alterar nada. |
| `--guardian` | Roda o Process Guardian (usado pela tarefa de logon). |
| `--tarefa <id>` | Executa uma tarefa agendada (reaplicar, limpeza, ssd, saude, drivers, rede, protecao-boot, protecao-logon). |
| `--aplicar <1\|2\|3> --confirmar` | Aplica um nível sem perguntas (testes em VM; sempre com backup). |
| `--reverter-tudo --confirmar` | Desfaz tudo sem perguntas. |
| `--desinstalar` | Desfaz tudo e remove tarefas, perfis e o plano de energia do app. |
| `--voltar-versao` | Volta à versão anterior à última atualização. |
| `--versao` | Mostra a versão. |

`--json` escreve um único documento JSON no stdout e vale para os modos somente leitura. Um id desconhecido em `--explicar` termina com código 2 e sugere ids parecidos.

## 6. Como o app protege o seu PC

- **Dry-run por padrão:** você vê o que mudaria antes de qualquer alteração.
- **Backup antes de aplicar:** ponto de restauração do Windows mais uma exportação do valor anterior de cada item.
- **Reversão:** todo ajuste tem como voltar. Menu Backups, ou `--reverter-tudo --confirmar`.
- **Log:** toda ação é gravada em `%ProgramData%\NOVAIS boost\logs`.
- **Nunca faz:** desligar Secure Boot, TPM, assinatura de drivers ou o Defender; limpar o registro; desligar o arquivo de paginação; overclock automático; mexer em anti-cheat (Vanguard, FACEIT, EAC, BattlEye, Ricochet).

## 7. Perguntas frequentes

**O app aumenta o FPS?** Depende do PC. O app só afirma um ganho depois de medir (teste A/B no menu Benchmark) e mostra o resultado com estatística. Ajustes sem medição aparecem como *documentados*.

**Posso usar com anti-cheat?** Sim. O app não injeta código nem instala drivers. Ajustes que podem conflitar com um anti-cheat avisam isso na revisão.

**O que a base anônima envia?** Só se você ativar: modelo de CPU/GPU, RAM, build do Windows, ajustes testados e o resultado relativo. Nunca nome, e-mail, IP, nome do PC ou lista de programas. Detalhes em [PRIVACIDADE.md](PRIVACIDADE.md).

**Como sei de onde vem um ajuste ou guia?** `NOVAIS boost.exe --explicar <id>` mostra a fonte oficial, o risco, o que altera e como desfazer. `--explicar display.vrr` só orienta; não configura nem detecta o estado do VRR no jogo.

**Por que o Windows 10 só mostra relatórios?** Os ajustes foram validados para o Windows 11. No Windows 10 ficam disponíveis o diagnóstico, o `--doctor`, as métricas e os demais modos somente leitura.

**Como compartilho meu resultado?** Na prova antes × depois o app gera um relatório HTML com cartão-resumo; você pode enviar o arquivo.

## 8. Solução de problemas

| Sintoma | O que fazer |
|---|---|
| O menu não abre ou fecha sozinho | Execute `--doctor` e veja as linhas amarelas e vermelhas. Confira o log em `%ProgramData%\NOVAIS boost\logs`. |
| "Use o terminal interativo" | O termo de uso precisa ser aceito em um terminal com teclado; os modos somente leitura funcionam sem isso. |
| Um ajuste falhou | Veja a mensagem na tela e o log. Os demais ajustes do lote continuam e o backup cobre o que foi feito. |
| Quero voltar ao estado de antes | Menu 8 (Backups) ou `--reverter-tudo --confirmar`. Em último caso, use o ponto de restauração criado antes da aplicação. |
| Outro otimizador mexeu em algo | Menu 10 ou `--reparar`: lista só valores diferentes do padrão do Windows. |
| Faltam métricas de FPS | Instale/baixe o PresentMon pelo menu Benchmark; o app confere o SHA256. |
| Antivírus bloqueou o exe | Confira o SHA256 do download. O app não é assinado por certificado comercial nesta versão: veja [PENDENCIAS_USUARIO.md](PENDENCIAS_USUARIO.md). |
| Wi-Fi mostra "indisponível" | O PC não tem placa Wi-Fi ou ela está desligada; a rota e o ping continuam funcionando. |

Para relatar um problema, anexe o log do dia e o resultado de `--doctor --json`.
