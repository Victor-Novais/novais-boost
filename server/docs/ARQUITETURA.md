# Arquitetura do NOVAIS Server

Este documento descreve a topologia da seção 3 e a organização de código da seção 4 do `PLANO_PARTE7_SERVIDOR.md`. Os
serviços são construídos por fase. Nenhuma conta, domínio, túnel ou servidor de produção foi configurado nesta etapa.

## 3. Topologia

```mermaid
flowchart LR
    app[App NOVAIS boost] -->|HTTPS POST /v1/*| tunnel[Cloudflare Tunnel]
    admin[Desenvolvedor] -->|HTTPS| access[Cloudflare Access]
    access --> tunnel
    tunnel --> caddy[Caddy no serviço web :8080]
    caddy -->|api.<dominio> /v1/* e /health| api[NovaisBoost.Server.Api :8080]
    caddy -->|painel.<dominio> /api/*| api
    caddy -->|painel.<dominio> /*| panel[Arquivos estáticos do painel]
    api -->|rede interna, sem porta publicada| postgres[(PostgreSQL 17 :5432)]
    api -. valida o mesmo contrato .-> contracts[NovaisBoost.Contracts]
    backup[Backup sob demanda] -->|pg_dump| postgres
    backup -->|age + rclone| destination[Destino privado do usuário]
    tailscale[Tailscale, perfil opcional] -. namespace de rede compartilhado .-> caddy
```

O serviço `web` contém o Caddy e os arquivos estáticos do painel. O Caddy escuta HTTP na porta 8080 dentro da rede Docker
como usuário sem privilégios; o tráfego público chega pelo túnel, e a conexão de saída até o túnel já está protegida. O
host da API encaminha apenas
`/v1/*` e `/health`; `/health/ready` permanece interno. O host do painel encaminha `/api` e `/api/*` à API e serve os
demais caminhos como arquivos do painel.

No perfil Tailscale, o mesmo Caddy também abre o listener `:8081`, que encaminha somente `/v1/*` e `/health`; a configuração
Serve envia HTTPS/443 do Funnel para esse listener. HTTPS/8443 encaminha para `:8080` apenas dentro da tailnet, preservando
o acesso privado ao painel. A configuração versionada está em `deploy/tailscale/serve.json`; `start.ps1` confirma os
destinos antes de abrir a sessão. Esse perfil usa networking em userspace e não adiciona `NET_ADMIN`, `NET_RAW` ou
`/dev/net/tun` ao host.

Cloudflare Access, WAF e limite por IP são configurados na conta Cloudflare e apontam para o túnel; eles não são recursos
provisionados pelo Compose. Access protege o host do painel, e a aplicação também exige sua própria sessão autenticada.
Essas configurações externas dependem do domínio e da conta do usuário e ainda não foram criadas.

O `postgres` está na rede `database`, marcada como interna, sem publicação de porta. A API é o único serviço normal com
acesso simultâneo ao banco e ao Caddy; não há porta direta para a API no host. `cloudflared` só entra no perfil
`cloudflare`. O perfil `tailscale` compartilha o namespace do `web`, usa a auth key privada do `.env` e exige MagicDNS,
certificados HTTPS e permissão Funnel na tailnet; `API_DOMAIN` e `PANEL_DOMAIN` usam o mesmo hostname MagicDNS completo.
A porta 443 é pública somente para rotas do app; 8443 fica privada à tailnet. Ambos os perfis são opt-in e dependem de
credenciais e configuração que o usuário ainda precisa fornecer.

O projeto Compose de produção se chama `novais` por padrão e só será iniciado pelos comandos de operação durante sessões de
teste. A imagem de desenvolvimento do Postgres é um compose separado (`novais-dev`) e publica somente
`127.0.0.1:5433`. Testes que iniciarem contêineres devem usar um nome próprio, por exemplo `novais-test-<id>`, e removê-lo
ao terminar.

