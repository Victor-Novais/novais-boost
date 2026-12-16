# NOVAIS boost — Plano de Ação da Parte 6: beta com relatório por PC

Versão 1 · 06/12/2026 · Ponto de partida: `main` com a Parte 5 e o PR #31 (fontes das métricas em pt-BR).

A Parte 5 deixou o produto completo em código, mas **nenhum ajuste foi aplicado e medido num PC real**. A Parte 6 abre um
beta com testadores e responde a duas perguntas com dados:

1. **O app consegue aplicar tudo o que promete?** Cada ajuste de cada nível precisa aplicar, ser lido de volta com o valor
   esperado e reverter sem sobra.
2. **Ele otimiza de verdade?** Cada PC roda o diagnóstico, aplica, roda o diagnóstico de novo e, quando possível, mede o ganho.

O meio é um **relatório completo por execução**, salvo no PC e, com consentimento, enviado para a pasta
**`NovaisBoost_beta`** no Google Drive do desenvolvedor. Lá fica **um documento por PC**, com o nome que o testador deu ao
PC no app, e uma planilha-índice com uma linha por execução para levantar dados.

## Sumário

0. Como usar este documento
1. Análise: o que o app consegue aplicar hoje
2. Meta da Parte 6
3. O relatório da execução (o que precisa ter)
4. Envio para o Drive: arquitetura e privacidade
5. Regras de execução
6. Fases F51 a F57
7. O que depende do usuário
8. Riscos
9. Condição de pronto

---

## 0. Como usar este documento

- Leia junto com `AGENTS.md`, `PLANO_PARTE5.md` (seções 3 e 4) e `docs/PRIVACIDADE.md`. Em conflito, vale o `AGENTS.md`.
- Status na tabela **P6.2** do `PLANO_DE_ACAO.md` e no `docs/PROGRESSO.md`. Execução contínua por `PROMPT_PARTE6.md`.
- `✅C` = pronto em código com CI verde. `✅` = validado com relatório real de pelo menos um testador.

## 1. Análise: o que o app consegue aplicar hoje

Levantamento de 06/12/2026 sobre `data/tweaks`, `data/repairs` e o código.

| Item | Hoje |
|---|---|
| Ajustes no catálogo | 74: 52 seguros, 15 competitivos, 7 extremos |
| Evidência | 60 `documented`, 14 `experimental` (só em "Ajustes individuais"), 0 `measured` |
| Tipos de ação | 90 de registro, 11 de serviço, 6 de tarefa agendada, 4 AMD, 2 NVIDIA, plano de energia, powercfg, recurso do Windows, DirectX e taxa do monitor |
| Reparos | 16 |
| Presets de jogo com arquivo | 4 (CS2, Fortnite, Apex, R6); 12 com guia |
| Relatório depois de aplicar | `--otimizar` já grava um JSON com antes, depois, resultado por ajuste, verificação e itens que não deu para ler |
| Aplicado e revertido em PC real | **0** |

**Conclusão:** o motor aplica, lê de volta e reverte cada tipo de ação nos testes com fakes, e o `--otimizar` já guarda o
resultado. Mas "aplica tudo" ainda é uma hipótese. Faltam quatro coisas:

1. **Prova em Windows real.** Nenhum ajuste rodou fora de fakes. O `kit-vm.ps1` existe, mas nunca rodou (P-01).
2. **Resultado por ajuste completo.** O JSON de hoje separa sucesso e erro, mas não diz *por que* um ajuste não entrou no
   plano (hardware, anti-cheat, Windows 10, nível, já aplicado) nem se a leitura de volta bateu com o valor esperado.
3. **Relatório legível.** O JSON serve para máquina. O testador e o desenvolvedor precisam de um documento.
4. **Coleta.** Hoje o relatório fica no PC do testador. Não há como juntar os dados de vários PCs.

"Otimizar 100%" não é uma meta mensurável: um PC bem configurado tem pouco a ganhar (seção 3 do `PLANO_PARTE5.md`). A meta
mensurável é **100% dos ajustes do plano com resultado conhecido** (aplicado e verificado, já estava, pulado com motivo ou
falhou com erro) e **ganho medido quando o testador roda a prova A/B**.

## 2. Meta da Parte 6

