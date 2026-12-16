# Decisões de engenharia

## 16/12/2026 · P7.0 · Um repositório para app, contrato, servidor e painel

**Decisão:** manter a Parte 7 no repositório NOVAIS boost, com os serviços e o painel sob `server/` e o contrato compartilhado em `src/NovaisBoost.Contracts`. Não dividir em três repositórios. Assim, o app e a API compilam e testam a mesma versão do contrato, e a CI pode executar o fluxo ponta a ponta num único commit. O acesso ao repositório público não expõe credenciais: URLs, códigos, tokens, senhas e chaves ficam no `.env` local ou nos segredos da CI.

**Condição para rever:** somente se o servidor virar produto separado, outras pessoas precisarem trabalhar nele sem acesso ao app, ou o repositório do app precisar ficar privado; nesse caso, usar `git subtree split` e publicar Contracts como pacote NuGet, conforme a seção 1 do `PLANO_PARTE7_SERVIDOR.md`.

## 16/12/2026 · F62 · Painel de auditoria e autenticação do operador

**Direção visual:** a tela Visão geral destaca a atividade diária dos relatórios e os envios atrasados, conforme escolha explícita do usuário. As listas e os detalhes conectam PC, execução e horários de início/recebimento. O painel consulta dados recebidos pela API; dados sintéticos são limitados aos testes.

**Filtros e dados de teste:** filtros ativos ficam na URL e são preservados ao navegar entre listas e detalhes. O padrão de sete dias é aplicado sem acrescentar parâmetros artificiais ao endereço. As 10 mil execuções e os 12 PCs são fixtures determinísticas exclusivas de Playwright; nenhum dado coletado foi usado como amostra. Consultas do painel usam endpoints de sessão protegida, com paginação por cursor/offset e sem fallback sintético.

**Autenticação:** o painel exige senha Argon2id e TOTP antes de criar uma sessão opaca de oito horas. Só o hash do token de sessão é persistido. O cookie é `HttpOnly`, `Secure`, `SameSite=Strict`; alterações exigem CSRF derivado da sessão e comparado em tempo constante. Cinco falhas bloqueiam a conta por 15 minutos; tentativas por IP são limitadas em memória sem salvar IP. O TOTP usa HMAC-SHA1 segundo RFC 6238 para interoperar com autenticadores `otpauth`, com janela de um período e rejeição de replay. O segredo é cifrado no banco; provisionamento e reset são feitos pela CLI. As telas continuam atrás da autenticação da aplicação mesmo quando a camada externa de acesso for configurada.

**Validação:** Vitest cobre os filtros e agregações do painel com 100% de linhas; Playwright verifica login, logout com CSRF, navegação, relatórios, PC, filtros, axe, LCP e interação usando respostas sintéticas apenas nos testes. Testes de integração exercitam as consultas autenticadas e a autenticação com PostgreSQL/Testcontainers na CI; o Docker local não foi iniciado.

## 16/12/2026 · F64.1 · Avaliação e envio de alertas

O `AlertEvaluator` calcula as 11 regras com consultas do PostgreSQL, grava evidência redigida e ação sugerida no alerta e reconcilia o ciclo: abre uma ocorrência, atualiza a ocorrência ativa e a resolve quando a condição desaparece. Somente alertas novos disparam webhook; falha de entrega fica no log sem URL, corpo ou mensagem de exceção, e não apaga o alerta. O worker avalia ao iniciar, após ingestão aceita e a cada cinco minutos, somente quando a migração automática habilita o servidor.

`installation_suspect` é marcado após três schemas inválidos em uma janela de 24 horas ou limite por instalação excedido. Persistimos apenas contagem e horários, nunca corpo ou IP. A suspeita expira em sete dias. Para `rule_persistent`, a relação entre regra e ação é a igualdade entre `RunProblem.RuleId` e `RunTweak.TweakId` na mesma execução; só resultados `appliedVerified` e `appliedUnverified` contam como ação associada, pois o contrato `RunReport` não define uma relação explícita.

Discord aceita apenas URL sem query; Telegram aceita somente `?chat_id=` numérico (incluindo ID negativo de grupo) ou `@canal`. O destino inteiro é cifrado com AES-GCM, não é devolvido pela API, não segue redirects e o envio tem timeout de cinco segundos. Discord envia `allowed_mentions.parse=[]`; ambos recebem apenas tipo, gravidade e chave sanitizada do alerta. O formulário do painel explica o `chat_id` junto ao campo.

**Validação local:** Release do servidor com `-warnaserror` sem avisos, 42 testes unitários, migrações sem mudanças pendentes, lint/typecheck/build do painel, Vitest, smoke desktop/mobile com axe e detector visual sem achados. Testes de ciclo dos 11 alertas e de expiração usam PostgreSQL/Testcontainers na CI; nenhum container local foi iniciado.

## 16/12/2026 · F64.2 · Backup cifrado e restauração protegida

O backup usa `pg_dump` custom, cifra cada arquivo com `age` usando apenas o destinatário público da configuração e pode copiar para um remote do `rclone`. Mantém no máximo os 30 arquivos mais recentes por nome monotônico tanto no volume local quanto no destino remoto. `backup-now.ps1` executa o serviço do Compose e `stop.ps1` só derruba o projeto após o backup terminar. O segredo do `rclone` fica em `server/deploy/rclone/rclone.conf`, ignorado pelo Git; o volume externo continua opt-in até P-17 configurar um destino. A identidade privada do `age` não entra no `.env` nem na imagem.

A restauração só aceita um arquivo `.dump.age` dentro do volume de backup, exige a identidade montada em uma chamada explícita e a opção `--confirm-database-replacement`, valida a descriptografia e o catálogo do `pg_restore` e cria um backup cifrado do banco-alvo antes de executar a restauração em transação única. A retenção preserva o arquivo de origem e limita o total a 30. `restore-test.ps1` usa projeto Compose temporário `novais-test-backup-*`, chaves efêmeras e Postgres de origem/destino separados; remove somente os volumes daquele projeto em `finally`. A CI verifica a retenção local/remota em 30 arquivos e as contagens após restaurar.

**Validação:** shell check, teste `-WhatIf` sem Docker local, configuração Compose e execução completa de dump/cifra/remote/restauração na CI. Docker e containers locais permaneceram desligados.

## 16/12/2026 · F63 · Análise do servidor e evidência de campo

As novas páginas usam consultas agregadas da API autenticada e os filtros globais de data, versão, hardware, Windows e modo. A busca, a ordenação, a direção e a página da tabela ficam no endereço; cada tabela mostra até 50 linhas por vez, e a API mantém limites de resposta para impedir que o navegador monte listas extensas. `audit.json` é uma exportação schema 1 com somente contagens abertas por tipo e gravidade: não inclui nomes, IDs, assinaturas brutas, ações administrativas nem detalhes.

`lab-ingest.ps1` valida o schema, a data e a soma das contagens, calcula o SHA-256 da exportação e salva somente o resumo redigido em `fieldEvidence`. Esse campo fica separado de `labEvidence`; não valida P-01, não altera a nota de `audit.ps1` e não promove medições ou níveis de ajustes. `-ValidateOnly` não grava arquivos. Os testes incluem um JSON malicioso com identificadores para provar que eles não são persistidos.

O webhook aceita apenas HTTPS em `discord.com` ou `api.telegram.org`, porta padrão 443 e caminho exato no formato de cada serviço. Discord rejeita query; Telegram exige somente `chat_id` numérico ou `@canal`. Credenciais, fragmentos, caminhos adicionais e parâmetros extras são rejeitados. A URL completa, incluindo token do bot e `chat_id`, é protegida com AES-GCM por `TotpSecretProtector`, usando chave local Base64 de 32 bytes (`Webhook:EncryptionKey`), e a API retorna somente estado e host. O envio não segue redirects, não permite menções Discord e transmite só tipo, gravidade e chave do alerta. Criações/revogações, retenção, webhook e exclusão são gravadas no log administrativo; o código beta aparece em texto apenas na resposta de criação.

**Validação local:** build Release do servidor com `-warnaserror` e 0 avisos, 24 testes unitários, Compose config, lint/typecheck/build do painel, 6 Vitest (100% linhas), 6 Playwright/axe, detecção visual sem achados e testes PowerShell de schema, hash, privacidade, `ValidateOnly`, separação do laboratório e ausência de promoção. Integrações PostgreSQL/Testcontainers, cobertura combinada e desempenho de 10 mil resultados são gates obrigatórios do runner Linux com Docker; não iniciamos o Docker local.

## 16/12/2026 · F58.2 · Dependências portáveis do contrato

`TweakLevel`, `Severity` e `FormFactor` pertencem a Contracts porque os DTOs compartilhados usam esses enums; mantêm o namespace `NovaisBoost.Core` e não dependem do Windows. `TweakOutcomeCoverage` também foi movido por ser um resultado determinístico sobre os DTOs `TweakOutcome`. `TweakApplyResult` permanece no Core porque guarda uma `SettingChange` e a exceção original, dados de execução do motor e não do contrato de rede. O redator em Contracts exige `replacement`; `RunReportPrivacy` no Core mantém o atalho localizado via `Strings`.

## 16/12/2026 · F58.3 · Limites e datas do contrato compartilhado

O validador aceita corpos até 1 MiB, alinhado ao limite da API. Texto tem limite padrão de 4.096 caracteres Unicode; campos de identidade, versão, hardware, nomes, títulos, comentário e valores têm limites menores definidos por campo no `RunReportValidator`. O nome do PC mantém a política existente de 3–40 letras Unicode, números, espaços ou hífens; o ID precisa ser GUID não vazio. A execução deve ter duração entre zero e 24 horas, início entre agora menos 365 dias e agora mais cinco minutos, e `SentAt`, quando preenchido, não pode ser futuro além da mesma tolerância. Os erros incluem código e caminho estáveis, sem reproduzir valores do relatório.

O app valida após aplicar o opt-in, nome e ID locais ao relatório que será enviado/enfileirado, e valida novamente cada arquivo lido da fila. Relatórios que falham não são gravados nem enviados. O validador não consulta relógio local de forma externa, hardware ou Windows.

## 16/12/2026 · F58.4 · Isolamento de build do servidor

`server/Directory.Build.props` mantém versão, alvo `net10.0`, nullable e analisadores como erro sem herdar o alvo Windows da solução do app. A API e o Data referenciam `NovaisBoost.Contracts`; a solução inclui API, Data, CLI, testes unitários, integração e o próprio Contracts. A verificação Linux fica na CI do servidor criada em F58.6.

## 16/12/2026 · F58.5 · Imagens fixas e rede do Compose

Postgres fica somente na rede interna, sem porta publicada. A API fica nas redes do banco e do Caddy, sem porta no host; o Caddy usa HTTP na porta 8080 apenas dentro do Docker e roteia `/v1/*` e `/health` pelo host da API, enquanto `/api` fica no host do painel. `/health/ready` não é roteado externamente. A borda entra apenas pelos perfis opt-in `cloudflare` ou `tailscale`; o último compartilha o namespace do Caddy e requer TUN/capacidades de rede.

As referências oficiais externas usam tags e digests fixos: PostgreSQL 17.12 Alpine 3.24, Caddy 2.11.9, cloudflared 2026.12.0, Tailscale 1.104.7, .NET SDK/ASP.NET 10 e Alpine 3.24. API, painel e backup vêm do GHCR com tag e digest copiados de uma release para o `.env` privado; `.env.example` usa apenas digest zero como marcador de configuração ainda não publicada. O Postgres de desenvolvimento é um Compose separado (`novais-dev`) ligado somente a `127.0.0.1:5433`.

Em F58.5, o scaffold de backup permanecia fail-closed para não indicar sucesso antes de existir dump e cifra; F64.2 implementou o fluxo. O `check-no-env.ps1` falha se qualquer arquivo chamado `.env` estiver no índice do Git. Nenhum serviço foi iniciado naquela fase.

## 16/12/2026 · F58.6 · CI do servidor e filtros