| Componente | Tecnologia e responsabilidade |
|---|---|
| API | .NET 10, ASP.NET Core minimal API; valida, redige, autentica e recebe os contratos compartilhados. Imagem final não root. |
| Data | EF Core 10 + Npgsql; DbContext, migrations, projeção, consultas e retenção. |
| Banco | PostgreSQL 17, rede interna e volume persistente. |
| Painel e proxy | React 19, Vite, TypeScript estrito, shadcn/ui, TanStack Router/Query/Table e Recharts; servido pelo Caddy. |
| CLI | Comandos administrativos para contas, códigos, reprocessamento, retenção, exportação e dados de demonstração. |
| Backup | `pg_dump`, cifra com `age` e cópia via `rclone`; perfil opt-in, acionado no desligamento e por pedido. Arquivos locais e remotos mantêm os 30 mais recentes. |
| Túnel | cloudflared ou Tailscale, ativado por perfil e sem porta pública publicada no host. |
| Contrato | `NovaisBoost.Contracts` compartilhado pelo app e API; `RunReportValidator` e redator de privacidade iguais nos dois lados. |
| Logs | Serilog em JSON no stdout; Docker controla rotação. Nenhum IP de cliente é persistido. |

As referências de imagem carregam uma tag versionada e digest. `server/deploy/.env.example` usa digests zero apenas como
marcadores: substitua-os pelos valores publicados pelo workflow de release antes de iniciar qualquer serviço. Valores e
segredos reais ficam em `server/deploy/.env`, arquivo ignorado pelo Git.

## 4. Organização do repositório

```text
src/
  NovaisBoost.Contracts/          contrato portátil compartilhado
  NovaisBoost.Core/               motor Windows, referencia Contracts
  NovaisBoost.App/                terminal
  NovaisBoost.Gui/                interface Avalonia
tests/
  NovaisBoost.Contracts.Tests/    validação, JSON e privacidade, cobertura mínima de 95%
  NovaisBoost.Tests/              Core
  NovaisBoost.App.Tests/          App e adaptadores
server/
  NovaisBoost.Server.sln
  Directory.Build.props           net10.0, nullable, analisadores como erro, versão independente
  src/
    NovaisBoost.Server.Api/       rotas, autenticação, limites e serviços
    NovaisBoost.Server.Data/      DbContext, entidades, migrations, projeção e consultas
    NovaisBoost.Server.Cli/       administração, reprocessamento, retenção e exportação
  tests/
    NovaisBoost.Server.Tests/             testes unitários
    NovaisBoost.Server.IntegrationTests/  WebApplicationFactory e PostgreSQL em contêiner
  web/                            painel React/Vite instalado por pnpm
    src/routes · src/components · src/api (gerado do OpenAPI) · e2e/
  deploy/
    compose.yaml · compose.dev.yaml · Caddyfile · .env.example
    cloudflared/config.example.yml · backup/Dockerfile · backup/backup.sh · backup/restore.sh
  scripts/
    start.ps1 · stop.ps1 · update.ps1 · logs.ps1 · backup-now.ps1 · restore-test.ps1 · dev.ps1 · fake-client.ps1
  docs/
    ARQUITETURA.md · API.md · openapi.json · OPERACAO.md · SEGURANCA.md · GO-LIVE.md · PAINEL.md
.github/workflows/
  ci.yml                  build e testes do app; não executa em mudanças isoladas de server/**
  server.yml              build, testes, Compose, imagens e secret scan do servidor
  server-release.yml      publicação GHCR por tag server-vX.Y.Z, após a implementação de release
```

Os arquivos são adicionados nas fases indicadas no plano: a API de ingestão em F59, banco e projeção em F60, envio do app
em F61, painel em F62–F63, operação e backup em F64 e o workflow de publicação e roteiro final em F66. A imagem de backup
é construída em F64.2 e permanece opt-in no perfil `backup`.

## Persistência e consultas (F60)

O modelo PostgreSQL mantém as 16 tabelas da seção 6 do plano. As migrations criam o esquema, as quatro visões materializadas
(`mv_tweak_stats`, `mv_rule_stats`, `mv_version_stats` e `mv_hw_stats`) e a configuração `retention_months=12`. Relatórios
brutos só entram depois da redação e são gravados na mesma transação das execuções projetadas e da atualização da instalação;
o SHA-256 único torna o reenvio idempotente. A projeção pode ser refeita pela CLI `novais-server reprocess`.

`StatsRefresher` atualiza as visões a cada cinco minutos; `RetentionJob` executa a limpeza ao iniciar e a cada 24 horas. A
retenção aceita de 1 a 120 meses, registra contagens genéricas na auditoria e remove dados em cascata sem copiar IDs de
instalação para o log. Consultas de execuções usam cursor opaco versionado, ordenação estável por `started_at` e `id`, e
limite máximo de 100 linhas por página.