| Indicador | Meta |
|---|---|
| Ajustes do plano com resultado conhecido em cada execução | 100% |
| Ajustes aplicados com leitura de volta igual ao esperado | 100% nos que aplicaram |
| Reversão completa depois do teste de aplicação em VM | diff vazio |
| Execuções com relatório salvo no PC | 100% |
| Execuções com consentimento que chegam ao Drive | ≥ 99% (com fila e reenvio) |
| Dados pessoais no Drive | 0 (nome do usuário, nome real do PC, serial, IP, e-mail) |
| Testadores no beta | ≥ 10 PCs, ≥ 3 classes de hardware |

## 3. O relatório da execução (o que precisa ter)

Uma execução é: diagnóstico antes → plano → backup → aplicação → verificação → diagnóstico depois → (opcional) prova A/B.
O relatório tem estas seções, nesta ordem, nos formatos JSON (dados), Markdown e HTML (leitura):

| # | Seção | Conteúdo |
|---|---|---|
| 1 | Identificação | Nome do PC dado pelo testador, ID anônimo da instalação (GUID aleatório), versão do app, data e hora, duração, modo (simulação ou aplicação), nível escolhido, jogo, perfil |
| 2 | Hardware e sistema | CPU, GPU e driver, RAM (GB, MT/s, canais, XMP/EXPO), armazenamento, monitor (taxa atual × máxima), notebook ou desktop, energia (tomada/bateria), Windows (versão, build, edição, arquitetura), anti-cheats detectados |
| 3 | Diagnóstico antes | Nota de saúde, "Problemas encontrados" ordenados por custo, métricas-chave (FPS se houver captura, DPC, ping, RAM livre, processos em segundo plano) |
| 4 | Plano | Ajustes escolhidos e os **excluídos com motivo**: hardware incompatível, anti-cheat, Windows 10, nível, experimental, já aplicado |
| 5 | Proteção | Ponto de restauração criado ou motivo de não ter criado, ID do backup, quantos valores foram guardados |
| 6 | Resultado por ajuste | Para cada ajuste: `aplicado e verificado`, `aplicado sem verificação` (com motivo), `já estava`, `pulado` (motivo), `falhou` (erro), `revertido`; valor antes, valor esperado, valor lido depois; pede reinício |
| 7 | Reparos | Reparos executados e resultado |
| 8 | Diagnóstico depois | Nota de saúde, problemas resolvidos, problemas que continuam, problemas novos |
| 9 | Medição | Se houve A/B: jogo, rodadas, FPS médio, 1% low, latência, GN-01 com IC 95%, GN-02; senão "ganho não medido" |
| 10 | Erros e avisos | Exceções resumidas sem caminhos pessoais, tempo de cada etapa, avisos de verificação |
| 11 | Opinião do testador | Nota de 1 a 5 para "o PC ficou melhor?", comentário opcional (até 500 caracteres) |
| 12 | Consentimento | O que foi enviado, quando, e o hash do JSON |

**O que nunca vai no relatório enviado:** nome de usuário do Windows, `MachineName`, e-mail, número de série, MAC, IP,
caminhos com o nome do usuário, lista completa de programas instalados.

## 4. Envio para o Drive: arquitetura e privacidade

### 4.1 Estrutura no Drive

```
Meu Drive/
└── NovaisBoost_beta/
    ├── NovaisBoost_beta - Índice           (Planilha: 1 linha por execução)
    ├── PC do Joao - a1b2c3                  (Documento do PC: 1 seção por execução, a mais nova no topo)
    ├── Notebook Lab - 9f8e7d
    └── dados/
        └── a1b2c3/2026-12-06T21-40-12.json  (JSON bruto de cada execução)
```

- O nome do documento é o nome dado pelo testador + os 6 primeiros caracteres do ID da instalação, para dois "PC Gamer" não
  caírem no mesmo documento.
- A planilha tem colunas fixas para análise: data, ID, nome, versão, CPU, GPU, RAM, Windows, notebook, nível, ajustes no
  plano, aplicados, verificados, já estavam, pulados, falhas, nota de saúde antes e depois, problemas resolvidos, GN-01, IC,
  opinião, duração.

### 4.2 Arquitetura

O app **não guarda credencial do Google**. O caminho é:

