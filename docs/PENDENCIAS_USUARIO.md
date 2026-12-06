# Pendências do usuário

Esta lista contém somente ações que dependem de acesso, decisão ou validação fora do código. Nenhuma delas impede a trilha de implementação; o estado é refletido na P4.2, na P5.2 e em `docs/PROGRESSO.md`.

| Prioridade | ID | O que fazer | Tempo estimado | Comando/ação exata | Destrava |
|---:|---|---|---|---|---|
| 1 | P-03 | Disponibilizar notebook dGPU, notebook iGPU, Radeon RX 6000+, Intel Arc e PC de 8 GB | 1–3 dias | Em cada máquina, executar `NOVAIS boost.exe --laboratorio --json` e guardar em `lab/<maquina>/<data>/`. Na Radeon e na Arc, executar também `NOVAIS boost.exe --monitor --segundos 60 --csv sensores.csv`. Para F45.5, em notebook desconectado da tomada e com jogo catalogado aberto, executar `NOVAIS boost.exe --monitor --segundos 60 --csv lab/<maquina>/<data>/energia-bateria.csv`; depois repetir na tomada, sem jogo, e com potência indisponível. Completar um A/B com a mesma cena em bateria e conferir EN-01 antes/depois; comparar taxa com fonte do fabricante. Para F43, conferir `--metricas --json`, capturar PresentMon e testar `display.refresh_max` com backup e rollback. Para F44.2, gravar `--monitor --segundos 60 --csv lab/pc-nvidia/2026-12-05/shader-cache.csv`; em VM descartável com snapshot, abrir `--reparar`, revisar os caminhos listados, aplicar o cache, conferir a pasta de backup e reverter; comparar os arquivos restaurados. Para F44.3, comparar as janelas de 30 dias em `--diagnostico --json` com os logs do Visualizador de Eventos e validar evento 1002 (hang) em fixtures exportadas sem gerar falhas no PC. Para F44.4, registrar `--metricas --json` e `--monitor`, comparar MSISupported/CPMinCores/EcoQoS com fontes locais e conferir SY-28 durante jogo sem tratar coocorrência como causa. Para F44.5, numa VM descartável, usar apenas crash histórico posterior a um snapshot e conferir a simulação, cancelamento e reversão confirmada. Para F46.1, com OBS usando encoder em gravação local (sem transmitir para plataforma), executar `NOVAIS boost.exe --monitor --segundos 60 --csv lab/<maquina>/<data>/encoder.csv`; comparar ST-01 com engines VideoEncode do Windows enquanto OBS grava e parado; registrar fonte/driver e indisponibilidade sem classificar uso 3D como uso do encoder. Para F46.2, configurar a senha no terminal com `NOVAIS boost.exe --obs-configurar` e conferir que nada aparece durante a digitação; iniciar gravação local OBS (sem live) e executar `NOVAIS boost.exe --monitor --obs --segundos 60 --csv lab/<maquina>/<data>/obs.csv`; comparar os dois contadores ST-02 com as estatísticas do OBS e não classificar `output-aggregate` como perda de rede. Seguir Portões V F28/F43/F44/F45/F46. | Validação F36/F27/F28/F43/F44/F45/F46; confirmar caminhos e budgets P-01 |
| 2 | P-01 | Disponibilizar uma VM Windows 11 limpa com Hyper-V e Windows Sandbox | 1–2 h | Executar `scripts/vm-smoke.ps1` e `scripts/vm-test.ps1` na VM, sem `-WhatIf`. Para F43, medir o processo Guardian sem jogos abertos e a abertura do menu; registrar private bytes e tempo em `lab/vm/<data>/`. | Portão V de todas as fases, F26, budgets do Guardian/menu |
| 3 | P-02 | Limpar o PC de laboratório pelo Modo Reparar e remover restos do SilvaBoostFps | 30–60 min | Abrir `NOVAIS boost.exe --reparar`, revisar e confirmar `Reverter tudo` | Linha de base F26 |
| 4 | P-09 | Disponibilizar contas de teste aceitas pelo fornecedor para a matriz de jogos/anti-cheat | 1–2 h | Conferir `data/anticheat.json`, rodar `NOVAIS boost.exe --simular --extremo --json` e registrar o resultado do jogo conforme o Portão V da F28. | F26.11 e F28.10 |
| 5 | P-08 | Decidir suporte a Windows 10 22H2 | 15 min | Registrar “suportar” ou “não suportar” em `docs/DECISOES.md`. Hoje o Windows 10 roda só os modos de leitura; “suportar” libera o nível 1 com os ajustes `win10` de `compat.os` | Fechamento da F29 (A17) |
| 6 | P-04 | Decidir modelo de negócio e licença | 30 min | Registrar a decisão em `docs/DECISOES.md` | Termos e F31/F32 |
| 7 | P-05 | Obter certificado de assinatura elegível | 1–5 dias | Configurar o segredo de assinatura somente na CI, nunca no repositório | Assinatura real e F31 |
| 8 | P-06 / P-11 | Definir hospedagem de releases, domínio e e-mail de suporte | 1–2 h | Preencher as URLs em `latest.json`, manifestos e `docs/PRIVACIDADE.md` | Publicação F31 |
| 9 | P-07 | Criar conta Cloudflare Worker + D1 | 1–2 h | Rodar os testes locais de `backend/` e configurar segredos na CI | Deploy da base coletiva F32 |
| 10 | P-10 | Revisar o inglês por profissional/nativo | 2–4 h | Revisar `data/i18n/en-US.json` e `docs/MANUAL.en.md` | Nota 9,5 de idioma F32 |

