# Pendências do usuário

Esta lista contém somente ações que dependem de acesso, decisão ou validação fora do código. Nenhuma delas impede a trilha de implementação; o estado é refletido na P4.2, na P5.2 e em `docs/PROGRESSO.md`.

| Prioridade | ID | O que fazer | Tempo estimado | Comando/ação exata | Destrava |
|---:|---|---|---|---|---|
| 1 | P-03 | Disponibilizar máquinas representativas: notebook dGPU/iGPU, Radeon RX 6000+, Intel Arc e PC de 8 GB; comparar fonte e resultados locais. | 1–3 dias | `pwsh .\scripts\kit-lab.ps1 -ExePath '.\artifacts\publish\NOVAIS boost.exe' -MachineId <slug> -ScenarioIds cs2-demo -IUnderstandThisIsALab`; depois de revisar N/IC/rodadas, `pwsh .\scripts\lab-ingest.ps1 -ValidateOnly`. Para OBS local (sem live): `& '.\artifacts\publish\NOVAIS boost.exe' --monitor --obs --segundos 60 --csv lab/<slug>/<data>/obs.csv`. | 18 critérios / 13 áreas: A01, A02, A04–A09, A15–A17, A23, A26; validação F36/F27/F28/F43–F47. |
| 2 | P-01 | Disponibilizar VM Windows 11 limpa, descartável, com snapshot antes de qualquer teste. | 1–2 h | Prévia segura: `pwsh .\scripts\kit-vm.ps1 -WhatIf -VmFingerprintForTest 'Microsoft Corporation Virtual Machine' -IUnderstandThisIsAVm -SnapshotConfirmed`. Na VM: `pwsh .\scripts\kit-vm.ps1 -ExePath '.\artifacts\publish\NOVAIS boost.exe' -IUnderstandThisIsAVm -SnapshotConfirmed`. Depois revisar `lab/vm/<data>/resultado.json` e executar `pwsh .\scripts\lab-ingest.ps1 -ValidateOnly`. | 11 critérios / 9 áreas: A04, A10, A11, A13, A17, A19, A22–A24; portão V e budgets do Guardian/menu. |
| 3 | P-09 | Disponibilizar uma conta Windows/jogo dedicada e autorizada, nunca a conta principal. | 1–2 h | `pwsh .\scripts\kit-jogos.ps1 -ExePath '.\artifacts\publish\NOVAIS boost.exe' -TestAccountName <conta-de-teste> -IUnderstandThisIsATestAccount -GameIds cs2`; revisar resultado/reversão byte a byte e então usar `pwsh .\scripts\lab-ingest.ps1 -ValidateOnly`. | 4 critérios / 4 áreas: A01, A03, A12, A18; matriz autorizada de jogos/anti-cheat. |
| 4 | P-05 | Obter certificado de assinatura de código elegível e guardar a chave privada fora do repositório. | 1–5 dias | Após a decisão do responsável, cadastrar `SIGNING_PFX_BASE64` e `SIGNING_PFX_PASSWORD` somente em GitHub Actions Secrets; seguir `docs/RELEASE_3.0.md`. Não criar tag enquanto P-04/P-05/P-06/P-11 estiverem pendentes. | 4 critérios / A19 e A20; assinatura e confiança da distribuição. |
| 5 | P-06 / P-11 | Definir hospedagem HTTPS, domínio e e-mail de suporte. | 1–2 h | O responsável preenche as URLs em `latest.json`, manifestos e `docs/PRIVACIDADE.md`, revisa host e política de suporte e valida os artefatos localmente; seguir `docs/RELEASE_3.0.md`. | 1 critério em A19 e URLs de distribuição/suporte. |
| 6 | P-07 | Provisionar Worker e D1 na conta Cloudflare aprovada e revisar retenção/privacidade. | 1–2 h | Primeiro, `Set-Location backend; npm ci; npm test; npx wrangler --version`. Após provisionamento pelo responsável, seguir `backend/DEPLOY.md` para configurar `database_id` e segredos na CI. | 1 critério em A08; base coletiva F32. |
| 7 | P-08 | Decidir se o produto dará suporte a Windows 10 22H2. | 15 min | Registrar “suportar” ou “não suportar” em `docs/DECISOES.md`. Até lá, Windows 10 permanece em modo de leitura; uma decisão favorável exige a matriz de VM antes de habilitar escrita. | 1 critério em A17 e fechamento F29. |
| 8 | P-10 | Revisar inglês por profissional/nativo. | 2–4 h | Revisar `data/i18n/en-US.json` e `docs/MANUAL.en.md`, registrar a revisão em `docs/REVISAO_EN.md`. | 1 critério em A25. |
| 9 | P-04 | Decidir modelo de negócio e licença. | 30 min | Registrar a decisão em `docs/DECISOES.md`; conferir a licença antes de qualquer draft. | Gate legal de release e termos F31/F32. |
| 10 | P-02 | Limpar a máquina de laboratório e remover restos do SilvaBoostFps pelo Modo Reparar. | 30–60 min | No laboratório, abrir `NOVAIS boost.exe --reparar`, revisar o inventário/backup e confirmar a reversão somente após conferir cada item. | Linha de base F26; nenhum item Axx atual. |
| 11 | P-12 | Implantar o receptor do beta na conta Google do desenvolvedor e autorizar Drive, Docs e Sheets. | 15 min | Em `beta/drive-receiver/README.md`, siga o roteiro para copiar `Code.gs` no Apps Script, definir `BETA_FOLDER_ID` nas propriedades do script se necessário, executar como você, permitir acesso de qualquer pessoa e concluir a autorização do Google. Não publique a URL em lugar público. | F55 em produção. |
| 12 | P-13 | Gerar o código do beta e enviar os convites aos testadores. | 10 min | Gere um código aleatório no gerenciador de senhas, cadastre o mesmo valor na propriedade `BETA_CODE` do Apps Script, coloque a URL implantada e o código somente no arquivo de convite local de cada testador e envie o convite aos participantes escolhidos. Nunca grave valores reais no repositório. | Envio consentido dos relatórios beta. |