```
NOVAIS boost (PC do testador)
   │ HTTPS POST: JSON do relatório + código do beta
   ▼
Receptor (Google Apps Script implantado como app da Web na conta do desenvolvedor)
   │ valida código, tamanho e schema; limita envios por instalação
   ▼
Google Drive do desenvolvedor: pasta NovaisBoost_beta (Documento do PC, Planilha, JSON)
```

- **Por que Apps Script:** roda na conta do próprio desenvolvedor, escreve no Drive dele sem chave de serviço e sem projeto no
  Google Cloud, e é grátis. O código fica no repositório em `beta/drive-receiver/` e o desenvolvedor só copia e implanta.
- **Código do beta:** um código aleatório que o desenvolvedor gera e passa aos testadores. Vai no corpo do POST, não na URL.
  Serve para barrar envio aleatório, não é segredo forte: o receptor também limita tamanho (≤ 256 KB), quantidade (≤ 20
  envios por instalação por dia) e valida o schema.
- **Alternativa já existente:** o Worker da Cloudflare (`backend/`) pode receber o mesmo JSON se o desenvolvedor preferir
  (P-07). O app só conhece "um endpoint de relatórios beta", configurável em `settings.json`.
- **Fila:** sem rede, o relatório fica em `C:\ProgramData\NOVAIS boost\beta\fila` e é reenviado na próxima abertura. Depois
  de 7 dias sem sucesso, fica só local.

### 4.3 Consentimento (LGPD)

- Desligado por padrão. Na primeira execução do beta, uma tela mostra o que é enviado e para onde, com "Enviar" e "Não
  enviar". A escolha fica em [11] Configurações.
- Antes de cada envio, o app mostra o resumo e permite ver o JSON exato.
- O testador pode pedir a exclusão pelo ID da instalação; o receptor tem a rotina de apagar tudo desse ID.
- `docs/PRIVACIDADE.md` ganha a seção "Programa beta".

---

## 5. Regras de execução

Valem o `AGENTS.md` e a seção 4 do `PLANO_PARTE5.md`. Em especial:

1. **Nenhum ajuste real na máquina de desenvolvimento.** O teste de aplicação completa (F54) só roda em VM e recusa rodar
   fora dela.
2. **Nenhuma credencial do Google no app ou no repositório.** O código do beta e a URL do receptor ficam em
   `settings.json` do testador ou num arquivo de convite, nunca em código.
3. O app não faz upload sem consentimento registrado. Teste que falha se houver chamada de rede sem consentimento.
4. Todo texto novo em pt-BR e en-US via `Strings.T`; baseline de textos fixos continua 0.
5. Fechamento de fase igual ao da Parte 5: 0 avisos, testes verdes em pt-BR e en-US, Core ≥ 90%, App ≥ 75%, mutação ≥ 83%,
   PR com CI verde, merge com `--merge --delete-branch`.

## 6. Fases

| Ordem | Fase | Tema | Duração estimada |
|---:|---|---|---|
| 1 | F51 | Resultado por ajuste completo | 1 semana |
| 2 | F52 | Relatório da execução (JSON, Markdown, HTML) | 1 semana |
| 3 | F53 | Nome do PC, ID da instalação e consentimento beta | 0,5 semana |
| 4 | F54 | Teste de aplicação completa em VM | 1 semana |
| 5 | F55 | Receptor no Drive e envio com fila | 1,5 semana |
| 6 | F56 | Planilha-índice e análise dos dados do beta | 1 semana |
| 7 | F57 | Kit do testador, privacidade e auditoria | 0,5 semana |

### F51 — Resultado por ajuste completo (1 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F51.1 | Modelo `TweakOutcome` no Core: `AppliedVerified`, `AppliedUnverified`, `AlreadySet`, `Skipped`, `Failed`, `Reverted`, com motivo tipado (`Hardware`, `AntiCheat`, `WindowsVersion`, `Level`, `Experimental`, `UserDeselected`, `Unreadable`). | Testes de cada estado |
| F51.2 | O motor registra valor antes, valor esperado e valor lido depois de cada ação; a verificação compara e marca divergência. | Teste com fake que devolve valor diferente do escrito |
| F51.3 | O plano guarda os ajustes **excluídos** e o motivo (hoje só os incluídos aparecem). | Teste de cada motivo de exclusão |
| F51.4 | `--otimizar` e o menu usam o novo modelo; o JSON antigo continua legível (`schemaVersion`). | Teste de compatibilidade com um JSON da Parte 5 |
| F51.5 | Indicador "ajustes com resultado conhecido" = 100% ou a execução é marcada incompleta. | Teste com ajuste sem resultado |