Complemento P-03 para F46.3: com o jogo catalogado aberto, executar `NOVAIS boost.exe --obs-custo cs2 --rodadas 3`, confirmando as mudanças de estado pedidas. Alternar somente OBS parado e gravação local; não iniciar transmissão. Guardar `reports/obs-cost-*.json` e comparar as três rodadas, as estatísticas e o IC 95% com OBS e PresentMon. Repetir por GPU/encoder disponível. O comando aceita IDs catalogados e de 3 a 5 rodadas.

Complemento P-03 para F46.4: com OBS e jogo autorizado ativos na bancada, executar `NOVAIS boost.exe --monitor --obs --segundos 60 --csv lab/<maquina>/<data>/streaming.csv`. Conferir ST-01, contadores cumulativos e `GetStreamStatus`; o alerta de rede exige saída de transmissão ativa, congestionamento ≥5% e aumento de quadros descartados. Não use gravação local para validar congestionamento da saída de rede. O mapeamento GPU/PID e a prioridade são somente leituras.

## Ordem pelo que mais destrava

A ordem acima vem de `docs/AUDITORIA.md` (seção "O que mais destrava"): P-03 destrava 16 critérios em 12 áreas, P-01 destrava 11 em 9, P-05 e P-09 destravam 4 cada, e P-06, P-07, P-08 e P-10 destravam 1 cada. P-01 é o menor esforço e já abre o Portão V de todas as fases; faça P-01 e P-03 primeiro.

## Estado atual

Em 05/12/2026, P-01 a P-11 continuam pendentes. O código, fixtures, fakes, scripts `-WhatIf` e documentação que não dependem desses recursos devem continuar avançando. Não criar contas, aceitar termos, comprar recursos, publicar ou fazer deploy em nome do usuário.

## Permissão do GitHub Actions para F41.6

O token do workflow atualizou `automation/mutation-evidence`. O GitHub recusou a criação do PR. A opção
**Allow GitHub Actions to create and approve pull requests** fica em **Settings → Actions → General → Workflow permissions**
e vale para os workflows do repositório que tenham a permissão de PR. Após autorização, `gh workflow run mutation.yml
--ref parte5-f41` verifica a abertura automática. [Configurações do repositório](https://github.com/Victor-Novais/novais-boost/settings/actions) · [Execução que publicou a evidência](https://github.com/Victor-Novais/novais-boost/actions/runs/47508965219).