Complemento P-03 para F46.3: com o jogo catalogado aberto, executar `NOVAIS boost.exe --obs-custo cs2 --rodadas 3`, confirmando as mudanças de estado pedidas. Alternar somente OBS parado e gravação local; não iniciar transmissão. Guardar `reports/obs-cost-*.json` e comparar as três rodadas, as estatísticas e o IC 95% com OBS e PresentMon. Repetir por GPU/encoder disponível. O comando aceita IDs catalogados e de 3 a 5 rodadas.

Complemento P-03 para F46.4: com OBS e jogo autorizado ativos na bancada, executar `NOVAIS boost.exe --monitor --obs --segundos 60 --csv lab/<maquina>/<data>/streaming.csv`. Conferir ST-01, contadores cumulativos e `GetStreamStatus`; o alerta de rede exige saída de transmissão ativa, congestionamento ≥5% e aumento de quadros descartados. Não use gravação local para validar congestionamento da saída de rede. O mapeamento GPU/PID e a prioridade são somente leituras.

## Ordem pelo que mais destrava

A F49 recalculou a auditoria a partir de `data/audit.json`: P-03 destrava 18 critérios em 13 áreas; P-01 destrava 11 em 9; P-05 e P-09 destravam 4 cada; P-06/P-11, P-07, P-08 e P-10 destravam 1 cada. A tabela prioriza esse impacto e usa os kits F48 para P-01/P-03/P-09. P-04 e P-02 permanecem no fim porque não correspondem a um critério atual da auditoria.

## Estado atual

Em 05/12/2026, P-01 a P-11 continuam pendentes e o workspace não contém `lab/` com evidência externa. Código, fixtures e testes estão prontos; rode `pwsh .\scripts\lab-ingest.ps1 -ValidateOnly` depois de trazer os resultados do kit. Não criar contas, aceitar termos, comprar recursos, publicar release ou fazer deploy em nome do usuário.
## Permissão do GitHub Actions para F41.6

O token do workflow atualizou `automation/mutation-evidence`. O GitHub recusou a criação do PR. A opção
**Allow GitHub Actions to create and approve pull requests** fica em **Settings → Actions → General → Workflow permissions**
e vale para os workflows do repositório que tenham a permissão de PR. Após autorização, `gh workflow run mutation.yml
--ref parte5-f41` verifica a abertura automática. [Configurações do repositório](https://github.com/Victor-Novais/novais-boost/settings/actions) · [Execução que publicou a evidência](https://github.com/Victor-Novais/novais-boost/actions/runs/47508965219).