### F52 — Relatório da execução (1 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F52.1 | `RunReport` no Core com as 12 seções da seção 3 deste plano. | Snapshot do JSON |
| F52.2 | Geradores Markdown e HTML do mesmo relatório (o HTML reaproveita `DiagnosticHtml`). | Snapshots; HTML sem script externo |
| F52.3 | Redator de privacidade: remove usuário, `MachineName`, caminhos pessoais, serial, MAC e IP de todo texto do relatório. | Teste com relatório "sujo" de propósito |
| F52.4 | Toda execução de `--otimizar`, menu "Aplicar", reparos e prova A/B grava o relatório em `C:\ProgramData\NOVAIS boost\relatorios\<data>-<nome>.{json,md,html}` e mostra o caminho. | Teste de fluxo com fakes |
| F52.5 | Pergunta de opinião (1 a 5 e comentário) ao fim da execução; pode pular. | Teste da tela |
| F52.6 | GUI: botão "Abrir relatório" na tela de resultado. | Teste da tela |

### F53 — Nome do PC, ID da instalação e consentimento beta (0,5 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F53.1 | Na primeira execução (assistente e GUI), pedir o nome do PC: 3 a 40 caracteres, letras, números, espaço e hífen; sugere "Meu PC"; nunca preenche com o `MachineName`. | Teste de validação |
| F53.2 | ID da instalação: GUID aleatório em `settings.json`, sem relação com hardware. | Teste: dois perfis geram IDs diferentes |
| F53.3 | Tela de consentimento do beta, opções em [11] Configurações e `--beta-convite <arquivo>` para importar URL e código. | Teste: sem consentimento, nenhuma chamada de rede |
| F53.4 | Renomear o PC e apagar os dados enviados (pede exclusão ao receptor). | Teste com receptor falso |

### F54 — Teste de aplicação completa em VM (1 semana)

Responde "ele consegue aplicar tudo?".

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F54.1 | `--teste-aplicacao`: só roda dentro de VM (Hyper-V, VMware, VirtualBox ou Sandbox detectados) e recusa em PC físico com mensagem clara. | Teste com detecção de VM falsa |
| F54.2 | Para cada nível (seguro, competitivo, extremo) e depois para cada ajuste individual: backup, aplicar, verificar leitura, reverter, comparar com o estado inicial. | Teste com fakes do fluxo inteiro |
| F54.3 | Relatório especial "Aplicação completa": tabela ajuste × resultado × revertido limpo, com totais. | Snapshot |
| F54.4 | `kit-vm.ps1` passa a rodar `--teste-aplicacao` e guarda o relatório em `lab/vm/`; `lab-ingest.ps1` conta o resultado para A11 e A13. | Teste do kit com `-WhatIf` |

### F55 — Receptor no Drive e envio com fila (1,5 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F55.1 | `beta/drive-receiver/Code.gs` (Apps Script): `doPost` valida código, tamanho, schema e limite diário; acha ou cria a pasta `NovaisBoost_beta`, o documento do PC (nome + 6 caracteres do ID) e a subpasta `dados/<id>`; insere a execução no topo do documento; grava o JSON bruto; acrescenta a linha na planilha. | Testes do script com `clasp` não são exigidos; testes em Node com mocks de `DriveApp`, `DocumentApp` e `SpreadsheetApp` |
| F55.2 | `beta/drive-receiver/README.md`: implantar como app da Web ("Executar como: eu", "Acesso: qualquer pessoa"), gerar o código do beta, copiar a URL para o arquivo de convite. | Revisão do passo a passo |
| F55.3 | `BetaReportClient` no App: POST HTTPS com timeout de 15 s, sem cabeçalhos que identifiquem o usuário, resposta com o link do documento. | Teste com servidor falso |
| F55.4 | Fila em `beta/fila` com reenvio na abertura e descarte após 7 dias; nunca bloqueia a tela. | Testes de rede fora, erro 5xx e sucesso |
| F55.5 | Rotina de exclusão no receptor (`action: delete`, por ID da instalação). | Teste com mocks |
| F55.6 | Alternativa histórica no Worker (`backend/`): rota `POST /v1/beta-report` com o mesmo schema, guardando em D1. | Teste em Node; rota/tabela/testes retirados na F66 após a migração para o servidor próprio |