`server.yml` roda em Ubuntu para mudanças em `server/**`, Contracts ou no próprio workflow. Compila e testa a solução, valida ambos os Compose sem iniciar serviços, rejeita `.env` rastreado, constrói as três imagens e roda Gitleaks. A CI do app exclui mudanças só em `server/**`, mas inclui Contracts e sua suíte com mínimo de 95% de linhas. Gitleaks usa a versão 3 porque o runtime Node 20 da versão 2 deixou de ser suportado pelos runners em setembro de 2026; comentários e upload SARIF ficam desativados, mantendo o token da CI sem permissão de escrita. [Release oficial v3](https://github.com/gitleaks/gitleaks-action/releases/tag/v3.0.0).

## 16/12/2026 · F58.7 · Topologia e estrutura do servidor

`server/docs/ARQUITETURA.md` registra a topologia do Compose e a organização planejada das seções 3 e 4 do plano. Caddy escuta em 8080 como usuário não root; Cloudflare Access, WAF, DNS e limites externos são configuração da conta do usuário e não são provisionados pelo Compose. A aplicação ainda exigirá sua própria sessão para proteger o painel.

## 16/12/2026 · F59.1 · Prontidão da API

`GET /health` retorna `status: ok` e a versão do assembly, sem dependência do banco. `GET /health/ready` consulta `IDatabaseReadinessProbe` e retorna 503 com `not_ready`/`unavailable` enquanto a implementação PostgreSQL não existir em F60; assim, uma API sem banco não se declara pronta. Caddy não encaminha essa rota ao túnel público. Os dois contratos têm testes de integração via `WebApplicationFactory`.

## 06/12/2026 · F51.5 · Cobertura de resultados por ajuste

**Decisão:** a cobertura conta IDs únicos do plano com um `TweakOutcome`; falha e exclusão são resultados conhecidos, mas não
sucessos. Ajustes pendentes sem resultado reduzem `resultsKnownPercent`, deixam `executionComplete: false` e aparecem em
`missingResults`. Plano vazio tem cobertura de 100%.

## 06/12/2026 · F51.4 · Compatibilidade dos relatórios de otimização

**Decisão:** relatórios novos do `--otimizar` usam `schemaVersion: 2` e guardam um `TweakOutcome` para cada ajuste aplicado.
Relatórios da Parte 5 sem `schemaVersion` são lidos como versão 1; versões desconhecidas são rejeitadas explicitamente.
O menu mostra o estado confirmado pelo motor após a aplicação.

**Compatibilidade:** os campos `applied`, `game`, `before`, `after`, `requiresReboot`, `plan`, `results`, `verified`,
`pendingVerification`, `unreadableVerification`, `performance` e `backup` continuam disponíveis no relatório.

## 06/12/2026 · F51.3 · Exclusões do plano automático

**Decisão:** `--otimizar` grava cada ajuste recomendado que ficou fora do plano com um motivo tipado. Se um jogo instalado
coincidir com a lista de anti-cheat de um ajuste, o fluxo automático o marca `Skipped/AntiCheat`; a confirmação do lote não
substitui essa proteção. Compatibilidade de Windows e hardware, nível, evidência experimental e escolha do usuário também
mantêm motivos próprios.

**Limite:** a lista de jogos e anti-cheats continua sendo a fonte do catálogo; não se infere presença de um jogo desconhecido.
O fluxo de revisão manual continua mostrando o aviso existente e não é alterado por esta decisão.

## 05/12/2026 · F46.1 · Uso do encoder de vídeo

**Decisão:** ST-01 publica apenas utilização específica do encoder: NVML `nvmlDeviceGetEncoderUtilization` ou PDH `\\GPU Engine(*)\\Utilization Percentage` filtrado para instâncias `engtype_VideoEncode`. O PDH soma as instâncias por processo para cada engine físico e preserva uma dimensão por engine; 3D e VideoDecode são ignorados. Cada amostra mantém a fonte e o identificador do adaptador/engine.

**Limite:** a documentação consultada de `IADLXGPUMetrics` lista `GPUUsage` geral, sem uma consulta de utilização específica do encoder. Por isso, ADLX não substitui essa métrica por atividade total da GPU; sem NVML/VideoEncode PDH, ST-01 fica indisponível. Os nomes de instância do contador e a cobertura por driver precisam de validação em hardware P-03.

**Evidência:** a API NVML documenta a utilização do encoder e a janela de amostragem; o PDH suporta consultas a caminhos de contador e instâncias wildcard; a referência de ADLX enumera as amostras disponíveis. [NVML `nvmlDeviceGetEncoderUtilization`](https://docs.nvidia.com/deploy/nvml-api/620/pdf/NVML_API_Reference_Guide.pdf#page=138) · [PDH criando consultas](https://learn.microsoft.com/en-us/windows/win32/perfctrs/creating-a-query) · [PDH `PdhAddEnglishCounterW`](https://learn.microsoft.com/en-us/windows/win32/api/pdh/nf-pdh-pdhaddenglishcounterw) · [ADLX `IADLXGPUMetrics`](https://gpuopen.com/manuals/adlx/adlx-sdk-references/adlx-interfaces/performance-monitoring/iadlxgpumetrics/).

**Validação pendente:** fakes cobrem leitura NVML, fallback PDH e caminho ADLX sem encoder específico. Comparar monitor com engines apresentados pelo Windows e encoder em uso na bancada P-03.

## 05/12/2026 · F46.2 · OBS local e somente leitura

**Decisão:** ST-02 só é lido após o usuário chamar `--monitor --obs`. A conexão é `ws://127.0.0.1:4455`, sem endereço remoto configurável, consulta somente `GetStats` e `GetStreamStatus` e não assina eventos. `--obs-configurar` lê a senha sem eco e protege os bytes com DPAPI CurrentUser em `%LOCALAPPDATA%`; o segredo não é serializado em settings, logs ou CSV. Repetir o comando troca a senha; pressionar Enter sem senha remove a credencial protegida.

**Limite:** ST-02 publica `renderSkippedFrames` e `outputSkippedFrames` de `GetStats` como contadores agregados; eles não atribuem separadamente perda de rede e atraso de encoder. A regra F46.4 usa o `GetStreamStatus` da saída de transmissão e só alerta quando os quadros pulados aumentam e `outputCongestion` chega a 5%; isso indica congestionamento na saída de rede, mas não identifica o que o provocou. Sem opt-in, o coletor não abre socket.

**Evidência:** o protocolo v5 define Hello/Identify, autenticação por challenge e os pedidos somente leitura `GetStats`/`GetStreamStatus`; DPAPI sem `CRYPTPROTECT_LOCAL_MACHINE` protege os dados ao usuário atual. [Protocolo obs-websocket](https://github.com/obsproject/obs-websocket/blob/master/docs/generated/protocol.md) · [Microsoft CryptProtectData](https://learn.microsoft.com/en-us/windows/win32/api/dpapi/nf-dpapi-cryptprotectdata).

**Validação pendente:** um servidor OBS falso exercita challenge, pedido `GetStats`, limite loopback e ausência de senha na mensagem. P-03 deve conferir gravação local e contadores; P-01 mede o custo com OBS conectado.

## 05/12/2026 · F46.4 · Regras de diagnóstico de streaming

**Decisão:** o encoder só é chamado de saturado após três amostras consecutivas ≥95% no mesmo engine VideoEncode. A perda de saída só gera aviso quando a captura recebe dois estados recentes de stream ativo, há aumento em `outputSkippedFrames` e `outputCongestion` é ≥5%. OBS e jogo só são marcados como compartilhando GPU quando PDH associa seus PIDs ao mesmo LUID e ambos têm atividade; o aviso também exige prioridade de jogo `Normal` ou inferior. O processo é apenas consultado e nunca ajustado.

**Limite:** `GetStats.outputSkippedFrames` continua agregado e não é rotulado como rede. `GetStreamStatus` se refere à saída de transmissão; a documentação do OBS define `outputCongestion` como congestionamento da saída de rede e os quadros descartados da saída como perdas por congestionamento de rede. O sinal não explica a causa do congestionamento. A prioridade de processo não é prioridade de GPU; o aviso descreve somente a classe de prioridade do jogo. A leitura de processo/GPU só ocorre com `--monitor --obs`.

**Evidência:** [protocolo oficial obs-websocket v5](https://github.com/obsproject/obs-websocket/blob/master/docs/generated/protocol.json) · [API oficial OBS: congestionamento e quadros descartados do output](https://docs.obsproject.com/reference-outputs#obs_output_get_congestion) · [caminhos de contadores PDH](https://learn.microsoft.com/en-us/windows/desktop/PerfCtrs/specifying-a-counter-path).

**Validação pendente:** testes positivos/negativos e servidor OBS falso exercitam as regras sem iniciar OBS, jogos, PresentMon ou alterações locais. P-03 compara ST-01 e os estados do OBS em bancada; congestionamento exige saída de transmissão autorizada e não é inferido a partir de gravação local.

## 05/12/2026 · F46.3 · Custo de gravação OBS

**Decisão:** o comando `--obs-custo <game-id> [--rodadas N]` compara capturas do PresentMon com OBS parado e gravação local. Usa 3–5 rodadas, descarta 10 s iniciais, analisa 30 s e alterna qual condição vem primeiro. `BenchmarkSession` calcula o IC 95% por bootstrap das rodadas; ST-03 expressa como custo no 1% low, com sinal positivo indicando redução medida.

**Limite:** o teste não inicia live nem captura tráfego. Mede somente a configuração local de jogo + OBS gravando; não isola encoder da GPU, rede, plataforma ou causalidade de um componente específico. Só publica ST-03 após as capturas válidas no PC atual.

**Validação:** séries sintéticas verificam efeito conhecido, transformação dos limites do IC, caso sem custo comprovado e marcação `Measured`. A orquestração alterna as condições e descarta a sessão se o usuário cancelar. P-03 precisa repetir gravação local e conferir o relatório.

## 05/12/2026 · F45.5 · FPS por watt em notebook

**Decisão:** EN-01 divide o FPS médio do PresentMon pela média das leituras positivas de descarga do sistema, em watts. No monitor, FPS vem de uma sessão PresentMon isolada para um executável de jogo catalogado ativo; a sessão recebe nome próprio, não interrompe outra sessão e apaga seu CSV temporário ao encerrar. No A/B, as leituras de bateria são coletadas durante a captura e as que pertencem ao aquecimento descartado são excluídas.

**Limite:** o valor só existe com pelo menos duas amostras íntegrais depois do aquecimento, todas em descarga confirmada na bateria e com watts positivos. AC, fonte desconhecida, leitura ausente, carga, taxa zero ou jogo sem quadros tornam EN-01 indisponível. Nenhuma potência da GPU, contagem de carga ou estimativa é substituta.

**Evidência:** o PresentMon oficial aceita filtro por processo, arquivo CSV e sessão nomeada; a opção `--terminate_on_proc_exit` acompanha o encerramento do jogo. A implementação usa sessão distinta e não passa `--stop_existing_session`. A Microsoft documenta `SYSTEM_BATTERY_STATE.Rate` em mW, com sinal negativo para descarga e positivo para carga; o valor é interpretado como inteiro assinado e ainda exige `Discharging`. [CLI do PresentMon 2.6.0](https://github.com/GameTechDev/PresentMon/blob/v2.6.0/README-ConsoleApplication.md) · [CallNtPowerInformation](https://learn.microsoft.com/en-us/windows/win32/api/powerbase/nf-powerbase-callntpowerinformation) · [SYSTEM_BATTERY_STATE](https://learn.microsoft.com/en-us/windows/win32/api/winnt/ns-winnt-system_battery_state).

**Validação pendente:** os fakes cobrem descarga em ambos os lados, transição para AC, lacunas, aquecimento e parâmetros isolados do PresentMon. A leitura ao vivo com jogos e bateria em notebooks fica em P-03.

## 05/12/2026 · F45.4 · Formato e período de áudio WASAPI

**Decisão:** AU-01 consulta o endpoint padrão `eConsole` de renderização e captura pelo MMDevice API, ativa `IAudioClient` apenas para ler `GetMixFormat` e `GetDevicePeriod`, libera o formato com `CoTaskMemFree` e não chama `Initialize`, `Start` nem `Stop`. A amostra identifica frequência, canais, bits por container/valid bits e os períodos padrão compartilhado e mínimo exclusivo. Endpoints que falham ficam indisponíveis individualmente.

**Regra:** taxas de mixagem diferentes geram apenas um achado informativo se um processo catalogado como streaming estiver ativo na coleta. O texto informa que o engine compartilhado pode converter formatos e que a diferença não prova atraso nem perda; sugere conferir Windows/OBS apenas se houver dessincronia observada.

**Evidência:** Microsoft documenta que `GetDefaultAudioEndpoint` escolhe a direção/role, `GetMixFormat` retorna o formato usado internamente pelo audio engine para compartilhamento, e `GetDevicePeriod` retorna o período padrão do modo compartilhado e o mínimo do modo exclusivo, em unidades de 100 ns. [Endpoint padrão](https://learn.microsoft.com/en-us/windows/desktop/api/Mmdeviceapi/nf-mmdeviceapi-immdeviceenumerator-getdefaultaudioendpoint) · [GetMixFormat](https://learn.microsoft.com/en-us/windows/win32/api/audioclient/nf-audioclient-iaudioclient-getmixformat) · [GetDevicePeriod](https://learn.microsoft.com/en-us/windows/win32/api/audioclient/nf-audioclient-iaudioclient-getdeviceperiod) · [WAVEFORMATEX](https://learn.microsoft.com/en-us/windows/win32/api/mmreg/ns-mmreg-waveformatex).

**Limite:** período do dispositivo não é latência medida do caminho de áudio; mix format não é necessariamente o formato físico nem o formato do stream de OBS. Testes usam provider fake; validar dispositivos e versões reais permanece em P-03.

## 05/12/2026 · F45.3 · Leitura NAT/UPnP e captura WLAN

**Decisão:** NW-11 lê somente `IUPnPNAT.StaticPortMappingCollection.Count`, que representa a coleção visível ao Windows neste PC e não é inventário completo do roteador. O usuário pode autorizar uma consulta STUN pública; quando autorizada, o app envia um Binding Request a `stun.l.google.com:19302`, valida a resposta e exibe o endpoint reflexivo na tela. A telemetria guarda apenas se houve resposta, sem endereço público. Não inferimos tipo de NAT: uma resposta STUN identifica o mapeamento para aquele servidor; descoberta de comportamento NAT exige servidor com suporte específico.

NW-12 observa somente o evento 14041 do provedor `Microsoft-Windows-WLAN-AutoConfig` enquanto um processo com nome de executável no catálogo de jogos é visto ativo. A sessão ETW dura 20 segundos, é iniciada após confirmação e não grava ETL, SSID ou payload. O aplicativo não chama `WlanScan`, pois isso iniciaria uma varredura nova. A coocorrência não comprova impacto em frametime.

**Evidência:** [RFC 8489](https://www.rfc-editor.org/rfc/rfc8489) define o STUN Binding e o endereço reflexivo; [RFC 5780](https://www.rfc-editor.org/rfc/rfc5780) descreve descoberta experimental de comportamento NAT e depende de servidor compatível. A documentação WebRTC publica `stun.l.google.com:19302` como exemplo. [UPnP NAT traversal interfaces](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/ics/network-address-translation-traversal-interfaces), [coleção de mapeamentos](https://learn.microsoft.com/en-us/windows/win32/api/natupnp/nn-natupnp-istaticportmappingcollection) e [mapeamento individual](https://learn.microsoft.com/en-us/windows/win32/api/natupnp/nn-natupnp-istaticportmapping) descrevem a leitura; o código não invoca `Add` ou `Remove`. A documentação [WlanScan](https://learn.microsoft.com/en-us/windows/win32/api/wlanapi/nf-wlanapi-wlanscan) afirma que a função inicia varredura. O manifesto local foi consultado com `wevtutil gp Microsoft-Windows-WLAN-AutoConfig /ge:true /gm:true`: GUID `9580d7dd-0379-4658-9870-d5be7d52d6de`, evento 14041 com mensagem “Scan for networks”. O filtro por ID e máscara é best-effort para essa versão local.

**Limite:** a entrega não classifica NAT, não enumera todos os mapeamentos configurados no roteador, não atribui causalidade a varreduras e ainda requer validação em versões de Windows, drivers e jogos reais (P-03/P-09). A consulta externa STUN permanece desativada sem consentimento.

## 05/12/2026 · F45.2 · Saturação por thread de jogo

**Decisão:** CP-22 soma, para executáveis conhecidos de jogos, o tempo entre cada entrada e a saída seguinte da mesma thread nos eventos `CSwitch`, e divide pela duração total da captura explícita. Intervalos incompletos no começo/fim da captura ficam de fora. O relatório exibe a thread de jogo mais ocupada; ETW não estabelece que ela seja a thread principal lógica do jogo.

**Regra:** um alerta aparece somente quando a soma supera 90% de um processador lógico na janela capturada. Esse valor indica uma thread observada muito ocupada na cena, não perda percentual de FPS. O texto diz que ajustes gerais de sistema não removem um gargalo serial e pede uma captura durante a partida para confirmar a cena.

**Evidência:** a [classe ETW CSwitch](https://learn.microsoft.com/en-us/windows/win32/etw/cswitch) define NewThreadId e OldThreadId e avisa que esses eventos têm alto volume. O [guia CPU Analysis do Windows Performance Toolkit](https://learn.microsoft.com/en-us/windows-hardware/test/wpt/cpu-analysis) descreve o uso de eventos de troca para apurar tempo de CPU por thread. O coletor usa a captura de 20 s já confirmada pelo usuário, mantém somente agregados por thread de jogo e não lê memória, injeta código ou altera afinidade.

**Limite:** confirmar a saturação e a relação com frametime/FPS em jogos e hardware reais (P-03/P-09). A conclusão sobre gargalo serial é uma orientação, não uma atribuição causal de queda de FPS.

## 05/12/2026 · F45.1 · Atribuição de thread de jogo por ETW e topologia

**Decisão:** CP-21 conta as entradas de contexto `CSwitch` em processos de jogos do catálogo (OBS é excluído). O número de processador do evento é associado por ordem ao índice lógico dos CPU Sets, mas a regra só opera com um grupo de processadores, índices contíguos e sem duplicatas; múltiplos grupos ou mapeamento incompleto ficam indisponíveis. A classificação só é habilitada para CPUs reconhecidas como Intel híbridas com `EfficiencyClass` distinto ou para modelos AMD X3D catalogados como dois CCDs assimétricos, quando a leitura local também encontra os domínios L3 de tamanhos diferentes. O conjunto preferido é o de maior `EfficiencyClass` no híbrido e o de maior L3 no X3D. Amostras com processador/topologia ambíguos ficam indisponíveis.

**Regra:** a captura só avisa quando pelo menos 100 entradas de contexto foram observadas e mais de 5% caíram fora do conjunto preferido. O percentual é a fração das trocas observadas, não o tempo de CPU, e não prova perda de desempenho. A recomendação é repetir a mesma cena e não fixar afinidade automaticamente.

**Evidência:** [ETW CSwitch schema](https://learn.microsoft.com/en-us/windows/win32/etw/cswitch) descreve as threads de entrada/saída; o parser da Microsoft [TraceEvent CSwitch](https://github.com/microsoft/perfview/blob/main/src/TraceEvent/Parsers/kerneltraceeventparser.mof) fornece os campos de process/thread associados pelo rastreamento. [CPU Set API](https://learn.microsoft.com/en-us/windows/win32/procthread/getsystemcpusetinformation) e a estrutura [SYSTEM_CPU_SET_INFORMATION](https://learn.microsoft.com/en-us/windows/win32/api/winnt/ns-winnt-system_cpu_set_information) expõem grupo, índice lógico, classe de eficiência e índice L3; [GetLogicalProcessorInformationEx](https://learn.microsoft.com/en-us/windows/desktop/api/sysinfoapi/nf-sysinfoapi-getlogicalprocessorinformationex) expõe afinidade de núcleo/cache. A [orientação oficial Intel para jogos híbridos](https://www.intel.com/content/www/us/en/developer/articles/guide/12th-gen-intel-core-processor-gamedev-guide.html) descreve classes P/E; as fichas da AMD para [Ryzen 9 7950X3D](https://www.amd.com/en/products/processors/desktops/ryzen/7000-series/amd-ryzen-9-7950x3d.html) e [Ryzen 9 9950X3D](https://www.amd.com/en/products/processors/desktops/ryzen/9000-series/amd-ryzen-9-9950x3d.html) identificam os modelos X3D. A associação específica a CCD continua condicionada à topologia lida nesta máquina.

**Limite pendente:** validar nomes de processo, ordenação de processadores em grupos múltiplos e falsos positivos em CPUs/jogos reais (P-03/P-09). Nenhuma afinidade é alterada.

## 05/12/2026 · F44.3 · WHEA, TDR e falhas de jogos

**Decisão:** a janela de `HW-01` a `HW-03` é de 30 dias. WHEA consulta `Microsoft-Windows-WHEA-Logger` no log `System`; erros corrigidos (IDs 17, 19 e 47) são contados sem inferir qual peça os causou. `HW-02` mantém dimensões separadas para Display 4101, todos os dumps `.dmp` recentes em `LiveKernelReports` e arquivos/diretórios com nome `WATCHDOG`. A regra de vídeo usa 4101 e o sinal mais específico `WATCHDOG`; arquivos genéricos de LiveKernelReports não disparam TDR, porque o diretório também guarda relatórios de outros componentes. Os sinais não são somados como incidentes únicos. `HW-03` consulta eventos Application Error 1000 e Application Hang 1002 e os associa somente a executáveis de jogos detectados; nomes sem caminho só são usados quando não há ambiguidade. Falhas registradas não provam que um ajuste as causou.

**Evidência:** a documentação WHEA confirma o provedor e a consulta ao log `System`; a documentação TDR explica a recuperação do driver e o registro de diagnóstico; a referência de live dumps define o diretório padrão e subpastas por componente, e WER documenta `LiveKernelReportsPath`; o guia de falha de aplicativos identifica o evento 1000 como crash e Microsoft Event Log documenta filtros XPath com `timediff`. [Consulta WHEA](https://learn.microsoft.com/en-us/windows-hardware/drivers/whea/querying-the-system-event-log-for-hardware-error-events) · [TDR](https://learn.microsoft.com/en-us/windows-hardware/drivers/display/timeout-detection-and-recovery) · [Live dump locations](https://learn.microsoft.com/en-us/windows-hardware/drivers/debugger/kernel-live-dump-code-reference) · [WER settings](https://learn.microsoft.com/en-us/windows/win32/wer/wer-settings) · [Application crashes](https://learn.microsoft.com/en-us/troubleshoot/windows-server/performance/troubleshoot-application-service-crashing-behavior) · [Event Log XPath](https://learn.microsoft.com/en-us/windows/win32/wes/consuming-events).

**Limite:** Microsoft documenta WHEA pelo provedor, mas os IDs corrigidos selecionados são filtros de eventos Windows comuns, não um contrato que identifique todos os eventos nem um diagnóstico de peça. A associação de dumps WATCHDOG a vídeo é evidência auxiliar pelo nome/caminho; não se lê conteúdo do dump nem se atribui causa raiz. O guia Microsoft confirma Application Error 1000 como crash; para Application Hang 1002, o código usa o provedor, ID e campos presentes no XML clássico, sem tratá-los como contrato público estável. Formatos desconhecidos são ignorados. Fixtures cobrem eventos nomeados e o formato posicional clássico, sem ler nem alterar os logs da máquina de desenvolvimento.

## 05/12/2026 · F44.2 · Inventário e limpeza reversível do cache de shaders

**Decisão:** `SH-02` relata tamanho e idade somente para pastas convencionais encontradas no `LocalAppData` do usuário atual. O reparo move pastas reconhecidas para backup antes de removê-las do local ativo; não varre o disco nem segue junctions ou links.

**Evidência:** a API Direct3D 12 documenta que o cache fica em armazenamento temporário por padrão e pode ser limpo pelo Disk Cleanup; a AMD documenta o comando Reset Shader Cache e que ele apaga os arquivos de cache. [D3D12 shader cache flags](https://learn.microsoft.com/en-us/windows/win32/api/d3d12/ne-d3d12-d3d12_shader_cache_flags) · [AMD Shader Cache](https://www.amd.com/en/resources/support-articles/faqs/dh3-012.html).

**Limite:** essas fontes confirmam a função e a possibilidade de limpeza, mas não garantem a localização de todas as pastas de cada driver Windows. Os nomes incluídos são candidatos convencionais; pastas personalizadas ficam fora do inventário. A reversão preserva dados novos que o driver criar depois da limpeza e para com conflito em vez de sobrescrevê-los.

## 05/12/2026 · F44.1 · Atribuição de compilação de shaders por ETW

**Decisão:** `SH-01` permanece `declared`; não atribuir picos de frametime a compilação de shader por mera coincidência temporal com atividade de GPU.

**Evidência:** a documentação oficial de [ETW](https://learn.microsoft.com/en-us/windows/win32/etw/about-event-tracing) explica o modelo geral de provedores e eventos; a documentação de [GPUView](https://learn.microsoft.com/en-us/windows-hardware/drivers/display/using-gpuview) descreve eventos do DxgKrnl como submissão de command buffers e criação/destruição/uso de recursos; a API pública de [criação de PSO do Direct3D 12](https://learn.microsoft.com/en-us/windows/win32/api/d3d12/nf-d3d12-id3d12device-creategraphicspipelinestate) é chamada pelo processo do jogo.

**Motivo:** essas fontes não documentam um evento público estável que exponha a compilação/criação de PSO junto do frame correspondente. A inferência segura é que os eventos genéricos do GPUView não bastam para identificar causa; fica necessário um contrato de evento mais específico antes de promover SH-01 a `native` ou de classificar a travada.

## 05/12/2026 · F43.1/F43.2 · Fontes do monitor, VRR e apresentação

QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS) fornece caminhos ativos e `outputTechnology`, usado para identificar HDMI/DisplayPort. A taxa máxima DS-01 vem da lista `EnumDisplaySettings` do driver para a resolução ativa; não afirmamos que seja o limite do cabo nem que a lista corresponda ao EDID bruto. A largura de banda de enlace permanece indisponível. [QueryDisplayConfig](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-querydisplayconfig) · [DISPLAYCONFIG_TARGET_DEVICE_NAME](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ns-wingdi-displayconfig_target_device_name).

O DS-03 usa PresentMode do PresentMon: Composed_Flip é uma apresentação composta e Hardware_Composed_Independent_Flip é emitido quando a captura identifica várias planes válidas, portanto serve como observação de MPO em uso durante aquela apresentação. O método DXGI IDXGIOutput3::CheckOverlaySupport só verifica capacidade de overlay do formato e dispositivo; não é prova de que MPO esteja ativo. DS-05 usa a observação PresentMon e, sem captura, fica indisponível. [PresentMon PresentMonTraceConsumer.hpp](https://github.com/GameTechDev/PresentMon/blob/main/PresentData/PresentMonTraceConsumer.hpp) · [DXGI CheckOverlaySupport](https://learn.microsoft.com/en-us/windows/win32/api/dxgi1_3/nf-dxgi1_3-idxgioutput3-checkoverlaysupport).

Para VRR, as leituras vendor são opcionais e somente leitura: NVAPI expõe NvAPI_DISP_GetAdaptiveSyncData e bDisableAdaptiveSync; ADL expõe estado atual, padrão e faixa FreeSync; IGCL expõe capacidade Adaptive Sync e consulta/estado controlado pelo Windows. Sem DLL/adapter compatível, DS-02 fica `declared`. A regra de configuração desativada exige capacidade compatível confirmada; o estado global do Windows sozinho não dispara a regra. Suporte do monitor não será rotulado como VRR ativo. [NVAPI](https://docs.nvidia.com/nvapi/group__dispcontrol.html) · [ADL](https://gpuopen-librariesandsdks.github.io/adl/display_8h.html) · [IGCL](https://intel.github.io/drivers.gpu.control-library/Control/api.html).

ChangeDisplaySettingsEx muda o modo do display. `display.refresh_max` só aparece na lista individual, lê o monitor principal e a maior taxa anunciada para a resolução atual. Após a confirmação inicial do ajuste, grava o modo anterior no backup local, testa o modo com `CDS_TEST`, aplica a mudança e arma rollback em 15 segundos; Enter confirma a imagem, qualquer outra tecla reverte. O timer continua ativo durante a espera. A escrita é isolada em `IDisplayModeSettings`; os testes usam fake e não chamam a API nativa. [ChangeDisplaySettingsEx](https://learn.microsoft.com/en-us/windows/desktop/api/winuser/nf-winuser-changedisplaysettingsexa).

Os documentos consultados confirmam a apresentação MPO, mas não estabelecem que um driver genericamente cause stutter por MPO. A regra só registra coocorrência no mesmo quadro entre `Hardware_Composed_Independent_Flip` e frametime acima do limiar; é informativa, não altera a nota e não atribui causa. A regra Composed Flip também é informativa. Um máximo HDMI de até 120 Hz é mostrado como ponto para conferir especificações do monitor, porta e cabo, nunca como identificação do cabo ou causa confirmada.

## 05/12/2026 · F43.4/F43.5 · Guia VRR e ordem do relatório

`--explicar display.vrr` é orientação somente leitura. NVIDIA orienta configurar G-SYNC em Display > Set up G-SYNC e permite conferir o indicador em jogo; AMD orienta conferir o estado e nível do FreeSync em AMD Software: Adrenalin Edition, com opção por perfil; o manual Intel documenta Adaptive Sync no Intel Graphics Command Center e a disponibilidade condicionada ao painel. Os nomes e telas dependem do monitor, driver e versão do painel. Essas fontes instruem o usuário, mas não fazem DS-02 deixar de ser `declared` nem provam que VRR esteja ativo durante o jogo. [NVIDIA: configurar G-SYNC](https://www.nvidia.com/content/Control-Panel-Help/vLatest/en-us/mergedProjects/nvdsp/To_use_variable_refresh_rates.htm) · [NVIDIA: indicador em jogo](https://www.nvidia.com/content/Control-Panel-Help/vLatest/en-us/mergedProjects/Display/Variable_Refresh_Rate.htm) · [AMD: habilitar FreeSync](https://www.amd.com/en/resources/support-articles/faqs/DH3-013.html) · [Intel Graphics Command Center, manual (p. 9)](https://cdrdv2-public.intel.com/729317/729317.pdf#page=9).

O diagnóstico coloca `refresh-rate` no topo somente quando o modo ativo está abaixo do máximo informado pelo driver. O restante é ordenado pelo custo em pontos do score (`Finding.Penalty`: 15/7/2, com achados corroborativos em zero). A ordem é compartilhada pela lista do terminal, pela GUI e pelos serializadores; nenhum percentual de FPS perdido é inferido.

O fallback de TCP reconhece os rótulos conhecidos do `netsh` em pt-BR e en-US independentemente do idioma selecionado na interface, pois a saída segue a instalação do Windows. A normalização descarta separadores; valores e rótulos desconhecidos continuam falhando fechados. O estado ligado/desligado do Guardian também usa chaves localizadas.

## 05/12/2026 · F42.1 · Evidência comunitária sem ganho atribuído ao PC local

Ao fechar a localização de `Community.cs`, a descrição da evidência ainda apresentava a variação percentual agregada como se fosse o resultado do PC atual. A tela agora informa somente o número de amostras e declara que o resultado deste PC não foi medido. O teste verifica os textos em pt-BR e en-US e rejeita qualquer `%` nessa descrição, conforme o portão F47.5. A catraca então revelou um furo: era sensível a caixa e perdeu 72 mensagens adicionais em 27 arquivos. As mensagens visíveis também foram extraídas; nomes de artefato, opções CLI e identificadores de telemetria permanecem invariantes. A varredura agora ignora caixa, cobre termos comuns e exige baseline vazio. A auditoria trata corretamente o objeto JSON vazio como soma zero e A25 passa.

As 14 telas embutidas usam um botão comum com nome de automação, foco de teclado e estado exibido como texto acompanhado de ✓; `AccessibilityTests` percorre todas elas. `ScreenCapture` chama as mesmas Views do terminal contra um console em memória, sem ler input. A CI en-US revelou que o `RunSettings` fixa a cultura do .NET, mas não o idioma próprio de `Strings`. Os dois assemblies de teste agora inicializam `Strings` em pt-BR, isolando os testes do idioma do runner; as novas asserções de localização aceitam ambos os idiomas. Após a correção, o build Release passou sem avisos, os 923 testes Core e 503 App passaram localmente e os seis jobs do PR ficaram verdes.

## 05/12/2026 · F42.6 · Placeholders de formatação anuláveis

O Stryker encontrou 128 mutantes sem cobertura em fallbacks `?? string.Empty` criados durante a localização. Esses fallbacks eram inalcançáveis para valores não nulos e redundantes para nulos, pois a formatação composta do .NET já renderiza argumento nulo como texto vazio. `Strings.T` agora declara `params object?[]`; removi os casts e coalescências redundantes do Core e adicionei teste para preservar o placeholder vazio. A pontuação hospedada ficou em 84,09% (mínimo 83%) e os mutantes sem cobertura caíram para 22. [Run de mutação](https://github.com/Victor-Novais/novais-boost/actions/runs/47541029398). O workflow gravou a evidência, mas o GitHub recusou `gh pr create` pelo token de Actions; a evidência foi atualizada nesta branch para entrar no PR da F42.

## 05/12/2026 · F42.1/F42.2 · Lote de interface de Views

As 112 expressões visíveis de `Views.cs` agora usam chaves estáveis em `data/i18n`. O lote trouxe 110 chaves, porque mensagens repetidas compartilham a mesma entrada. Os textos pt-BR foram traduzidos localmente com Argos Translate e inspecionados. A revisão editorial completa de inglês continua pendente em P-10. O relatório de revisão é gerado por `scripts/i18n-review.ps1`.

No lote seguinte, as 131 expressões visíveis de `Diagnostics.cs` entraram em 131 chaves, sem enviar fontes para serviços externos. O baseline caiu para 534 ocorrências em 55 arquivos e o catálogo chegou a 907 chaves. A próxima fila continua pelo arquivo com mais textos restantes, `DeviceRules.cs`. O lote foi verificado pela paridade de placeholders e pela suíte completa. A revisão editorial por P-10 ainda está pendente.

O lote de `DeviceRules.cs` extraiu 38 expressões em 38 chaves. O baseline ficou em 496 ocorrências em 54 arquivos; `docs/REVISAO_EN.md` lista 945 chaves. Próximo arquivo: `ConsoleUi.cs` (35 textos fixos).

O lote de `ConsoleUi.cs` extraiu 35 textos em 35 chaves, incluindo avisos ANSI e prompts que preservam espaços finais. A build e a suíte completa passaram após corrigir o agrupamento dos argumentos de interpolação. O baseline está em 461 ocorrências em 53 arquivos e o catálogo tem 980 chaves. Próximo arquivo: `Maintenance.cs` (34 textos fixos).

`Maintenance.cs` acrescentou 34 chaves, inclusive mensagens das tarefas agendadas, e o relatório de revisão agora lista 1.014 traduções. A validação completa passou com 922 testes Core e 502 App; baseline 427 em 52 arquivos. Próximo arquivo: `ProofView.cs` (27 textos fixos).

`ProofView.cs` agora usa 27 chaves em pt-BR e en-US. Corrigi espaços de prompt e mensagens com markup que o tradutor local havia deformado. A compilação revelou parâmetros nullable na geração da prova; eles foram normalizados antes da chamada de exibição/abertura. Build Release sem avisos e 1.424 testes passaram. Baseline 400 em 51 arquivos; próximo arquivo `DeepProbe.cs` (23 textos fixos).

`DeepProbe.cs` extraiu 23 expressões em 22 chaves. Corrigi nomes de APIs/registro que a tradução automática havia alterado e preservei os espaços de concatenação de todas as traduções legadas. A suíte completa passou; baseline 377 em 50 arquivos e 1.062 chaves. Próximo arquivo: `DiagnosticView.cs` (19 textos fixos).

`DiagnosticView.cs` acrescentou 19 chaves. Corrigi a tradução do status de atenção, do score, dos prompts de carga e do markup. A compilação Release passou sem avisos; o baseline está em 358 ocorrências em 49 arquivos e o catálogo tem 1.081 chaves. Próximo: `DeviceTweaks.cs` (18 textos).

`DeviceTweaks.cs` acrescentou 18 entradas e revelou o literal inglês `Do not use NLA` no catálogo pt-BR; corrigi a origem localizada para `Não use NLA`. Build e suíte completa passaram (922 Core + 502 App). Baseline 340 em 48 arquivos, 1.099 chaves. Próximo: `Program.cs` (17 textos).

`Program.cs` extraiu 17 literais e preserva os delimitadores do CLI em inglês (`--apply`, `--game`, `--confirm`, `--vrr`). Build Release passou sem avisos; baseline 323 em 47 arquivos, catálogo com 1.116 chaves. Próximo: `SystemInterfaces.cs` (17 textos).

`SystemInterfaces.cs` extraiu 17 textos de estados e políticas do sistema. Corrigi termos de paginação, valores padrão e a mensagem de Proteção do Sistema. `docs/REVISAO_EN.md` lista 1.133 chaves e o baseline está em 306 ocorrências em 46 arquivos. Próximo: `TweakEngine.cs` (17 textos).

`TweakEngine.cs` acrescentou 16 chaves de erro e segurança de alterações. Após regerar o relatório P-10, todos os testes passaram (922 Core + 502 App). Baseline 289 em 45 arquivos, 1.149 chaves. Próximo: `GuardianService.cs` (16 textos).

`GuardianService.cs` extraiu 15 mensagens e estados do Process Guardian em 15 chaves. Build Release passou com zero avisos; catálogo em 1.164 chaves. Baseline 273 em 44 arquivos. Próximo arquivo: `SettingsView.cs` (14 textos).

`SettingsView.cs` acrescentou 14 chaves para atualização e consentimento da base anônima. Mantive os comandos CLI em português porque o parser aceita esses nomes. A suíte completa passou; baseline 259 em 43 arquivos, 1.178 chaves. Próximo: `DiagnosticsF36.cs` (14 textos).

`DiagnosticsF36.cs` acrescentou 13 chaves para estados de hardware e inicialização. Ajustei DPC, E-cores/P-cores e linguagem de orçamento de VRAM. A suíte passou (922 Core + 502 App); baseline 245 em 42 arquivos e 1.191 chaves. Próximo: `Protection.cs` (13 textos).

`Protection.cs` acrescentou 12 chaves sobre assinatura, rollback e remoção de dados. A build apontou nulabilidade na chamada de exclusão agendada; o caminho já declarado não nulo foi mantido explicitamente. A suíte passou; baseline 232 em 41 arquivos e 1.203 chaves. Próximo: `Performance.cs` (13 textos).

`Performance.cs` extraiu 13 expressões para 12 chaves, porque uma mensagem é compartilhada com outro arquivo. Corrigi termos de DPC, interrupções e captura de quadros. `docs/REVISAO_EN.md` lista 1.215 chaves e a Parte 5 adicionou 549 ao catálogo. Baseline 219 em 40 arquivos. Próximo: `WindowsSettings.cs` (12 textos).

`WindowsSettings.cs` adicionou 12 chaves para falhas de registro e controle de energia. Ajustei a terminologia de hive, chave, valor, serviço e plano ativo. A suíte completa passou; baseline 207 em 39 arquivos. O catálogo tem 1.227 chaves, com 561 novas na F42. Próximo: `Debloat.cs` (12 textos).

`Debloat.cs` extraiu 12 mensagens de remoção e serviços. Corrigi Fast Startup, hibernação, a localização do menu Power e as instruções de reversão pela Store. Baseline 195 em 38 arquivos; 573 chaves novas na F42. Próximo: `MaintenanceV2.cs` (12 textos).

`MaintenanceV2.cs` extraiu 12 mensagens de fonte, memória, armazenamento e drivers. Corrigi nomes de fabricantes, placeholders de potência/data e instruções de segurança da fonte. O build Release passou com `-warnaserror`, e a suíte completa aprovou 922 testes Core + 502 App. Baseline 183 em 37 arquivos; 585 chaves novas na F42 e 1.251 no catálogo. Próximo: `TweakDefinition.cs` (11 textos).

`TweakDefinition.cs` extraiu 11 rótulos de estado usados pelo catálogo de ajustes. A suíte apontou que o relatório P-10 precisava ser regerado; após a atualização, os 922 testes Core + 502 App passaram. Baseline 172 em 36 arquivos; 596 chaves novas na F42 e 1.262 no catálogo. Próximo: `NvidiaDrs.cs` (10 textos).

`NvidiaDrs.cs` extraiu dez expressões em nove chaves; preservei os fragmentos minúsculos usados para compor mensagens e o formato hexadecimal NVAPI. Build Release sem avisos e suíte completa com 922 Core + 502 App. Baseline 162 em 35 arquivos; 605 chaves novas na F42 e 1.271 no catálogo. Próximo: `HardwareProbe.cs` (9 textos).

`HardwareProbe.cs` extraiu nove rótulos de diagnóstico. A suíte completa passou com 922 Core + 502 App e o build Release não gerou avisos. Baseline 153 em 34 arquivos; 614 chaves novas na F42 e 1.278 no catálogo. Próximo: `BenchmarkReport.cs` (9 textos).

`BenchmarkReport.cs` moveu dez expressões (oito trechos de relatório HTML e dois rótulos) para o catálogo. O inglês altera o texto e `lang`, preservando CSS, tags e placeholders; no pt-BR, a estrutura e o conteúdo do relatório permanecem iguais. A primeira compilação mostrou que `StringBuilder.Append` não aceita o provedor ao receber uma string já formatada; removi o argumento `PtBr` nesses dois pontos. Build sem avisos e 922 Core + 502 App passaram. Baseline 143 em 33 arquivos; 624 chaves novas na F42 e 1.288 no catálogo. Próximo: `GameConfig.cs` (9 textos).

`GameConfig.cs` extraiu nove expressões para oito chaves, incluindo mensagens de arquivo e seções ambíguas. O compilador exigiu a anotação não nula em `ResolvedPresetFile.Path` no construtor da ação; mantive a garantia declarada pelo record. Build Release sem avisos; suíte completa 922 Core + 502 App. Baseline 135 em 32 arquivos; F42 tem 630 chaves novas e 1.296 no catálogo. Próximo: `GpuProfiles.cs` (9 textos).

`GpuProfiles.cs` extraiu oito mensagens de risco e parâmetros de perfil NVIDIA. Preservei espaços finais usados na concatenação e termos como G-Sync, Reflex e Max Frame Rate. Build Release com zero avisos e suíte 922 Core + 502 App. Baseline 126 em 31 arquivos; F42 tem 638 chaves novas e 1.304 no catálogo. Próximo: `RepairView.cs` (8 textos).

`RepairView.cs` extraiu oito avisos de segurança e estado, mantendo a marcação Spectre e os espaços das mensagens concatenadas. Build Release sem avisos e suíte completa 922 Core + 502 App. Baseline 118 em 30 arquivos; F42 tem 646 chaves novas e 1.312 no catálogo. Próximo: `KnownSoftware.cs` (8 textos).

`KnownSoftware.cs` extraiu oito orientações de diagnóstico de clock e temperatura, mantendo os formatos `{0:0}` e espaços finais. Build Release sem avisos; 922 Core + 502 App passaram. Baseline 110 em 29 arquivos; 654 chaves novas na F42, 1.320 no catálogo. Próximo: `TweakCatalog.cs` (8 textos).

`TweakCatalog.cs` extraiu oito mensagens de erro e integridade de schema, preservando IDs e valores dinâmicos. Build Release sem avisos; suíte 922 Core + 502 App. Baseline 103 em 28 arquivos; 662 chaves novas na F42 e 1.328 no catálogo. Próximo: `DebloatSystems.cs` (7 textos).

`DebloatSystems.cs` extraiu sete mensagens de reversão e disponibilidade da Store/winget. Mantive explícita a exigência do backup e a instrução para repetir a reversão. Build Release sem avisos; 922 Core + 502 App passaram. Baseline 96 em 27 arquivos; 669 chaves novas na F42 e 1.335 no catálogo. Próximo: `Compatibility.cs` (7 textos).

`Compatibility.cs` extraiu sete condições e avisos de perfil de hardware/anti-cheat. Os textos não recomendam desativar proteções e deixam claro quando o jogo pode rejeitar um ajuste. Build sem avisos e suíte 922 Core + 502 App. Baseline 88 em 26 arquivos; F42 tem 676 chaves novas e 1.342 no catálogo. Próximo: `Guardian.cs` (7 textos).

`Guardian.cs` extraiu sete mensagens de prioridade e pressão de CPU/RAM/VRAM. Mantive os limites numéricos formatados e os motivos separados por processo. Build Release sem avisos; 922 Core + 502 App passaram. Baseline 81 em 25 arquivos; 683 chaves novas na F42, 1.349 no catálogo. Próximo: `Network.cs` (7 textos).

`Network.cs` extraiu sete alertas de bufferbloat, DNS e perda de pacotes. Preservei a formatação decimal e dei instruções concretas de conexão cabeada e contato com o provedor. Build sem avisos; 922 Core + 502 App passaram. Baseline 74 em 24 arquivos; 690 chaves novas e 1.356 no catálogo. Próximo: `Notebook.cs` (7 textos).

`Notebook.cs` extraiu sete recomendações de MUX/iGPU e uso em tomada. O inglês deixa clara a incerteza do roteamento do painel e não promete ganho de FPS. Build sem avisos; suíte 922 Core + 502 App. Baseline 67 em 23 arquivos; 697 chaves novas e 1.363 no catálogo. Próximo: `Settings.cs` (6 textos).

`Settings.cs` extraiu seis erros de configuração JSON e endpoints. Mantive os nomes exatos das propriedades e o protocolo HTTPS como restrição explícita. Build Release sem avisos; suíte 922 Core + 502 App. Baseline 61 em 22 arquivos; 703 chaves novas e 1.369 no catálogo. Próximo: `MaintenanceService.cs` (5 textos).

`MaintenanceService.cs` extraiu cinco estados de conta, executável, lixeira, driver e DNS. O rótulo da Store mantém o nome NOVAIS boost e não afirma atualização sem medição local. Build sem avisos; 922 Core + 502 App passaram. Baseline 56 em 21 arquivos; 707 chaves novas e 1.373 no catálogo. Próximo: `RepairSystems.cs` (5 textos).

`RepairSystems.cs` extraiu cinco estados de restauração TCP e leitura de BCD. O idioma mantém os nomes técnicos Receive Side Scaling e Receive Window Auto-Tuning. Build Release sem avisos e suíte 922 Core + 502 App. Baseline 51 em 20 arquivos; 712 chaves novas e 1.378 no catálogo. Próximo: `Repairs.cs` (5 textos).

`Repairs.cs` extraiu cinco avisos do reparo de serviços essenciais. Mantive o tipo de início padrão, a origem provável em ferramentas de debloat e a instrução de reiniciar quando aplicável. O compilador exigiu a anotação não nula do nome do serviço; o record já o declara obrigatório. Build Release sem avisos; 922 Core + 502 App passaram. Baseline 46 em 19 arquivos; 717 chaves novas, 1.383 no catálogo. Próximo: `SnapshotManager.cs` (5 textos).

`SnapshotManager.cs` extraiu cinco estados de backup e ponto de restauração, com a distinção entre backup inválido, bloqueio em uso e confirmação do Windows. Build Release sem avisos; 922 Core + 502 App passaram. Baseline 41 em 18 arquivos; 722 chaves novas na F42, 1.388 no catálogo. Próximo: `DefenderExclusions.cs` (4 textos).

`DefenderExclusions.cs` extraiu quatro avisos sobre exclusões do Defender, incluindo o risco de arquivos maliciosos não serem verificados e a proteção contínua no restante do PC. Build Release sem avisos; 922 Core + 502 App passaram. Baseline 37 em 17 arquivos; 726 chaves novas, 1.392 no catálogo. Próximo: `Laboratory.cs` (4 textos).

`Laboratory.cs` extraiu quatro estados do gate de evidências por classe. Ganho em uma única classe não promove ajustes, ruído os retira dos níveis automáticos e uma piora comprovada impede promoção. Build sem avisos; suíte 922 Core + 502 App. Baseline 33 em 16 arquivos; 730 chaves novas e 1.396 no catálogo. Próximo: `AppStorage.cs` (3 textos).

`AppStorage.cs` extraiu três erros de diretório de dados: permissões amplas, redirecionamento/reparse point e ausência de `ProgramData`. O texto indica o requisito de Administradores e SYSTEM sem permitir contornar a verificação. Build Release sem avisos; 922 Core + 502 App passaram. Baseline 30 em 15 arquivos; 733 chaves novas e 1.399 no catálogo. Próximo: `GameConfigFiles.cs` (3 textos).

`GameConfigFiles.cs` extraiu três motivos que impedem a alteração do arquivo do jogo: somente leitura, ausência do arquivo e nenhuma gravação realizada. O en-US mantém o nome da propriedade do Windows e a mensagem não sugere contornar o bloqueio do processo. Build sem avisos; suíte 922 Core + 502 App. Baseline 27 em 14 arquivos; 736 chaves novas e 1.402 no catálogo. Próximo: `NetworkTools.cs` (3 textos).

`NetworkTools.cs` extraiu três mensagens do ajuste de DNS: adaptador ausente, estado restaurável e seleção do servidor mais rápido no teste. O compilador exigiu explicitar o contrato não nulo do adaptador e dos dois endereços DNS na ação; a entrada continua tipada como `string`. Build Release sem avisos; 922 Core + 502 App passaram. Baseline 24 em 13 arquivos; 739 chaves novas e 1.405 no catálogo. Próximo: `Distribution.cs` (3 textos).

`Distribution.cs` extraiu três validações de atualização: host permitido, SHA256 e versão em `latest.json`. As fontes HTTP continuam rejeitadas. Build Release sem avisos; 922 Core + 502 App passaram. Baseline 21 em 12 arquivos; 742 chaves novas na F42 e 1.408 no catálogo. Próximo: `KernelLatency.cs` (3 textos).

`KernelLatency.cs` extraiu três avisos de DPC/ISR e recomendações de drivers e dispositivos USB. Mantive o formato numérico e a unidade µs. Build Release sem avisos; 922 Core + 502 App passaram. Baseline 18 em 11 arquivos; 745 chaves novas e 1.411 no catálogo. Próximo: `Knowledge.cs` (3 textos).

`Knowledge.cs` extraiu três erros de integridade de fontes/arquivos de conhecimento. O diagnóstico mantém o caminho, a linha e o campo em placeholders separados. Build Release sem avisos; suíte 922 Core + 502 App. Baseline 15 em 10 arquivos; 748 chaves novas na F42, 1.414 no catálogo. Próximo: `Benchmark.cs` (2 textos).

`Benchmark.cs` extraiu dois erros da captura PresentMon, incluindo a falta de dados e o prazo esgotado. O en-US mantém o nome da ferramenta e os placeholders do processo e do detalhe retornado. Build sem avisos; 922 Core + 502 App passaram. Baseline 13 em 9 arquivos; 750 chaves novas, 1.416 no catálogo. Próximo: `GuardianSystem.cs` (2 textos).

`GuardianSystem.cs` extraiu as duas partes de uma orientação de exclusão bloqueada pelo Tamper Protection. A mensagem mantém a proteção ativa e encaminha o usuário para a configuração da Segurança do Windows; nenhum bypass é oferecido. Build sem avisos; 922 Core + 502 App passaram. Baseline 11 em 8 arquivos; 752 chaves novas e 1.418 no catálogo. Próximo: `WindowsTasksAndPower.cs` (2 textos).

`WindowsTasksAndPower.cs` extraiu os dois erros de configuração de energia e remoção de plano ativo. A mensagem exige ativar outro plano antes da remoção. Build sem avisos; 922 Core + 502 App passaram. Baseline 9 em 7 arquivos; 754 chaves novas e 1.420 no catálogo. Próximo: `Wmi.cs` (2 textos).

`Wmi.cs` extraiu dois estados da criação do ponto de restauração, mantendo o código hexadecimal e a recomendação de verificar a Proteção do Sistema quando o Windows não confirma um ponto utilizável. Build sem avisos; 922 Core + 502 App passaram. Baseline 7 em 6 arquivos; 756 chaves novas e 1.422 no catálogo. Próximo: `Community.cs` (2 textos).

## 05/12/2026 · BUG-31 · Auditoria de hardware e limites de leitura

O check de cobertura desktop conta os nomes de CPU distintos e os pares fornecedor/ID de dispositivo no catálogo publicado. `CpuCatalogTests` e `GpuCatalogTests` verificam a classificação de cada entrada. O script de desempenho usa a `main` de partida como referência de tamanho, com o mesmo alvo `win-x64` e a mesma compressão nos dois builds.

## 05/12/2026 · BUG-30 · Prazo da leitura de atualizações

Um dos cinco diagnósticos locais levou 31,98 s. A consulta síncrona de atualizações podia acessar o servidor e ficar sem limite de espera no diagnóstico. A consulta agora lê o cache local, desabilita a atualização automática do agente para essa busca e limita a espera do diagnóstico a 2 s. As chamadas que chegam enquanto a busca ainda roda compartilham a mesma operação. `SY-22` preserva o estado desconhecido. [Opções do agente de atualização](https://learn.microsoft.com/en-us/windows/win32/wua_sdk/iupdatesearcher-properties) · [Busca síncrona](https://learn.microsoft.com/en-us/windows/win32/api/wuapi/nf-wuapi-iupdatesearcher-search).

## 05/12/2026 · BUG-28 · Interfaces COM da DXGI

A leitura de `GP-14` encerrava o processo na chamada a `QueryVideoMemoryInfo` neste PC. A implementação agora usa os IIDs e a ordem dos métodos herdados do Windows SDK nas declarações `ComImport`. O teste de leitura valida o orçamento quando o adaptador oferece o contador e a liberação dos objetos COM. [Declarações do Windows SDK](https://github.com/microsoft/win32metadata/blob/main/generation/WinSDK/RecompiledIdlHeaders/shared/dxgi1_4.h) · [QueryVideoMemoryInfo](https://learn.microsoft.com/en-us/windows/win32/api/dxgi1_4/nf-dxgi1_4-idxgiadapter3-queryvideomemoryinfo).

## 05/12/2026 · F41.6 / testes · Serializar testes que alteram o idioma global

As suítes compartilham `Strings.Language` dentro de cada processo. Com xUnit em paralelo, um teste que muda o idioma pode alterar a saída observada por outra classe. No Core, as classes que leem ou alteram esse estado usam a coleção `Language-sensitive` com `DisableParallelization`; no App, entram na coleção `Console`, que já tem a mesma restrição. Os testes continuam ativos e rodam serialmente, evitando resultados dependentes da ordem.

## 05/12/2026 · F41.6 / A21 · Evidência semanal de mutação

O workflow `mutation.yml` publica uma pontuação somente após o Stryker passar pelo limiar de 83%, preserva os demais campos de `docs/audit-evidence.json` e usa o `GITHUB_TOKEN` restrito a `contents: write` e `pull-requests: write` para abrir ou atualizar `automation/mutation-evidence`. Não há segredo pessoal, alteração no PC nem escrita direta na `main`. O atualizador tem `-WhatIf` e testes para score válido, mínimo, log sem score, preservação de dados e caminho sem gravação. A CI e o audit também passam a exigir App ≥ 75%: a medição local foi 77,06% com os 466 testes ativos.

A execução manual mediu 84,28% e gravou a evidência em `automation/mutation-evidence`. O GitHub recusou `createPullRequest` porque a política de criação de PRs por Actions está desabilitada no repositório. A validação da criação automática aguarda autorização para essa configuração. [Execução do Stryker](https://github.com/Victor-Novais/novais-boost/actions/runs/47508965219) · [Configuração do GitHub](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository#preventing-github-actions-from-creating-or-approving-pull-requests).

## 05/12/2026 · F41.5 / A22 · Fontes dos 16 ajustes

Os 16 ajustes sem fonte foram confrontados com documentação primária. As opções e valores que têm apoio oficial receberam `source`; ajustes sem confirmação suficiente saíram dos níveis via `individualOnly` e ficaram `experimental`. O gate A22 agora exige fonte HTTPS em cada ajuste que um nível realmente seleciona; itens experimentais individuais podem continuar sem fonte, mas não são promovidos por evidência coletiva.

| Ajuste | Decisão e evidência oficial |
|---|---|
| `amd-competitive` | Mantido como `documented`; o [índice oficial ADLX 3D](https://gpuopen.com/manuals/adlx/adlx-sdk-references/adlx-interfaces/3d-graphics/) e as páginas de [Chill](https://gpuopen.com/manuals/adlx/adlx-sdk-references/adlx-interfaces/3d-graphics/iadlx3dchill/setenabled/), [Boost](https://gpuopen.com/manuals/adlx/adlx-sdk-references/adlx-interfaces/3d-graphics/iadlx3dboost/setenabled/), [Enhanced Sync](https://gpuopen.com/manuals/adlx/adlx-sdk-references/adlx-interfaces/3d-graphics/iadlx3denhancedsync/setenabled/) e [Anti-Lag](https://gpuopen.com/manuals/adlx/adlx-sdk-references/adlx-interfaces/3d-graphics/iadlx3dantilag/setenabled/) documentam os controles. Isso não afirma ganho medido. |
| `fast-startup-off` | Mantido no nível. O [ADMX WinInit CSP](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-admx-wininit) mapeia a política de Inicialização Rápida ao valor `HiberbootEnabled`; a página de [Fast Startup](https://learn.microsoft.com/en-us/troubleshoot/windows-client/setup-upgrade-and-drivers/fast-startup-causes-system-hibernation-shutdown-fail) explica a sessão de kernel hibernada. A descrição agora informa que o boot pode demorar mais. |
| `game-mode` | Mantido no nível e limitado ao `AutoGameModeEnabled`, que a [referência oficial de configurações do Windows 11](https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-windows-11) identifica como o toggle de Modo de Jogo. Removido `AllowAutoGameMode`, que não aparece nessa referência. |
| `memory-compression-off` | A documentação do cmdlet [Disable-MMAgent](https://learn.microsoft.com/en-us/powershell/module/mmagent/disable-mmagent?view=windowsserver2025-ps) confirma que existe controle para compressão. Continua `experimental` e `individualOnly`: não há evidência de ganho geral. |
| `mpo-off` | `OverlayTestMode=5` não tem documentação primária encontrada; permanece `experimental` e `individualOnly`. |
| `nvidia-power-max` | A [ajuda oficial do Painel NVIDIA](https://www.nvidia.com/content/Control-Panel-Help/vLatest/en-us/mergedProjects/nv3D/Manage_3D_Settings_%28reference%29.htm) descreve a opção visual de energia, mas não mapeia o `settingId` NVAPI usado pelo catálogo. Sem comprovação do valor numérico, sai dos níveis e fica `experimental`/`individualOnly`. |
| `nvidia-texture-performance` | A mesma [referência NVIDIA](https://www.nvidia.com/content/Control-Panel-Help/vLatest/en-us/mergedProjects/nv3D/Manage_3D_Settings_%28reference%29.htm) descreve qualidade/desempenho do filtro, mas não confirma o `settingId` e o número gravados. Sai dos níveis e fica `experimental`/`individualOnly`. |
| `power-throttling-off` | Mantido no nível. O [ADMX Power CSP](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-admx-power) documenta `PowerThrottlingTurnOff` e o valor `PowerThrottlingOff=1`. |
| `priority-separation` | `Win32PrioritySeparation=0x26` não tem fonte primária para esse número; permanece `experimental` e `individualOnly`. |
| `search-indexing-off` | A documentação de [Windows Search](https://learn.microsoft.com/en-us/troubleshoot/windows-client/shell-experience/windows-search-performance-issues) recomenda WSearch em execução e Automatic (Delayed Start). O ajuste contradiz essa configuração padrão, então virou `experimental` e `individualOnly`; a descrição explicita a perda de pesquisa indexada. |
| `sysmain-off` | A [orientação oficial sobre serviços](https://learn.microsoft.com/en-us/windows/iot/iot-enterprise/optimize/services) diz que SysMain mantém/melhora o desempenho e não orienta desativá-lo. Continua `experimental` e `individualOnly`. |
| `telemetry-services` | A [orientação Microsoft sobre serviços](https://learn.microsoft.com/en-us/windows-server/security/windows-services/security-guidelines-for-disabling-system-services-in-windows-server) dá contexto de DiagTrack/dmwappushservice e avisa sobre dependências; a [documentação de Intune](https://learn.microsoft.com/en-us/troubleshoot/mem/intune/device-management/cannot-sync-windows-10-devices) confirma que desativar dmwappushservice impede sincronização MDM. Saiu dos níveis, ficou `experimental`/`individualOnly` e o risco foi corrigido. |
| `telemetry-tasks` | Não foi encontrada documentação oficial que valide desativar em conjunto os seis caminhos de tarefas do catálogo. Continua `experimental` e `individualOnly`. |
| `unused-services` | A orientação oficial de [Windows IoT services](https://learn.microsoft.com/en-us/windows/iot/iot-enterprise/optimize/services) permite desativar alguns desses serviços nessa edição, mas não generaliza a recomendação para o Windows de consumidor. Ficou `experimental`/`individualOnly`; `RemoteRegistry` foi removido porque a Microsoft diz que não é recomendado desativá-lo. |
| `visual-transparency` | Mantido no nível; a [referência oficial de configurações comuns do Windows](https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-common) identifica `EnableTransparency` como o toggle dos efeitos de transparência. |
| `xbox-services-manual` | Mantido no nível com [SystemServices CSP](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-systemservices) como fonte. O ajuste só aceita `Manual` como estado já satisfeito; serviço `Disabled` agora é restaurado para inicialização sob demanda. |

## 05/12/2026 · F41.4 / BUG-25 · Escopo e limite da mutação

O relatório semanal anterior não mutava `Distribution`, `Community`, `GuidedSetup`, `Explain` nem `DiagnosticHtml`, embora a F41.4 exija testes dessas áreas. O filtro do Stryker agora inclui esses cinco arquivos Core, mantém os alvos críticos anteriores e falha abaixo de 83%; nenhum código ou teste é excluído da pontuação por causa desta correção. Os testes acrescentados cobrem payload sem hardware, limites da evidência coletiva, termos, compatibilidade explicada, relatórios HTML e ramos de segurança da distribuição.

## 04/12/2026 · F30.16 · Oito reparos novos (15 no total)

Cada reparo só age em valor fora do padrão e tem fonte oficial: bcdedit /set (testsigning, nointegritychecks, disableelamdrivers, numproc, maxproc, onecpu, truncatememory, removememory, nx), as políticas do SmartScreen, do Firewall e da Segurança do Windows conferidas nos ADMX instalados, o EnableLUA do UAC e as tarefas ScheduledDefrag e do Defender. A política de firewall cobre só os perfis de domínio e padrão porque o ADMX do Windows não traz o perfil público. `BcdAction` ganhou `accept` para deixar como está um valor válido (por exemplo `nx OptOut` ou `testsigning No`). Todos os textos usam chaves de idioma. O PC de empresa não é alvo: a F29 já o deixa somente leitura.

## 04/12/2026 · F30.15 · Políticas individuais de privacidade

Os valores de App Privacy foram conferidos no AppPrivacy.admx instalado e no Policy CSP. Clipboard, Pesquisa, Spotlight e Edge seguem a política documentada de cada recurso. Os ajustes novos são individuais para que a pessoa revise separadamente cada permissão. A compatibilidade bloqueia edições ausentes ou desconhecidas. Os itens do O&O sem equivalência confirmada estão registrados na tabela de privacidade. [Microsoft Privacy CSP](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-privacy) · [Microsoft Experience CSP](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-experience) · [Políticas do Edge](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies) · [Tabela de equivalências](PRIVACIDADE-AJUSTES.md)

## 04/12/2026 · F30.14 · Otimização confirmada

`--otimizar` simula Game Mode e as recomendações compatíveis dos perfis de hardware até o nível competitivo. A seleção exige evidência no catálogo e usa as mesmas exclusões e verificações do menu. `--confirmar` usa o motor de backup e protege alterações que pedem reinício. O relatório registra a detecção antes e depois, os ajustes aplicados e a verificação por releitura. A prova de desempenho continua no fluxo A/B, que possui controle de cenário e de rodadas.

`--jogo <id>` mostra o guia e tem o mesmo portão de versão do menu. A edição de arquivos exige `--confirmar`. O cálculo de cap usa a frequência detectada com VRR informado por `--vrr`.

## 04/12/2026 · F30.13 e F26.8 · Referências de drivers

O assistente usa a versão do `Win32_VideoController` e compara com a edição publicada conferida na data do catálogo. A comparação exige família conhecida no desktop com Windows 11. Notebooks e famílias sem referência compatível recebem o seletor oficial. A referência registra a fonte, a data e o guia de instalação limpa. [NVIDIA 621.47](https://www.nvidia.com/en-us/geforce/drivers/details/288950/) · [AMD 26.11.2](https://www.amd.com/en/resources/support-articles/release-notes/RN-RAD-WIN-26-11-2.html) · [Intel 32.0.101.9175](https://www.intel.com/content/www/us/en/download/785597/932449/intel-arc-graphics-windows.html)

`data/driver-hints.json` identifica famílias de drivers recorrentes e vincula cada orientação à documentação do componente. A identificação pelo nome do módulo ajuda a escolher o próximo teste. A medição cruzada de máximos é feita pela coluna `max_us` do roteiro do laboratório. [Microsoft WPA](https://learn.microsoft.com/en-us/windows-hardware/test/wpt/cpu-analysis) · [Resplendence LatencyMon](https://www.resplendence.com/latencymon_using)

## 04/12/2026 · F30.12 · Assistente de BIOS

`data/bios-paths.json` usa exemplos dos manuais por fabricante e chipset. O assistente só seleciona caminhos quando reconhece um fabricante e uma plataforma no modelo SMBIOS. Os menus variam conforme a versão da BIOS e o modelo. O assistente mostra o caminho e a fonte para conferência manual. [ASUS](https://www.asus.com/uk/support/faq/1042256/) · [MSI](https://www.msi.com/Landing/msi-click-bios-intel-amd-motherboard) · [Gigabyte](https://download.gigabyte.com/FileList/Manual/mb_manual_intel800-bios_e_v2.pdf) · [ASRock](https://download.asrock.com/Manual/Software/Intel%20Z890/Software_BIOS%20Setup%20Guide_English.pdf)

## 04/12/2026 · F30.10 e F30.11 · Guias e versão dos presets

O catálogo oferece guias para os 12 jogos do plano, com URL oficial por jogo em `data/games.json`. Black Ops 7 tem guia beta por título. Valorant, Overwatch 2 e LoL têm instruções pelo menu do jogo. [Riot](https://playvalorant.com/en-gb/news/game-updates/valorant-patch-notes-1-01/) · [Blizzard](https://overwatch.blizzard.com/en-us/news/24173128/) · [Activision](https://support.activision.com/no/black-ops-7/articles/pc-system-requirements-for-black-ops-7)

Os quatro presets de arquivo são candidatos. Editar configuração requer a versão de arquivo de quatro componentes no `testedVersion` e a mesma versão em todas as instalações detectadas do título. Versão ausente, corrompida, vazia ou divergente mantém o guia disponível. Para preencher `testedVersion`, o Portão V exige aplicar e reverter em jogo real e comparar os bytes. Limite calculado por `FrameCap.For` é usado quando o preset conhece a chave do arquivo. Reflex e Anti-Lag são orientados pelo menu quando a chave do título segue sem documentação pública. [NVIDIA sobre Reflex no CS2](https://www.nvidia.com/en-us/geforce/news/counter-strike-2-released-featuring-nvidia-reflex/) · [Epic sobre o limite no Fortnite](https://www.epicgames.com/help/c-34254770/c-38015632/a17266354)

## 04/12/2026 · F32 · Base coletiva e idioma (código)

- **Sem deploy:** o Worker ganhou testes que rodam em Node com um D1 de mentira (`backend/test/worker.test.js`) e um job `backend` na CI. Nada foi publicado: ⛔ P-07 (conta Cloudflare).
- **Promoção sem rodada pior:** `worse` conta os resultados com veredito `Worse`. Basta um para o ajuste não ser promovido pela base coletiva, como pede o plano (N ≥ 30, IC acima de zero, sem `Worse`). Respostas sem o campo contam como zero.
- **Painel público:** a classe de hardware é o par de fabricantes (por exemplo, "AMD CPU + NVIDIA GPU"). O painel nunca mostra modelo de CPU ou GPU, e ajustes com menos de 3 resultados na classe não aparecem.
- **Idioma:** a extração total de textos (F32.5) **não terminou**. O teste `HardcodedTextTests` conta 778 literais em português visíveis em 57 arquivos e só deixa o número descer. O que falta é trabalho mecânico de extração arquivo por arquivo, e a revisão humana do inglês é P-10.

## 04/12/2026 · F31 · Distribuição confiável (código)

- **Sem publicar:** o workflow `release.yml` nunca rodou. Ele só roda em tag `v*` e recusa publicar sem assinatura Authenticode válida, então sem o certificado (P-05) nenhuma release sai por engano.
- **`latest.json` não ganha campos:** as versões instaladas rejeitam campos desconhecidos (`UpdateManifest` + `JsonOptions`). A interface gráfica fica em `latest-gui.json`, com o mesmo formato.
- **Host do manifesto:** `updates.manifestUrl` muda o endereço do `latest.json` e o host dele passa a valer também para o download. Um manifesto nunca manda baixar de um host que o usuário não escolheu; sem a configuração só vale `github.com`.
- **Troca com rollback:** se mover o exe novo para o lugar falhar, o exe anterior volta e o erro é mostrado. Antes, uma falha nesse ponto deixava o usuário sem exe.
- **Licença:** enquanto P-04 não decide, os manifestos dizem `Proprietary` em vez de inventar uma licença.
- **SBOM reproduzível:** a data vem do commit e o número de série do hash do exe, então a mesma versão gera o mesmo arquivo.

## 04/12/2026 · F39 · Experiência e transparência

- **Assistente:** os passos revisar e aplicar viram uma só pergunta (`ConsoleUi.ApplyRecommended`), porque a lista com a simulação já fica
  na tela e as três decisões do plano são: termo, aplicar e provar. O nível recomendado é o seguro, válido em qualquer PC. O fim do
  assistente grava `guidedSetupDone` mesmo quando o usuário recusa, para não insistir; `--assistente` repete.
- **Fontes oficiais:** 28 ajustes ganharam `source` depois de `curl` com HTTP 200 em cada URL (Microsoft Learn e blogs oficiais de
  DirectX). Os 16 restantes seguem sem fonte porque não há página oficial que descreva o valor alterado; o teste `ExplainTests` impede
  que esse número cresça.
- **Paridade da GUI:** as telas somente leitura mostram a mesma saída do terminal, desenhada em texto (`ScreenCapture`), em vez de
  reescrever cada tela em Avalonia. Jogos, Guardian, Cronogramas, Benchmark, Backups, Rede e Configurações dependem de teste em andamento
  ou de respostas digitadas e abrem no terminal com um clique (`GuiScreens`, `GuiAccess.Terminal`). Reescrevê-las em XAML fica como
  melhoria de interface, fora do código desta fase.
- **Acessibilidade:** `Accessibility.Mark` junta glifo e palavra (✓ OK, ● INFO, ▲ ATENÇÃO, ✗ CRÍTICO). A conferência com leitor de tela e
  NVDA fica no Portão V.
- **Relatório:** o HTML continua sem scripts nem recursos externos. O único endereço é o link clicável para `docs/RESULTADOS.md`.

## 04/12/2026 · Q1 · Ajustes experimentais nos níveis

A seleção de nível exige evidência no catálogo. Os resultados de uma máquina aparecem em Ajustes individuais e podem retirar de um nível um ajuste que piorou o desempenho. Os agregados coletivos também podem indicar piora na ausência de um resultado local. A promoção por evidência coletiva fica na F32. Os oito ajustes foram revisados com este critério:

| Ajuste | Motivo para manter experimental |
|---|---|
| `memory-compression-off` | O comando é documentado, mas a recomendação generalizada para desktops com 32 GB depende de medição. [Microsoft Disable-MMAgent](https://learn.microsoft.com/en-us/powershell/module/mmagent/disable-mmagent) |
| `mmcss-games-task` | A descrição do MMCSS registra que o Windows ignora GPU Priority e SFIO Priority e interpreta Priority como 2 com categoria High. [Microsoft MMCSS](https://learn.microsoft.com/en-us/windows/win32/procthread/multimedia-class-scheduler-service) |
| `mpo-off` | A orientação é específica para sintomas de imagem com drivers NVIDIA. [NVIDIA KB 5157](https://nvidia.custhelp.com/app/answers/detail/a_id/5157) |
| `msi-mode-other` | A documentação indica o INF do driver para habilitar MSI e não valida forçar o valor em controladores USB/HDC de forma abrangente. [Microsoft WDK](https://learn.microsoft.com/en-us/windows-hardware/drivers/kernel/enabling-message-signaled-interrupts-in-the-registry) |
| `priority-separation` | A prioridade de primeiro plano é documentada. O valor 0x26 como melhoria sobre o padrão do Windows cliente exige medição. [Microsoft Priority Boosts](https://learn.microsoft.com/en-us/windows/win32/procthread/priority-boosts) |
| `sysmain-off` | A orientação para VDI descreve um cenário distinto de um PC para jogos. [Microsoft VDI](https://learn.microsoft.com/en-us/windows-server/remote/remote-desktop-services/remote-desktop-services-vdi-optimize-configuration) |
| `timer-resolution` | A referência pública explica a API por processo e o comportamento em segundo plano no Windows 11. A chave usada pelo ajuste segue sem confirmação oficial. [Microsoft timeBeginPeriod](https://learn.microsoft.com/en-us/windows/win32/api/timeapi/nf-timeapi-timebeginperiod) |
| `windows-suggestions` | As políticas públicas para sugestões usam CloudContent e variam por edição. As chaves ContentDeliveryManager do ajuste seguem sem confirmação oficial. [Microsoft Experience CSP](https://learn.microsoft.com/windows/client-management/mdm/policy-csp-experience) |

## Catálogo de CPUs da F28.7

O catálogo contém 633 modelos distintos. Cada grupo registra a fonte, os gráficos integrados esperados e uma referência ao checklist de BIOS traduzido. As classes híbridas da Intel vêm das colunas de núcleos de desempenho e de eficiência. Na AMD, os modelos com núcleos compactos e as variantes X3D têm grupos próprios. A topologia nominal ajuda a interpretar o diagnóstico. Decisões de afinidade e energia continuam usando a topologia medida pelo Windows.

- 510 Intel, a partir das tabelas oficiais de [desktop](https://www.intel.com/content/www/us/en/support/articles/000005505/processors.html) e [notebooks](https://www.intel.com/content/www/us/en/support/articles/000028083/processors.html). Os pacotes Intel Core com Optane foram omitidos porque repetem o processador. SHA256 das planilhas consultadas em 03/12/2026: desktop `a0ac9741766e453f7a90251a095dac35b506fe8fc3a92a5669b111d64d9720c9`, notebook `c720cde7155032f0b6d55a992c79d595ef770784e0d93a7ebb0811a147b741d2`.
- 104 AMD, com os anúncios de cada família e os guias de [desktop](https://www.amd.com/en/products/processors/desktops/ryzen.html) e [notebook](https://www.amd.com/content/dam/amd/en/documents/partner-hub/ryzen/ryzen-consumer-master-quick-reference-competitive.pdf).
- 19 Qualcomm, a partir do [comparativo de modelos Snapdragon X](https://www.qualcomm.com/laptops/products/snapdragon-x-elite). Os testes incluem números de peça com e sem hífens.

## Catálogo PCI de GPUs da F28.4 e F28.8

O diagnóstico usa o prefixo PCI definido pela Microsoft, guarda somente o par fabricante/dispositivo e classifica 550 pares (144 AMD, 176 NVIDIA e 230 Intel). O par tem prioridade sobre o nome do driver. Um par desconhecido fica sem classificação e sem recomendações de GPU dedicadas. O catálogo descreve capacidades publicadas. Driver, Windows, VBIOS e placa-mãe podem limitar a disponibilidade no equipamento. [Formato dos IDs PCI no Windows](https://learn.microsoft.com/en-us/windows-hardware/drivers/install/identifiers-for-pci-devices).

- AMD: IDs das tabelas dos drivers [AMDGPU do Linux 6.18](https://github.com/torvalds/linux/blob/v6.18/drivers/gpu/drm/amd/amdgpu/amdgpu_drv.c) e [AMDGPU do OpenBSD](https://github.com/openbsd/src/blob/master/sys/dev/pci/drm/amd/amdgpu/amdgpu_devlist.h). HAGS segue as notas [23.12.1](https://www.amd.com/en/resources/support-articles/release-notes/RN-RAD-WIN-23-12-1.html) e [24.1.1](https://www.amd.com/en/resources/support-articles/release-notes/RN-RAD-WIN-24-1-1.html). As famílias RX 5000 em diante têm suporte documentado a [Smart Access Memory](https://www.amd.com/en/gaming/desktops/ryzen-radeon-platforms.html). AV1 segue as tabelas de [vídeo Radeon](https://www.amd.com/en/products/graphics/radeon-for-creators/video-editing.html) e as capacidades descritas na [referência RDNA 4](https://www.amd.com/content/dam/amd/en/documents/partner-hub/radeon/amd-rdna-4-quick-reference-guide.pdf).
- Intel: IDs do [driver gráfico do Linux 6.18](https://github.com/torvalds/linux/blob/v6.18/include/drm/intel/pciids.h). As séries Arc A e B têm [AV1](https://www.intel.com/content/www/us/en/support/articles/000098345/graphics.html) e [ReBAR](https://www.intel.com/content/www/us/en/support/articles/000091128/graphics/intel-arc-discrete-graphics-family.html). HAGS é confirmado para a série B em Windows 11 22H2 ou mais novo. [Nota de suporte HAGS da Intel](https://www.intel.com/content/www/us/en/support/articles/000056788/graphics.html).
- NVIDIA: IDs GeForce do [driver 580.95.05](https://download.nvidia.com/XFree86/Linux-x86_64/580.95.05/README/supportedchips.html). As famílias RTX 30, 40 e 50 estão na política de HAGS e ReBAR. Os guias de vídeo distinguem AV1 para [decodificação](https://docs.nvidia.com/video-technologies/video-codec-sdk/13.0/nvdec-application-note/index.html) e [codificação](https://docs.nvidia.com/video-technologies/video-codec-sdk/13.0/nvenc-application-note/index.html).

## Registro

| Data | Fase | Decisão | Motivo |
|---|---|---|---|
| 03/12/2026 | F28.6/F28.10 | Manter a matriz por título, edição e data da atualização | Apex migrou de EAC para Javelin em 29/09/2026. Os modos de Black Ops 7 têm regras diferentes de Warzone e Modern Warfare 4. Fortnite exige as três proteções nos torneios; Battlefield 6 distingue HVCI/VBS compatíveis de ativação exigida. O Guardian usa a matriz para classificar jogos protegidos. `scripts/check-anticheat.py` aponta as linhas vencidas no workflow mensal e só uma conferência humana altera a data. [EA Apex](https://www.ea.com/games/apex-legends/apex-legends/news/javelin-anticheat-announcement) · [Activision](https://support.activision.com/articles/trusted-platform-module-and-secure-boot/) · [Riot](https://support.riotgames.com/en-us/riot/performance/vanguard-security-requirements) · [Epic Games](https://www.fortnite.com/competitive/rules-guidelines/rules-library/new-fortnite-anti-cheat-pc-requirements-and-latest-legal-action) · [EA Battlefield](https://www.ea.com/games/battlefield/redsec/news/battlefield-6-anticheat-update-season-4). |
| 03/12/2026 | F28.5/F28.9 | Ler pelo ADLX 2.0 e IGCL 1.1 com checagem de versão e disponibilidade | ADLX lê a amostra recente do histórico. A temperatura de VRAM vem de `IADLXGPUMetrics1` e os milivolts são convertidos para volts. IGCL usa consultas somente leitura e calcula potência e atividade pela diferença entre duas amostras. O catálogo contém os quatro controles individuais confirmados no ADLX. A escrita aguarda a Radeon do P-03. O modo agregado HYPR-RX continua como orientação, pois o SDK consultado não publica um controle para ele. [ADLX v2.0](https://github.com/GPUOpen-LibrariesAndSDKs/ADLX/tree/v2.0) · [IGCL 1.1](https://github.com/intel/drivers.gpu.control-library/blob/1db55c364b15649427a71a05d950ab9c1eaf9a07/include/igcl_api.h). |
| 03/12/2026 | F28.3/F28.11 | Limitar a otimização ao nível 1 quando não há identificação da CPU ou de alguma GPU | O diagnóstico registra as leituras disponíveis e informa qual identificação faltou em `pc.coverage`. A simulação informa o nível efetivo e o motor reaplica o limite antes de qualquer escrita. O relatório do doctor leva nomes e pares PCI sem a parte do ID de instância. |
| 03/12/2026 | F33 | Manter o aplicativo sem driver de kernel próprio | APIs do Windows e dos fabricantes reduzem dependências de segurança e compatibilidade com anti-cheat. |
| 03/12/2026 | F33 | Guardian usa AboveNormal por padrão | High é opcional. A prioridade padrão deixa espaço para áudio, streaming e tarefas do sistema. |
| 03/12/2026 | F33 | Low Latency Mode fica fora do catálogo NVIDIA | A integração exige confirmação do identificador e dos valores aplicáveis. Os jogos compatíveis têm orientação para Reflex. |
| 03/12/2026 | F33 | Overwatch 2 segue como guia | Preservar os arquivos controlados pelo jogo até existir um formato de configuração validado. |
| 03/12/2026 | BUG-01 | Vestígios genéricos não atribuem marca | Uma afinidade forçada ou um reparo sugerido pode ter origem manual. A associação com um fabricante exige um nome listado. |
| 03/12/2026 | BUG-01 | O resumo de vestígios lista nomes de otimizadores e só conta afinidades e reparos sem origem conhecida | Nomes de dispositivos e de reparos no título faziam parecer que eram programas otimizadores. O detalhe do achado continua listando cada vestígio com a origem. |
| 03/12/2026 | BUG-07 | "O que mudou" compara título e gravidade, não o detalhe | O detalhe traz leituras ao vivo (GB livres, temperaturas) e marcava mudança a cada execução. |
| 03/12/2026 | BUG-05 | As médias existentes continuam no veredito A/B e nas evidências antigas | Os percentis aparecem em métricas próprias. Arquivos antigos continuam legíveis, com percentis ausentes quando a captura não os contém. |
| 03/12/2026 | BUG-06 | Classificar gravidade pela distância ao limiar efetivo | Isso aplica a mesma escala de gravidade com medianas e mínimos configurados diferentes. |
| 03/12/2026 | BUG-07 | Histórico por contexto da conta | Diagnósticos sem elevação salvam só nota e achados em `%LOCALAPPDATA%`. Diagnósticos elevados e tarefas usam a pasta de relatórios protegida. |
| 03/12/2026 | F33.6 | CA1716 desativada em `SystemInterfaces.cs` | Preservar os nomes `Get`, `Set` e `Error` dos contratos C# existentes. |
| 03/12/2026 | F33.6 | CA1720 desativada em `TweakDefinition.cs` | `RegistryValueType.String` reflete o tipo nativo e o nome gravado no catálogo e em backups. |
| 03/12/2026 | F33.6 | CA1861 desativada nos testes | Arrays locais deixam o dado de cada cenário visível e independente. A regra continua ativa no código de produção. |
| 03/12/2026 | F33.7 | Medir todas as linhas da App e do Core instrumentadas pelo Coverlet | A CI publica o relatório mesmo quando o mínimo falha. A cobertura da App inclui os caminhos de UI e integração com Windows. |
| 03/12/2026 | F33.8 | Medir `BenchmarkSession` em `Performance.cs` | O arquivo reúne a análise de frames e as estatísticas da sessão. A seleção de arquivos é a mesma na linha de base e na medição final. |
| 03/12/2026 | F33.9 | Recusar configurações ambíguas ou valores que alteram a estrutura | JSON com chaves repetidas, números não finitos e valores que introduzem outro comando falham antes da escrita. |
| 03/12/2026 | BUG-13 | Classificar mitigações da CPU desativadas na categoria Windows | A origem é uma política do Windows, como no achado sobre HVCI. A penalidade vem do aviso próprio. O resumo de vestígios só perde pontos quando também há outro vestígio. |
| 03/12/2026 | F33.11 | Rodar o Stryker a cada push no branch de fechamento | O GitHub exige que `mutation.yml` esteja no branch padrão para aceitar `workflow_dispatch`. O push permite verificar o mesmo job no branch enquanto a execução manual aguarda a presença do workflow na `main`. |
| 03/12/2026 | F34.1 | Registrar o estado atual e os estados previstos de cada métrica | A métrica fica `declared` até existir um coletor ligado ao motor. `targetStates` conserva as fontes condicionais e as alternativas previstas no Apêndice A. |
| 03/12/2026 | F34.4 | Usar consultas PDH com nomes de contador em inglês | `PdhAddEnglishCounterW` é independente do idioma do Windows. A sessão coleta uma amostra inicial e aceita apenas valores formatados com estado válido. `PDH_FMT_NOCAP100` conserva uso da CPU acima de 100% em turbo. [Registro dos contadores](https://learn.microsoft.com/en-us/windows/win32/api/pdh/nf-pdh-pdhaddenglishcounterw) · [Formatação de amostras](https://learn.microsoft.com/en-us/windows/win32/api/pdh/nf-pdh-pdhgetformattedcountervalue) · [Contadores de CPU](https://learn.microsoft.com/en-us/windows/win32/perfctrs/using-the-perflib-functions-to-consume-counter-data). |
| 03/12/2026 | F34.5 | Leitura ausente vira `Unavailable` com valor nulo | Zero é um valor válido (0% de perda, 0 erros SMART). Gravar zero no lugar de "não li" esconderia falhas de leitura. |
| 03/12/2026 | F34.5 | `SY-20` usa o Windows Security Center (`root\SecurityCenter2`) | É a mesma fonte do `--doctor`, responde em milissegundos sem administrador e inclui o Microsoft Defender. O estado ligado/desligado (`productState`) não é documentado pela Microsoft e fica fora. |
| 03/12/2026 | F34.8 | `MetricCollectors` no Core é a lista oficial de quem publica cada métrica `native` | O teste `MetricCatalogIsComplete` compara essa lista com `data/metrics.json` nos dois sentidos, e cada teste de coletor confere que ele só emite os IDs registrados. |
| 03/12/2026 | F34.7 | `--monitor` sem saída JSON e com CSV gravado leitura a leitura | Um painel contínuo não tem um documento final. O CSV recebe cada leitura nova na hora, sem depender do tamanho do buffer em memória. |
| 03/12/2026 | F34.9 | Telemetria no JSON do diagnóstico e no HTML do benchmark | O diagnóstico ainda não tem relatório HTML. Criar um é tarefa de interface da F39. |
| 03/12/2026 | F35.1 | Nomes de coluna tirados do código do PresentMon v2.6.0, não do README | O README lista `DisplayLatency` e `DisplayedTime`, mas o `CsvOutput.cpp` só grava essas colunas com `--v2_metrics`. No modo padrão, a exibição vem de `MsUntilDisplayed`. [CsvOutput.cpp v2.6.0](https://github.com/GameTechDev/PresentMon/blob/v2.6.0/PresentMon/CsvOutput.cpp) |
| 03/12/2026 | BUG-14 | Passar `--track_pc_latency` e `--track_frame_type` em toda captura | Sem as opções, a 2.6 não grava `MsPCLatency` nem `FrameType`. Em jogos sem marcadores, as colunas vêm com NA e a métrica fica indisponível. [CommandLine.cpp v2.6.0](https://github.com/GameTechDev/PresentMon/blob/v2.6.0/PresentMon/CommandLine.cpp) |
| 03/12/2026 | F35.6 | Latência até a tela = `MsCPUBusy + MsUntilDisplayed` no modo padrão | É a mesma origem (início do quadro na CPU) da coluna `DisplayLatency` do modo v2, sem trocar o formato do CSV usado pelo benchmark. |
| 03/12/2026 | F35.5 | Fila de render = `MsGPULatency`; alerta com 2 quadros ou mais | Mede quanto o quadro espera para a GPU começar. Com 2 quadros de fila, a entrada envelhece pelo menos dois tempos de quadro antes do render. |
| 03/12/2026 | F35.7 | `bInterval` pelo hub, como o USBView | `IOCTL_USB_GET_NODE_CONNECTION_INFORMATION_EX` lê o descritor sem driver próprio. É a taxa que o host pede ao aparelho; o Raw Input continua medindo o que o mouse entrega. [USBView](https://github.com/microsoft/Windows-driver-samples/tree/main/usb/usbview) |
| 03/12/2026 | F35.8 | Agendamento por reservatório fixo de 200 mil atrasos | `CSwitch` gera dezenas de milhares de eventos por segundo. O reservatório (algoritmo R, semente fixa) mantém memória limitada e percentis estáveis. A média e o máximo são exatos. |
| 03/12/2026 | F35.9 | LT-09 por driver (`USBXHCI.SYS`), não por controlador | O ETW atribui DPC/ISR pelo endereço da rotina, que é a mesma para todos os controladores do mesmo driver. |
| 03/12/2026 | BUG-15 | Fechar uma fonte de telemetria só depois de 3 amostras lentas seguidas | No `--monitor` real de 10 min, uma amostra lenta isolada desligava o PDH aos 97 s. Com a regra, as 3 fontes ficaram ativas até o fim e a memória estabilizou em 55 MB. |
| 03/12/2026 | F28.2 | Cobrir gerações de CPU com perfis orientativos, sem aplicar afinidade ou overclock pelo nome | Foram incluídos perfis para Ryzen Zen 1–3, gerações Intel Core 6–11, Ryzen móvel e APUs, Ryzen AI 300, Core Ultra móvel 100/200 e Snapdragon X. Nomes, recomendações e checklist de BIOS novos usam `Strings.T` em pt-BR/en-US; orientações de notebook apontam para o OEM. A lista Intel usa o [comparativo oficial desktop](https://cdrdv2.intel.com/v1/dl/getContent/841923?fileName=Intel-Core-Desktop-Boxed-Processors-Comparison-Chart.xlsx) e o [comparativo oficial mobile](https://cdrdv2.intel.com/v1/dl/getContent/843334?fileName=Intel-Core-Comparison.xlsx). Referências AMD: [Ryzen 1000](https://ir.amd.com/news-events/press-releases/detail/753/amd-ryzentm-7-desktop-processors-featuring-record-breaking-overclocking-performance-available-worldwide-today), [Ryzen 3000](https://ir.amd.com/news-events/press-releases/detail/899/amd-unleashes-ultimate-pc-gaming-platform-with-worldwide-availability-of-amd-radeon-rx-5700-series-graphics-cards-and-amd-ryzen-3000-series-desktop-processors), [Ryzen 8000G](https://www.amd.com/en/partner/articles/ryzen-8000G-series-processors.html), [Ryzen AI 300](https://www.amd.com/content/dam/amd/en/documents/partner-hub/ryzen/ryzen-consumer-master-quick-reference-competitive.pdf) e [Snapdragon X](https://www.qualcomm.com/laptops/products/snapdragon-x-elite). |

## Verificação local da F33 em 03/12/2026

Linha de base da `main` em `8fcaa5c`, com .NET SDK 10.0.404. A cobertura usa as mesmas inclusões de módulo do Coverlet nos dois pontos. O Stryker.NET 5.2.0 mede os arquivos configurados em `tests/NovaisBoost.Tests/stryker-config.json`.

| Medida | Base | F33 | Meta |
|---|---:|---:|---:|
| Testes Core / App | 412 / 75 | 547 / 93 | Todos aprovados |
| Avisos na compilação Release | 0 | 0 | 0 |
| Linhas Core | 92,00% | 91,99% | ≥ 90% |
| Linhas App | 7,51% | 40,79% | ≥ 70% |
| Mutação do Core crítico | 58,05% | 83,61% | ≥ 75% |
| Primeira execução de `--doctor --json` | 5,394 s | 1,658 s | < 3 s neste PC |

Nas três repetições após a primeira execução, a mediana passou de 0,619 s para 1,561 s. A checagem final do executável registrou 1,319 s. A coleta passou a incluir os vestígios do Modo Reparar. Em ambos os relatórios finais, `SilvaBoostFps` aparece como vestígio de plano de energia. O diagnóstico repetido mostrou nota 54 e variação zero.

Os arquivos dessa medição estão em `artifacts/f33-baseline` e `artifacts/f33-after`. O `actionlint` 1.7.12 validou os workflows.

## Fechamento de código da F33 em 03/12/2026

O ponto de partida é `ed1c260`. As medições locais e hospedadas de cobertura usam Release e o mesmo filtro de módulo do Coverlet. A App inclui o código gerado. O levantamento inicial das linhas descobertas está em `artifacts/f33-close/coverage-before.txt`.

| Medida | Antes | Depois |
|---|---:|---:|
| Testes locais aprovados (Core / App) | 550 / 93 | 555 / 232 |
| Avisos no build Release com `-warnaserror` | 0 | 0 |
| Linhas do Core local | 92,59% | 92,48% |
| Linhas da App local | 40,79% | 75,24% |
| Linhas Core / App em `windows-2022` | — | 92,48% / 70,39% |
| Linhas Core / App em `windows-2025` | — | 92,48% / 70,35% |
| Linhas Core em `ubuntu-latest` | — | 92,59% |
| Duração total da CI hospedada | — | 1 min 45 s |
| Mutação do Core crítico local | 83,61% | 83,57% |
| Mutação do Core crítico hospedada | — | 83,57% |
| `--doctor --json` neste PC | 1,319 s | 1,422 s |

A CI do commit `6fb932d` passou nos três runners e no smoke do instalador em PowerShell 5.1. Os testes Core e App e os relatórios Cobertura estão nos artefatos de cada runner aplicável. [Execução e artefatos da matriz](https://github.com/Victor-Novais/novais-boost/actions/runs/47091677551).

O `--doctor --json` e o diagnóstico publicado detectaram `SilvaBoostFps`. O diagnóstico apresentou `cpu-mitigations-off` com gravidade `warning`. No smoke local em PowerShell 5.1, o SHA256 do PresentMon passou, as duas leituras da iGPU omitiram PCIe e o histórico registrou variação zero com as listas de mudanças vazias. `-WhatIf` passou nos modos direto e Sandbox. O resumo local está em `artifacts/f33-close/smoke-verified/resumo.md`.

O Stryker publicou **83,57%** no GitHub Actions. A execução foi disparada por push. O disparo manual fica pendente até o workflow estar na `main`. [Execução e artefato de mutação](https://github.com/Victor-Novais/novais-boost/actions/runs/47090584371) · [Regra do GitHub para `workflow_dispatch`](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow).

O portão V aguarda P-01. A consulta a `Win32_OptionalFeature` confirmou que o Windows Sandbox está desabilitado nesta máquina (`InstallState=2`). O roteiro de Sandbox e VM inclui o teste da conta padrão no BUG-10. [Checklist de lançamento](LANCAMENTO.md#portão-v-da-f33) · [Estados do recurso no Windows](https://learn.microsoft.com/en-us/windows/win32/cimwin32prov/win32-optionalfeature).

## Decisões da retomada da F36

| Data | Fase | Decisão | Motivo |
|---|---|---|---|
| 03/12/2026 | F36.4 | CP-19/CP-20 continuam `declared` | PMC via ETW depende do perfil de PMU, do processador e do estado do VBS. Sem confirmar em Windows e sem um perfil seguro para cada CPU, o app não inventa IPC/cache misses. |
| 03/12/2026 | F36.5 | Tentar o contador PDH `Power Meter\\Power`; manter ponte para CP-08 | O objeto é opcional no firmware. Uma fonte ausente vira `Unavailable`, sem estimar watts a partir de utilização. |
| 03/12/2026 | F36.6/F36.13/F36.17 | HWiNFO e LibreHardwareMonitor são pontes somente leitura | O app não instala driver, não inicia serviço e não grava na memória compartilhada. O HWiNFO Shared Memory usa layout publicado por leitores da comunidade, portanto permanece experimental e com fallback LHM. |
| 03/12/2026 | F36.17 | A edição gratuita do HWiNFO tem limite de 12 horas para Shared Memory; Pro remove o limite | A condição vem do [licenciamento oficial do HWiNFO](https://www.hwinfo.com/licenses/) e é mostrada na tela de métricas. O app não tenta contornar o limite nem redistribui o HWiNFO. |
| 03/12/2026 | F36.9 | Não empacotar ADLX nem presumir uma ABI C# | O [SDK oficial ADLX](https://github.com/GPUOpen-LibrariesAndSDKs/ADLX) oferece headers e exemplos C/C++/C#, mas a ABI gerada deve ser fixada por versão. O código entrega uma fronteira injetável, detecção de DLL e fakes; a leitura real fica pendente de validação em Radeon (P-03). |
| 03/12/2026 | F36.10 | IGCL é somente leitura e não é distribuído | A Intel informa que os binários são entregues pelo driver e que as APIs de telemetria são limitadas a processos 64-bit ([repositório oficial](https://github.com/intel/drivers.gpu.control-library), [introdução](https://intel.github.io/drivers.gpu.control-library/Control/INTRO.html)). A integração usa fronteira injetável e só ativa com binding validado. |
| 03/12/2026 | F36.8 | GP-14 usa o orçamento local do DXGI, não VRAM total | `IDXGIAdapter3::QueryVideoMemoryInfo` é uma fonte oficial do WDDM para o orçamento por segmento ([Microsoft](https://learn.microsoft.com/ja-jp/windows/win32/api/dxgi1_4/nf-dxgi1_4-idxgiadapter3-queryvideomemoryinfo)). |
| 03/12/2026 | F36.15 | `PendingFileRenameOperations` é lido como valor da chave `Session Manager` | O marcador é um valor REG_MULTI_SZ, não uma subchave. O código agora verifica o valor e mantém os marcadores de Windows Update/CBS como chaves. |
| 03/12/2026 | BUG-17 | Adaptadores e resolução de presets continuam portáveis | O catálogo e os testes Core/App rodam fora do Windows. Presets normalizam `\\` e `/` antes de expandir contas; `PackageManager` só é construído no Windows e a ajuda escapa argumentos com colchetes para não os interpretar como markup. |
| 03/12/2026 | F27.10 | Bateria ao vivo usa API nativa + WMI, sem `powercfg /batteryreport` | `CallNtPowerInformation(SystemBatteryState)` é barato para amostras de descarga e autonomia; `Win32_Battery` fornece status, capacidade e ciclos. `powercfg /batteryreport` grava HTML no disco, portanto não é executado pelo monitor somente leitura. |
| 03/12/2026 | F27.11 | Fonte desconhecida é uma condição segura | O Guardian só ativa o plano de jogo com AC confirmada; bateria reverte o plano salvo e usa o estado atual para EcoQoS. Uma transição desconhecida não é tratada como AC nem bateria. |
| 03/12/2026 | F27.12 | Modos de fabricante continuam recomendação | ASUS, Lenovo, HP, Dell e MSI não têm uma API pública estável comum para escrita. O app detecta processos e recomenda, mas não controla Armoury Crate, Vantage, OMEN, Dell Power Manager ou MSI Center. |
| 03/12/2026 | F28.1 | CPU Sets mantêm eficiência e IDs; a topologia usa as relações reais de núcleo e cache por grupo/máscara | A [API Microsoft](https://learn.microsoft.com/en-us/windows/win32/api/sysinfoapi/nf-sysinfoapi-getlogicalprocessorinformationex), [PROCESSOR_RELATIONSHIP](https://learn.microsoft.com/en-us/windows/win32/api/winnt/ns-winnt-processor_relationship), [CACHE_RELATIONSHIP](https://learn.microsoft.com/en-us/windows/win32/api/winnt/ns-winnt-cache_relationship) e [SYSTEM_CPU_SET_INFORMATION](https://learn.microsoft.com/en-us/windows/win32/api/winnt/ns-winnt-system_cpu_set_information) fornece classe de eficiência, índice do núcleo, grupos e máscaras de afinidade. O código associa cada L3 pela máscara e pelo índice LLC dentro do grupo, nunca pela ordem dos registros nem pelo nome comercial da CPU. Se o tamanho L3 não puder ser confirmado, o ajuste e o plano de jogo que dependem dessa distinção ficam bloqueados. |
| 03/12/2026 | F28.5 | AMD ADLX e Intel IGCL dependem dos drivers já instalados | A AMD documenta [monitoramento e ajustes ADLX](https://gpuopen.com/manuals/adlx/adlx-programming-guide/) e exige bindings para C#; a Intel informa que [IGCL acompanha o driver](https://intel.github.io/drivers.gpu.control-library/prog.html), não deve ser empacotada e limita parte da telemetria a apps 64-bit ([telemetria IGCL](https://intel.github.io/drivers.gpu.control-library/Control/INTRO.html)). Sem P-03, os bindings permanecem indisponíveis/experimentais, com fakes, sem baixar ou instalar SDK/driver. |
| 03/12/2026 | F28.6/F28.10 | Requisitos anti-cheat são por jogo, modo e data | A [Riot](https://support-valorant.riotgames.com/hc/pt-br/articles/48069730405779-Erro-VAN-RESTRICTION), [Activision](https://support.activision.com/articles/trusted-platform-module-and-secure-boot/), [EA](https://help.ea.com/en/articles/technical-issues/secure-boot/) e [FACEIT](https://support.faceit.com/hc/en-us/articles/23117375791772-How-can-I-check-if-I-need-to-make-any-changes-to-my-PC-before-using-the-FACEIT-Anti-Cheat) publicam requisitos que variam por título, plataforma e playlist. O catálogo grava URL/data, e deixa requisitos não confirmados como desconhecidos; nunca recomenda desligar Secure Boot, TPM ou HVCI. |
| 03/12/2026 | F29.1 | Windows 10 22H2 fica somente leitura enquanto P-08 não for decidido | A Microsoft [encerrou o suporte ao Windows 10 em 14/10/2025](https://learn.microsoft.com/lifecycle/products/windows-10-home-and-pro). Sem decisão de produto, a opção mais segura é rodar só modos que não alteram o sistema (doctor, diagnóstico, métricas, monitor, simulação, reparo em leitura e análise de CSV) com aviso de fim de suporte. Menu, `--aplicar` e laboratório (que aplica perfis no A/B) exigem Windows 11. O mesmo vale para a build 19044 (Enterprise LTSC 2021 e IoT Enterprise LTSC 2021, com suporte até 2027/2032). Builds anteriores à 19044 rodam só o doctor. |
| 03/12/2026 | F29.6 | `compat.os` obrigatório no schema de ajustes e reparos | Cada entrada declara `win10`/`win11` e, quando a configuração só existe a partir de certa build, `minBuild`. Exclusivos do Windows 11: `recall-off` (26100, Recall chegou no 24H2), `widgets-off`, `windowed-optimizations`, `timer-resolution` (`GlobalTimerResolutionRequests` só existe no Windows 11/Server 2022) e `copilot-off` (política documentada para o Windows 11). Os demais usam chaves/serviços presentes nas duas versões. A verificação vem antes da de hardware; build desconhecida bloqueia. Validação de cada ajuste no Windows 10 fica para a matriz de VMs (P-01/P-08). |
| 03/12/2026 | F29.8 | ARM64 experimental: build na CI, fontes x64 desligadas | A CI publica terminal e GUI para `win-arm64`. NVML, NVAPI, ADLX e IGCL só carregam em processo x64 (a NVIDIA não distribui NVML ARM64; ADLX/IGCL já exigiam x64) e aparecem como indisponíveis. PresentMon: o projeto publica só binários x64 e o `build.ps1` não empacota PresentMon em ARM64, então benchmark de frames fica indisponível em ARM64 até haver build oficial. O `bootstrap.ps1` continua recusando ARM64 porque instalar exige teste em Snapdragon real (P-03). |
| 03/12/2026 | F29.9 | PC gerenciado = somente leitura | Domínio AD (`NetGetJoinInformation`), Entra ID (`CloudDomainJoin\JoinInfo`) ou MDM ativo (`Enrollments\<id>` com `EnrollmentState = 1` e `ProviderID`) bloqueiam todos os ajustes com a explicação, antes de backup ou escrita, porque GPO/MDM reaplicam ou brigam com as mesmas chaves. Falha de leitura é registrada no log e não bloqueia: travar todo PC com registro ilegível pararia o app por um erro, e a política da empresa prevalece sobre qualquer mudança. |
| 03/12/2026 | F29.4 | Antivírus de terceiros vira aviso informativo, nunca desligamento | O diagnóstico lista os produtos do Security Center (sem o Defender) e orienta conferir o histórico do antivírus e, se o usuário confiar, criar exceção só para a pasta do programa. A regra 5 proíbe desligar o Defender; o mesmo vale como orientação para qualquer antivírus. |

## Decisões da F44.4/F44.5 (05/12/2026)

| ID | Decisão | Fonte e limite |
|---|---|---|
| SY-25 | Manter `NtQueryTimerResolution` somente como leitura best-effort | Não há contrato Win32 público para a exportação `ntdll` consultada. A rotina documentada do WDK [`ExQueryTimerResolution`](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/wdm/nf-wdm-exquerytimerresolution) explica o intervalo em unidades de 100 ns; o NOVAIS não chama a rotina de driver e não define valor-alvo nem altera o timer. |
| SY-26 | Exibir o bit `MSISupported`, sem chamá-lo de modo MSI ativo | A [documentação Microsoft de MSI no Registro PnP](https://learn.microsoft.com/en-us/windows-hardware/drivers/kernel/enabling-message-signaled-interrupts-in-the-registry) define o DWORD como declaração de suporte configurada pelo INF. O valor não confirma o recurso de interrupção alocado pelo PnP em execução. |
| SY-27 | Ler política `CPMinCores` AC/DC e sinal EcoQoS por processo | [`CPMinCores`](https://learn.microsoft.com/en-us/windows-hardware/customize/power-settings/options-for-core-parking-cpmincores) informa a porcentagem mínima de processadores lógicos não estacionados. [`PowerReadACValueIndex`](https://learn.microsoft.com/en-us/windows/win32/api/powrprof/nf-powrprof-powerreadacvalueindex) e `PowerReadDCValueIndex` só leem o plano ativo. [`GetProcessInformation`](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-getprocessinformation) consulta o estado `ProcessPowerThrottling`; processos protegidos podem ficar fora da contagem. |
| SY-28 | Usar amostragem de processo a cada 250 ms durante PresentMon, não outra sessão ETW | [`Process.TotalProcessorTime`](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.totalprocessortime?view=net-10.0) e [`GetProcessIoCounters`](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-getprocessiocounters) fornecem deltas de CPU e transferências por processo. A saída aponta apenas o processo provável no intervalo; coocorrência não prova causa. O polling evita disputar a sessão de kernel usada pela captura PresentMon e tem limite de 1.000 processos/100.000 amostras. |
| F44.5 | Relacionar crash posterior ao backup recente só para sugerir revisão | A versão atual do snapshot registra a lista de ajustes, sem hora por item; o horário de modificação do arquivo é usado como aproximação da aplicação mais recente. A interface explica essa limitação, agrupa os IDs finais da mesma categoria, simula a reversão e exige confirmação antes de usar `RevertLatest`. A fixture usa histórico sintético. |

## Decisão F47.3 · estimativa coletiva por classe (06/12/2026)

GN-03 reutiliza `/v1/summary`, já agregado pelo Worker por fabricante amplo de CPU/GPU e ajuste. O cliente só consulta quando `community.enabled` está ativo; a leitura não envia o hardware deste PC. A evidência usa a média do 1% low que a base já agrega, exige N ≥ 30 para aquele ajuste e limite inferior do IC de 95% acima de zero. Não é GN-01: o backend não recebe latência PC na evidência histórica. O valor tem qualidade `Estimated` e os textos dizem que é evidência coletiva e não foi medida neste PC. Sem classe exata, amostra, intervalo válido ou opt-in, a métrica fica indisponível.

## Decisão F47.4/F47.5 · apresentação conservadora do resultado (06/12/2026)

GN-01 só é publicado quando todas as rodadas pareadas têm FPS médio, 1% low e latência PC válida. A prova salva índice, IC e CV junto ao ID do ajuste no histórico local, sem quebrar arquivos antigos que não têm esses campos. Um achado recebe essa medição somente quando o ID coincide com o ajuste medido. GN-02 acima de 3% torna o resultado instável; um IC que cruza zero não comprova ganho. Nesses dois casos, o A/B e os relatórios não exibem percentuais nem intervalos numéricos como ganho. A linha do resultado informa repetição ou “sem ganho comprovado”. Sem latência PC, permanecem disponíveis as métricas individuais que têm seus próprios dados, mas GN-01/02 são marcados indisponíveis. O gate textual permite só uma medição local explicitamente identificada ou evidência comunitária com N ≥ 30, IC 95% válido e aviso de que não foi medida neste PC. O README não fixa amostras/resultados comunitários mutáveis.

## Decisão F49.1 · limite das fixtures de atribuição (05/12/2026)

As fixtures F49 exercitam atribuição por atividade de processo (CPU/I/O) e correlação de rede; 4 de 5 casos têm uma fonte provável identificada e o caso sem evidência permanece sem atribuição. Não há fixture que finja validar compilação de shader: a fonte ETW de SH-01 ainda não foi confirmada em VM e bancada, então SH-01 continua `declared` e exige P-03 antes de qualquer atribuição real. A auditoria conta os caminhos de causa já implementados e mantém a limitação explícita.

## Decisão F50.2 · piora em qualquer classe retira o ajuste dos níveis (05/12/2026)

Um resultado de laboratório válido com `worseRounds > 0` em qualquer classe marca o ajuste como `individualOnly = true`, ainda que outra classe tenha intervalo de confiança positivo. Os níveis excluem esse ajuste até uma revisão explícita; fonte e evidência medida não são apagadas. `lab-ingest.ps1` grava uma decisão por SHA-256 da evidência e ID do ajuste, faz backup e troca os arquivos atomicamente. A matriz de testes usa somente catálogos e evidências temporários; não há evidência real em `lab/` e nenhum catálogo do produto foi alterado.

## Decisão F52.4 · pasta dos relatórios sem elevação (06/12/2026)

Os relatórios tentam primeiro `%ProgramData%\\NOVAIS boost\\relatorios`. Essa pasta tem ACL restrita a Administradores e SYSTEM; a prévia `--otimizar` é `asInvoker` e deve continuar sem UAC. Quando a gravação compartilhada é negada, JSON, Markdown e HTML são salvos juntos em `%LOCALAPPDATA%\\NOVAIS boost\\reports`, com o caminho efetivo mostrado ao testador e registrado no log. Execuções elevadas continuam usando a pasta do ProgramData. O conteúdo é redigido antes da gravação nos dois destinos.

## Decisão F52.5 · opinião sem bloquear saída JSON (06/12/2026)

A avaliação aparece após uma aplicação com resultado ou após a prova A/B; qualquer pessoa pode pular a nota e o comentário. A nota só aceita 1–5 e o comentário é limitado a 500 caracteres Unicode antes de ser redigido e salvo no relatório. Prévia/cancelamento não perguntam, e `--json` não abre prompts interativos: a seção de opinião fica vazia para manter stdout como JSON válido. A GUI usa campos equivalentes e botão de pular.

## Decisão F53.1 · nome de PC escolhido pelo testador (06/12/2026)

O nome é informado pelo testador no assistente de terminal ou na primeira abertura da GUI; a sugestão é localizada (“Meu PC”/“My PC”). A validação aceita de 3 a 40 caracteres Unicode formados por letras, números, espaços e hífens. O app nunca lê `Environment.MachineName` para preencher esse campo. O CLI salva em `settings.json`; a GUI sem elevação permanece somente leitura, conserva o nome apenas durante a sessão e explica como salvá-lo pelo app de terminal elevado.

## Decisão F53.2 · identificador aleatório local (06/12/2026)

O ID é um GUID criado com `Guid.NewGuid()` e persistido em `settings.json` quando o testador abre o terminal interativo ou a GUI elevada. O gerador não recebe dados de hardware, Windows ou conta, e o ID fica local enquanto o beta estiver sem consentimento. A criação não chama a rede; chamadas futuras continuam condicionadas ao consentimento explícito.

## Decisão F53.3 · convite e consentimento vinculados ao destino (06/12/2026)

O arquivo de convite só fornece endpoint HTTPS e código separado; URLs com usuário/senha, consulta ou fragmento e códigos fora do alfabeto permitido são rejeitados. Importar troca o destino e limpa o consentimento anterior. A tela mostra as categorias enviadas e o endpoint antes da escolha. Consentimento é desligado por padrão, pode ser revogado em Configurações e só vale para o endpoint exibido; o gate falha fechado. Importar e consentir não fazem rede.

## Decisão F53.4 · renomear e pedir exclusão explicitamente (06/12/2026)

O nome escolhido pode ser alterado em [11] Configurações sem mudar o ID aleatório da instalação. O pedido de exclusão é uma ação separada do envio de relatórios: a confirmação mostra o destino e o ID e envia por POST apenas `action=delete`, o ID e o código do convite no corpo. Recusar não chama a rede e o cliente não segue redirecionamentos para não encaminhar o código a outro destino. O receptor validará o código e apagará pelo ID; o teste usa apenas transporte falso.

## Decisão F54.4 · evidência parcial do teste em VM (06/12/2026)

O relatório de `--teste-aplicacao` só é contado depois que `lab-ingest.ps1` confere os hashes dos três arquivos, as 12 seções e cada resultado/reversão individual. A evidência alimenta separadamente a parcela VM dos critérios A11 e A13, sem marcar P-01 concluído: restam os testes de recuperação, os três checkpoints de energia e a validação em três PCs físicos. O kit só aceita assinaturas de VM que o próprio aplicativo reconhece. Os testes locais usam `-WhatIf` e fakes; nenhum ajuste real foi executado nesta máquina.

## Decisões F55 · fila e receptores beta (07/12/2026)

- A fila local só é criada com consentimento ativo e contém relatórios redigidos, sem o código do convite. Na próxima abertura interativa, cada item mostra o destino e o JSON exato e requer nova confirmação; a rede roda em segundo plano. Recusa mantém o item, falha de rede/servidor mantém para tentativa futura e itens com sete dias são removidos.
- O Apps Script limita a 20 relatórios por instalação/dia. A ação `delete` remove as linhas de índice e move a pasta JSON e o documento daquele PC para a Lixeira; os dados de outros IDs e a planilha compartilhada ficam intactos. Como é a Lixeira do Drive, a remoção permanente depende de o proprietário esvaziá-la.
- O Worker alternativo grava relatórios em tabela D1 separada, valida o segredo `BETA_CODE` e usa a mesma cota diária. `action: delete` elimina apenas os registros do ID solicitado. Retenção, conta e implantação ficam com o responsável por P-07; nenhum Worker foi publicado e nenhum segredo real foi criado.
- O cliente segue somente o redirect de resposta do ContentService para HTTPS em `script.googleusercontent.com`; nunca reenvia o corpo do relatório ou da exclusão nesse GET. O Worker responde diretamente.
- `Strings.Language` usa `AsyncLocal` para que tarefas paralelas não troquem o idioma umas das outras. Testes de texto fixo declaram explicitamente o idioma esperado; isso elimina falhas dependentes da ordem em pt-BR/en-US.

## Decisão F56.1 · aba de resultados por ajuste (07/12/2026)

A planilha mantém `Execuções` com as colunas fixas da Parte 6 e acrescenta `Ajustes`, com uma linha por ajuste planejado em cada execução. O ID da instalação e o ID/data da execução permitem agrupar e deduplicar sem depender do nome do PC. Ajustes sem resultado explícito ficam como `unknown`; exclusões usam o motivo tipado. Mensagens de exceção não são replicadas nessa aba. O pedido de exclusão remove as linhas do ID nas duas abas e mantém linhas de outras instalações.

## Decisão F56.2 · análise agregada e minimização de dados (07/12/2026)

O analisador aceita JSONs brutos em `dados/` ou exportações CSV das duas abas. A classe de hardware usa somente fator de forma e fabricante da CPU/GPU; GN-01 é apresentado como média descritiva da execução A/B e nunca atribuído a cada ajuste do plano. Um falso positivo só é listado quando o comentário opcional contém explicitamente o ID da regra e a expressão “falso positivo”; o comentário nunca é copiado. O relatório omite nome do PC, ID de instalação, caminho e arquivo de origem. As fixtures `beta/samples` são identificadas no resultado como fictícias.

## Decisão F56.3 · falhas recorrentes no relatório (07/12/2026)

Uma falha só vira `BUG-xx` no relatório agregado se o ID do mesmo ajuste falhou em pelo menos duas instalações distintas; várias execuções com o mesmo GUID contam como uma instalação. O próximo número é calculado acima do maior `BUG-xx` em `PLANO_9_5.md`. O script não abre issue, não edita o plano e não muda catálogo algum.

## Decisão F56.4 · A/B beta como evidência parcial P-03 (07/12/2026)

`lab-ingest.ps1 -BetaReportsRoot` valida o RunReport completo: schema 1, GUID e data ISO, modo apply com consentimento, CPU/GPU, conjunto exato de ajustes planejados e resultados, readback verificado em cada valor, e A/B com ao menos três rodadas, FPS positivo, GN-01 finito e IC 95% finito/ordenado. Chaves pessoais proibidas também rejeitam o relatório. `-ValidateOnly` lista contagens sem escrever. A evidência persistida fica em `betaP03Evidence`, separada de `labEvidence.P-03`, e contém apenas SHA-256, data, rodadas, IDs de ajustes e valores A/B; nunca copia ID de instalação, nome do PC, opinião ou pasta de origem. O A/B mede o plano completo, portanto não atribui ganho a tweaks individuais nem promove ajustes. O kit de laboratório completo continua sujeito a seus critérios originais.

## Decisão F57.1 · distribuição segura do guia beta (07/12/2026)

O guia só autoriza começar quando o organizador entregar um executável confiável, hash conferível e convite individual. Como P-05 ainda não forneceu assinatura de release e P-12/P-13 ainda não ativaram receptor/convites, o texto deixa claro que o beta não está pronto para distribuição pública. O testador deve manter SmartScreen e as proteções do Windows ativos, criar ponto de restauração e usar confirmação explícita para aplicar e enviar. Relatórios e logs ficam locais até o testador revisar e decidir compartilhá-los.

## Decisão F59.2 · códigos beta e tokens de instalação (16/12/2026)

`POST /v1/installations` calcula SHA-256 do código beta antes de consultar o repositório; o valor original nunca é persistido nem devolvido. Um token bearer de 32 bytes aleatórios é entregue em Base64URL uma única vez, enquanto a API armazena somente HMAC-SHA-256 com um pepper estável de pelo menos 32 bytes. Registrar novamente o mesmo GUID substitui o hash ativo e revoga o token anterior. Código desconhecido responde 400, código revogado responde 403. Pepper ausente/curto ou armazenamento indisponível falha fechado com 503; o armazenamento permanente entra em F60. Testes usam repositório falso e pepper temporário, sem códigos beta reais ou segredos de produção.

## Decisão F59.3 · recepção e deduplicação de relatórios (16/12/2026)

`POST /v1/reports` autentica pelo HMAC do bearer e exige que o ID no relatório seja o da instalação autenticada e que o `pcName` corresponda exatamente ao nome escolhido. Contracts valida schema, consentimento e limites antes do redator; o endpoint remove dados pessoais reconhecíveis e só entrega o JSON redigido ao armazenamento. A chave de idempotência é SHA-256 dos bytes JSON recebidos; o buffer original é limitado a 1 MiB, limpo após desserialização e nunca persistido. Repetições retornam `202` com o mesmo `runId` e `duplicate: true`. Sem armazenamento disponível, a API falha fechada com 503 até a integração PostgreSQL de F60. Os testes exercitam bearer inválido/revogado, ID e PC incompatíveis, consentimento ausente, schema inválido, tamanho excessivo, dados sensíveis e repetição usando somente fakes.

## Decisão F59.4 · relatório de erro redigido na API (16/12/2026)

`POST /v1/errors` exige token bearer de instalação ativo, valida campos e datas do `ErrorReport` compartilhado, redige cada texto novamente e associa o registro apenas ao GUID autenticado. O nome escolhido para o PC é fornecido como valor privado adicional ao redator; mensagens, stack traces e demais campos não são aceitos pelo armazenamento antes da redação. A resposta de sucesso é `202` sem corpo. Erros de autenticação, revogação, schema e indisponibilidade usam `problem+json`; armazenamento permanente será conectado em F60. Testes usam token/repositório falsos e verificam remoção de caminho, nome de PC, usuário, e-mail, IP e serial.

## Decisão F59.5 · paridade da base coletiva (16/12/2026)

As rotas do plano validam uma lista de até 100 `CommunityResult`; cada registro aceita os mesmos campos, faixas, regexes e intervalo ordenado do Worker. IDs de ajuste repetidos viram uma única linha. O corpo do cliente contém somente os dados coletivos; o servidor associa cada lote ao GUID resolvido pelo bearer para permitir exclusão pelo testador, mas esse GUID não aparece nas consultas públicas. As consultas usam a aproximação normal de IC 95%, excluem ajustes com menos de três amostras, contam resultados `Worse` e agrupam a visão pública em pares amplos CPU/GPU; `proven` exige N ≥ 30, limite inferior positivo e zero resultados piores. O filtro de mês mantém a validação por formato `YYYY-MM` do Worker. Evidência e resumo recebem cache público por 5 minutos. O Server CI executa também `npm test` para manter a referência de paridade Worker; ambos os conjuntos de testes usam armazenamento em memória.

## Decisão F59.6 · exclusão de instalação pelo bearer (16/12/2026)

`DELETE /v1/installations/me` usa o mesmo lookup HMAC do bearer e só chama a exclusão quando a instalação está ativa. O store remove em uma transação a instalação e todos os dados dependentes (relatórios, erros, projeções e linhas coletivas), invalida o token e grava em `audit_log` somente a ação genérica `installation.self_delete`, sem ID nem conteúdo apagado. Repetição depois da exclusão também responde `204`; store ausente falha com `503` sem alegar que excluiu. Os testes usam duas instalações para provar que a outra permanece intacta e não criam dados reais.

## Decisão F59.7 · limites de entrada, quota e privacidade do IP (16/12/2026)

O middleware rejeita antes do bind JSON corpos acima de 1 MiB e converte JSON inválido em `application/problem+json` sem texto do parser. Cadastro permite 10/h por IP; envios de relatório, erro e base coletiva compartilham 30/min por GUID autenticado e 300/h por IP. O middleware identifica as rotas pela metadata do endpoint já selecionado, cobrindo variações de maiúsculas e barra final. O IP vem somente de `CF-Connecting-IP`, normalizado e usado como chave temporária de quota em RAM; se ausente/inválido, requests usam uma partição compartilhada. Nenhum store recebe IP e o limitador descarta janelas expiradas, limita a 100 mil partições e usa um bucket de overflow ao atingir o teto. Os testes verificam limite exato de corpo, reset de janela, 429/Retry-After, variantes de rota, `problem+json` e ausência de IP nos objetos entregues aos stores.

## Decisão F59.8 · contrato OpenAPI do servidor (16/12/2026)

A especificação usa os geradores oficiais `Microsoft.AspNetCore.OpenApi` e `Microsoft.Extensions.ApiDescription.Server` 10.0.16. O build gera o documento em `obj/` e copia o resultado para `server/docs/openapi.json`; a CI compara o arquivo gerado com o commit. O token de instalação é documentado como bearer apenas nas rotas de envio e exclusão. A API não mapeia uma rota OpenAPI em runtime, evitando expor um endpoint de documentação desnecessário; `server/docs/API.md` é a referência operacional em linguagem direta.

## Decisão F60 · persistência, retenção e consultas (16/12/2026)

Os relatórios já redigidos são armazenados em `reports_raw`; a projeção em tabelas analíticas, a atualização de hardware da instalação e a inserção do JSON são uma só transação. O SHA-256 do corpo recebido é globalmente único para que reenvios retornem o mesmo `runId`; uma colisão de unicidade faz a API consultar o registro existente depois do rollback. A API nunca persiste IP, e o nome do PC permanece apenas onde a interface autenticada precisa mostrá-lo.

A retenção fica em `settings.retention_months`, começa em 12 meses e aceita 1–120 meses. `RetentionJob` executa ao iniciar e a cada 24 horas; a limpeza registra somente o corte e as contagens, sem ID de instalação, em `audit_log`. `StatsRefresher` atualiza as quatro estatísticas ao iniciar e a cada cinco minutos; as views materializadas têm índices únicos para permitir refresh concorrente sem indisponibilidade de leitura. Consultas paginadas usam cursor Base64URL opaco e versionado, ordenado de forma estável por `started_at` e `id`, até 100 itens por página.

As chaves de instalação são UUIDs gerados no serviço; o CLI de admin grava senha em Argon2id e cifra o segredo TOTP com AES-GCM usando chave local de 32 bytes. `seed-demo` falha antes de abrir conexão quando `ASPNETCORE_ENVIRONMENT=Production`. A cobertura CI mede em conjunto os testes unitários e de integração, excluindo migrations e arquivos gerados sob `obj/`; o mínimo continua em 85% de linhas. O workflow confirma o OpenAPI por build e teste HTTP isolado, sem expor a rota em produção.

F60 foi mesclada pela PR #48 no commit `9f8edbe`. A CI do servidor passou com 18 testes unitários, 46 integrações em PostgreSQL 17/Testcontainers, 87,54% de cobertura por linhas, teste de 10 mil execuções com p95 abaixo de 300 ms e construção das três imagens. O app passou na matriz Windows/pt-BR e en-US, Linux, instalador e Stryker 83,07% ([run do servidor](https://github.com/Victor-Novais/novais-boost/actions/runs/49748636679), [run do app](https://github.com/Victor-Novais/novais-boost/actions/runs/49748636865)). Como o Docker Desktop local estava desligado, os contêineres rodaram apenas em runner efêmero da CI.

## Decisões F61 · cliente do servidor e migração de consentimento (16/12/2026)

O token bearer fica fora de `settings.json`, em arquivo sob `%LOCALAPPDATA%\NOVAIS boost\beta`, protegido por DPAPI `CurrentUser`. O registro associa token ao servidor e GUID da instalação; o app registra somente depois de uma autorização específica (beta, erro ou base coletiva) e nunca envia headers com identificação do PC. Convites usam apenas `{ "server", "code" }`; a release injeta `NOVAIS_SERVER_URL` e `NOVAIS_BETA_CODE`.

Na primeira abertura após a migração, qualquer destino `script.google.com`/`script.googleusercontent.com` é removido. Se houver novo servidor embutido, o endereço/código são substituídos e os consentimentos antigos de beta, erro e base coletiva são desligados para serem solicitados novamente. Nome e GUID escolhidos pelo testador permanecem locais. A atualização ocorre antes da oferta de consentimento; chamadas aos endpoints antigos falham fechadas mesmo antes da migração.

A fila usa schema 2 com `attempts` e `nextAttemptAt`; itens da fila antiga (schema 1, sete dias) são lidos como tentativa zero e imediatamente elegíveis. A retenção agora é de 30 dias. Após falha, o app espera 1 min, 10 min, 1 h, 6 h e limita novas tentativas a 24 h; o Guardian verifica no máximo uma vez por minuto enquanto está ativo. Conexão, 502, 503 e 530 são tratados como servidor desligado, com mensagem informativa única. `--beta-status` permanece sem rede; só `--beta-status --testar` consulta `/health`.

Relatórios de erro e a base coletiva derivam a URL de `Beta.Endpoint`, mas mantêm controles de consentimento separados. Os campos antigos `ErrorReports.Endpoint` e `Community.Endpoint` funcionam como vínculo do consentimento: só permitem rede se forem iguais ao convite atual; importar outro servidor invalida a autorização anterior. O erro passa pelo redator local e pelo redator da API; a base coletiva envia apenas seus DTOs e lê as rotas públicas agregadas. As URLs antigas individuais dessas opções nunca direcionam pedidos. Os testes confirmam que consentimento desligado ou vinculado a outro servidor não alcança o transporte e que falhar a conexão conserva o item local.

## Decisão F64.3 · ciclo e estado das sessões de teste (16/12/2026)

`novais-server session start [--label <rótulo>]` cria uma sessão UTC com rótulo de até 100 caracteres (padrão `Sessão de teste`) e `backup_ok=false`. O PostgreSQL impõe uma única sessão ativa por índice único parcial em `stopped_at IS NULL`, inclusive sob chamadas concorrentes. `session stop` encerra a sessão e mantém `backup_ok=false`; somente `session stop --backup-ok`, chamado depois que o backup terminou com sucesso, registra `true`. Cada transição grava uma linha genérica em `audit_log`; iniciar quando já há uma sessão ou encerrar sem sessão falha sem criar registro.

O endpoint administrativo escolhe separadamente a sessão ativa e o resultado do backup da sessão concluída mais recente. Assim, uma sessão em curso não aparece como backup falho na tela `/admin`; sem sessão concluída, o resultado do último backup continua desconhecido. O campo de estado já existente na tela apresenta “Ativa desde …” e reflete `server_sessions`.

## Decisão F64.4 · operação sob demanda e rollback (16/12/2026)

Os scripts fixam o projeto de produção em `novais` e o banco de desenvolvimento em `novais-dev`, evitando que uma variável de ambiente redirecione operações ao projeto errado. `start.ps1` espera a mesma rota interna `/health/ready` via `novais-server health ready`, sem publicar a porta do API; só então registra a sessão. `stop.ps1` exige que o serviço confirme o nome do backup cifrado antes de marcar `backup_ok=true` e chamar `compose down`; qualquer falha mantém o projeto ativo para inspeção.

`update.ps1` exige `-AgeIdentityPath` apontando para a identidade privada offline. A identidade é montada somente como leitura durante a restauração em caso de falha; não entra no `.env`, na imagem ou no repositório. O backup anterior é feito antes de atualizar; o rollback restaura os refs exatos das imagens API/painel em execução e restaura o banco ao dump pré-atualização. Sem a identidade, a atualização falha antes de alterar imagens ou banco.

`dev.ps1` usa Compose próprio, abre `dotnet watch` e Vite em janelas visíveis para controle do desenvolvedor e semeia 10.000 execuções sintéticas por padrão. `seed-demo --count` aceita de 1 a 10.000; o padrão sem argumento continua uma única execução para chamadas manuais e testes.

## Decisão F64.5 · perfis de túnel e isolamento de hosts (16/12/2026)

Cloudflare e Tailscale são perfis explícitos do Compose; seus tokens ficam somente no `.env` privado e cada script valida a credencial e os hosts do perfil selecionado antes de operar. Cloudflare usa dois hosts distintos: `api.<dominio>` encaminha somente `/v1/*` e `/health`, enquanto `painel.<dominio>` encaminha `/api/*` e nega `/v1`; a sessão da API continua obrigatória mesmo sem Access. Tailscale usa o MagicDNS do nó: Funnel público na porta HTTPS 443 alcança um listener Caddy dedicado, que encaminha só `/v1/*` e `/health`; a porta HTTPS 8443 serve o painel apenas à tailnet, e mantém a autenticação própria com senha e TOTP. `start.ps1` aguarda a configuração Serve aplicar as duas rotas antes de registrar a sessão. Um teste HTTP da CI publica Caddy apenas em loopback dentro do projeto efêmero `novais-test-caddy-*`, verifica os bloqueios dos dois perfis e confirma as rotas encaminhadas; o `trap` remove o projeto, volumes e override temporário.

## Decisão F65.1 · checklist OWASP e recuperação de acesso (16/12/2026)

O checklist usa a release OWASP ASVS 5.0.0, nível 1, e lista os 70 IDs do CSV oficial. `server/scripts/tests/security-doc.tests.ps1`
compara os IDs, exige uma linha única e exige que cada requisito tenha teste ou justificativa; também confere as dez ameaças da
seção 10. A tabela não declara conformidade automática: desvios de escopo ou operação ficam como justificativa explícita.

A conta administrativa é única e não oferece troca self-service. Para recuperar ou rotacionar a senha, `admin reset-password`
gera um segredo aleatório de 256 bits, grava somente o hash Argon2id, revoga as sessões, consome desafios pendentes e registra
`admin.reset_password`; o operador recebe a senha uma única vez pela saída do CLI. O ASVS pede que a senha inicial não permaneça
indefinidamente, então este fluxo offline é o controle compensatório para esse uso de operador único. A interoperabilidade TOTP
mantém HMAC-SHA1 do RFC 6238; isso é documentado como decisão do mecanismo de OTP, enquanto senhas e tokens usam Argon2id e
SHA-256. TLS público, Access e DNS continuam pendentes de P-14 e não são declarados verificados em produção.

## Decisão F65.2 · limiar das varreduras da CI (16/12/2026)

`pnpm audit` e o verificador JSON do NuGet incluem dependências transitivas; Trivy examina as imagens de API, painel/Caddy e
backup depois do build. O limiar é HIGH/CRITICAL, inclusive quando a correção ainda não foi publicada. Não há exceções
silenciosas nem `continue-on-error`; um achado só pode sair do gate por VEX versionado, específico ao produto e respaldado por
uma configuração de runtime conferida em teste. A imagem web compila Caddy v2.11.9 com Go 1.27.5, `x/net` v0.64.0 e
`klauspost/compress` v1.20.2 num runtime `scratch`. A única declaração VEX cobre o parser RSA JWK de `go-jose/v3`, que não
fica acessível porque o Caddyfile do produto só ativa HTTP e não configura site TLS, PKI ou ACME; a VEX identifica somente o
PURL exato do módulo v3.0.5 e a CI a aplica apenas ao scan da imagem web. `caddy-runtime-policy.tests.ps1` vincula essa justificativa
à configuração e ao Compose. Qualquer rota TLS/PKI invalida a declaração e deve reabrir o gate. A CI fixa
Trivy em v0.77.0 e a action `aquasecurity/trivy-action` no commit `ed142fd0673e97e23eac54620cfb913e5ce36c25`.

## Decisão F65.4 · destino e linguagem da política beta (16/12/2026)

A política e o guia apontam para a API própria NOVAIS em HTTPS e deixam explícito que o servidor ainda não está ativo: P-13 e
P-14 precisam ser concluídos antes da coleta real. Não presumimos domínio, provedor ou localização dos dados antes da escolha do
operador. Os documentos informam acesso do operador, retenção padrão de 12 meses, até 30 backups cifrados, fila local de 30
dias, ausência de persistência de IP, pseudonimização e exclusão autenticada. O teste documental preserva essas declarações e
as permissões de consentimento separadas; a configuração real permanece no roteiro assistido F67.

## Decisão F65.5 · ponta a ponta isolada da CI (16/12/2026)

O E2E usa um projeto Compose `novais-test-e2e-*` com porta de loopback e arquivo `.env` temporário em `%TEMP%`; o script só
opera quando `GITHUB_ACTIONS=true` e remove containers, volumes e arquivos em `finally`. A CI cria administrador, TOTP e código
beta aleatórios pelo CLI e mascara as credenciais. `fake-client.ps1` registra duas instalações sintéticas e envia relatórios
pela API local; isso dispara o avaliador de alertas. Playwright acessa o painel por `localhost` sem sobrescrever o cabeçalho
`Host`, permitindo que o navegador aceite o cookie de sessão `Secure` no HTTP de loopback do fixture. Verifica a sessão senha +
TOTP, a visão geral, o detalhe da execução, o ajuste e o achado aberto. O teste não usa banco, rede ou segredos de produção.

## Decisão F65.6 · varredura dos dados persistidos (16/12/2026)

Os dois relatórios E2E carregam sentinelas para IP reservado (`192.0.2.42`), usuário Windows e MachineName como atribuições em
texto, onde a redação compartilhada deve removê-las. Depois da navegação Playwright, `privacy-db-scan.tests.ps1` exige que os
dois relatórios existam e percorre todas as colunas públicas de texto, JSON, arrays de texto e endereços de rede. A busca inclui
os valores sentinela e os rótulos `MachineName`/`Username`; a varredura falha indicando apenas a tabela/coluna, sem repetir o
conteúdo encontrado. Ela é executada dentro do projeto E2E descartável antes da limpeza dos volumes.

## Decisão F65.3 · CSP estrita no Caddy (16/12/2026)

A CSP é aplicada pelo Caddy aos hosts do painel, da API e ao listener Tailscale. Scripts, estilos e conexões ficam na mesma
origem; objetos e enquadramento são proibidos. Imagens e fontes também aceitam `data:`. Como `style-src 'self'` bloqueia
atributos de estilo inline, o gráfico diário e as barras de saúde usam geometria SVG e classes externas; isso mantém o desenho
sem abrir exceções `unsafe-inline`. O teste Playwright executado contra o Caddy isolado confere todos os cabeçalhos dos dois
hosts e prova que um script inline inserido depois do carregamento não executa. HSTS no proxy não comprova TLS público: a borda,
o certificado, DNS e Access reais continuam pendentes de P-14.

## Decisão F65 · limpeza do PostgreSQL Testcontainers na CI (16/12/2026)

O passo de integração define `TESTCONTAINERS_RYUK_DISABLED=true` somente na GitHub Actions: os runners hospedados são efêmeros
e o Docker Hub passou a responder `429 Too Many Requests` ao baixar o sidecar Ryuk fixado do Testcontainers. Cada fixture de
integração implementa `IAsyncLifetime` e chama `DisposeAsync` no container PostgreSQL; ao final da tarefa, o runner descartável
também é removido pelo GitHub. A configuração padrão local continua usando o Resource Reaper. A documentação do Testcontainers
recomenda desativá-lo somente em nós efêmeros com limpeza própria:
https://dotnet.testcontainers.org/api/resource_reaper/ e https://dotnet.testcontainers.org/custom_configuration/.

O runner também passou a usar o prefixo `public.ecr.aws/docker/library/`, que remapeia a imagem `postgres` dos testes
Testcontainers para o repositório Docker Official Images verificado na galeria ECR Pública. O registry confirmou o tag
`17-alpine` usado por esses testes. Os testes de backup, roteamento Caddy e E2E Compose recebem `POSTGRES_IMAGE` apenas nos
fixtures efêmeros;
usam PostgreSQL 17.12 Alpine com o digest do índice publicado no ECR (`b1a82bbd...`). Os arquivos Compose mantêm como padrão
o digest Docker Hub existente, portanto o destino de implantação e o ambiente local não mudam. Essa configuração responde ao
HTTP 429 observado repetidamente no token do Docker Hub sem pular os testes ou afrouxar os gates. Os Dockerfiles web e backup
também usam os repositórios ECR verificados para Node 26.13.0, Go 1.27.5 e Alpine 3.24; os digests foram conferidos e são
idênticos aos que já estavam fixados. O build web subsequente confirmou HTTP 401 no token do Docker Hub; a primeira tentativa do
teste de roteamento mostrou que aquele fixture Compose também precisava receber a variável. Com a correção, todos os pulls das
imagens oficiais usados pelos testes e builds do pipeline ficam fora dessa dependência.
Referências: https://gallery.ecr.aws/docker/ e https://dotnet.testcontainers.org/custom_configuration/.

## Decisão F65.2 · atualizar pacotes do backup Alpine antes da varredura (16/12/2026)

O Trivy do run 49902757101 encontrou sete resultados HIGH no backup: BusyBox `1.37.0-r31` e OpenSSL `3.5.9-r0`, incluindo
duas falhas QUIC. O repositório oficial Alpine v3.24 já publicou BusyBox `1.37.0-r32` e OpenSSL `3.5.10-r0`; a imagem base
continua fixada por digest, mas o build agora executa `apk upgrade --no-cache` antes de instalar as ferramentas do backup.
O gate Trivy continua exigindo zero achados HIGH/CRITICAL sem VEX ou exceção. Referências: o
[índice Alpine v3.24 de BusyBox](https://pkgs.alpinelinux.org/packages?arch=x86_64&branch=v3.24&name=busybox) e o
[índice Alpine v3.24 de OpenSSL](https://pkgs.alpinelinux.org/packages?arch=x86_64&branch=v3.24&name=openssl).

## Decisão F66 · imagens versionadas e receptor beta arquivado (16/12/2026)

`server-release.yml` publica somente tags versionadas `server-vX.Y.Z` no GHCR, para API, painel e backup. `latest=false`
impede um alias móvel; o resumo entrega a referência por digest que o `.env` exige. A tag pré-lançamento de teste
[`server-v0.0.0-test.1`](https://github.com/Victor-Novais/novais-boost/actions/runs/49915863244), apontada para o commit F66 da
branch de trabalho, construiu e publicou os três pacotes com sucesso e sem tag `latest`. Nenhum Compose de produção foi iniciado.

O aplicativo já usa o cliente do servidor próprio desde a F61. O receptor Drive e seus testes históricos foram movidos para
`archive/beta/drive-receiver`; o endpoint beta alternativo do Worker, sua tabela D1 e os testes de ingestão também foram
removidos, pois não tinham mais cliente após a migração. Um teste de regressão confirma que a rota antiga retorna 404. O
Worker continua apenas com a base coletiva pública. P-12 deixa a lista de
ações pendentes. O marcador de host legado e seu teste de migração permanecem no app para impedir que configurações antigas
voltem a enviar ao Apps Script. A entrada em produção, credenciais, domínio, imagem de uso real e sessão continuam tarefas
da F67 com o usuário.