### F56 — Planilha-índice e análise dos dados do beta (1 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F56.1 | Colunas fixas da planilha (seção 4.1) e aba "Ajustes" com uma linha por ajuste por execução (ID, resultado, motivo). | Teste dos mocks |
| F56.2 | `scripts/beta-analise.ps1`: lê o CSV exportado da planilha (ou os JSON de `dados/`) e gera `docs/BETA.md`: ajustes que mais falham, que mais ficam "já estava", ganho por classe de hardware, regras com falso positivo. | Teste com dados de exemplo |
| F56.3 | Ajuste com falha em ≥ 2 PCs diferentes vira `BUG-xx` automático no relatório da análise. | Teste |
| F56.4 | `lab-ingest.ps1` aceita os JSON do beta como evidência de P-03 quando têm A/B válido. | Teste |

### F57 — Kit do testador, privacidade e auditoria (0,5 semana)

| Tarefa | O que fazer | Critério de pronto |
|---|---|---|
| F57.1 | `docs/BETA_TESTADOR.md`: como instalar, criar ponto de restauração, rodar, dar nome ao PC, enviar, desfazer tudo. | Revisão |
| F57.2 | `docs/PRIVACIDADE.md` com a seção "Programa beta". | Teste de texto que procura as palavras-chave da seção |
| F57.3 | `data/audit.json`: critérios do beta (relatório completo, consentimento, redator de privacidade, teste de aplicação). | `audit.ps1` verde |
| F57.4 | `docs/PROGRESSO.md` diz "Parte 6 concluída em código"; `docs/PENDENCIAS_USUARIO.md` com P-12 e P-13. | — |

## 7. O que depende do usuário

| ID | O que fazer | Tempo | Destrava |
|---|---|---|---|
| P-12 | Implantar o `Code.gs` como app da Web, autorizando o acesso ao Drive. A pasta `NovaisBoost_beta` já foi criada em Meu Drive em 06/12/2026; o ID da pasta fica numa propriedade do script (`BETA_FOLDER_ID`), nunca no repositório, e o script cai para busca pelo nome quando a propriedade não existe | 15 min | F55 em produção |
| P-13 | Gerar o código do beta e enviar o arquivo de convite aos testadores | 10 min | Envio dos testadores |
| P-01 | VM para o `--teste-aplicacao` | 1–2 h | F54 com resultado real |
| P-05 | Exe assinado para os testadores (sem ele, o SmartScreen avisa) | 1–5 dias | Beta mais confiável |

O agente **não** implanta o Apps Script nem autoriza permissões do Google em nome do usuário.

## 8. Riscos

| Risco | Mitigação |
|---|---|
| Testador aplica no PC principal e algo quebra | Ponto de restauração obrigatório antes de aplicar; `--reparar` e "Reverter tudo" no kit do testador |
| URL do receptor vazar | Código do beta, limite por instalação, schema e tamanho; trocar o código invalida convites antigos |
| Dados pessoais no Drive | Redator de privacidade com teste; nome do PC escolhido pelo testador; consentimento por envio |
| Cota do Apps Script | Limite diário por instalação; JSON comprimido; alternativa no Worker |
| Documento do PC enorme | Execução nova no topo e, acima de 50 execuções, arquivar as antigas em outro documento |

## 9. Condição de pronto

1. F51 a F57 com `✅C` na P6.2.
2. Toda execução tem 100% dos ajustes com resultado conhecido e relatório salvo em JSON, Markdown e HTML.
3. Nenhuma chamada de rede sem consentimento (teste), redator de privacidade com teste.
4. `--teste-aplicacao` recusa PC físico e cobre todos os ajustes com fakes.
5. `Code.gs` com testes em Node; envio com fila testado; rota alternativa no Worker.
6. `beta-analise.ps1` gera `docs/BETA.md` a partir de dados de exemplo.
7. Testes verdes, 0 avisos, cobertura e mutação nos mínimos, CI verde, PRs mesclados.
