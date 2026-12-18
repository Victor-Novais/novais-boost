# Operação do servidor beta

O NOVAIS Server fica desligado fora das sessões combinadas com os testadores. Os comandos abaixo foram preparados para
PowerShell 7 no Windows com Docker Desktop em modo de contêineres Linux. Eles operam o projeto fixo `novais`; revise a
linha exibida por `-WhatIf` antes da primeira execução. Não rode um `docker compose down` genérico sem conferir o projeto.

## 1. Preparar o computador e os segredos

1. Atualize o clone e confira que está na versão do servidor desejada. As imagens devem usar tag de release e digest
   SHA-256 imutáveis publicados no GHCR; os digest `000…000` do exemplo são marcadores e não iniciam imagens.
2. Copie `server/deploy/.env.example` para `server/deploy/.env`. Esse `.env` é local e ignorado pelo Git.
3. Preencha `SERVER_API_IMAGE`, `SERVER_WEB_IMAGE` e `SERVER_BACKUP_IMAGE` com as referências imutáveis da mesma release.
4. Gere um segredo aleatório de pelo menos 32 bytes para `POSTGRES_PASSWORD` e `BETA_TOKEN_PEPPER`. Gere chaves de 32 bytes
   em Base64 para `ADMIN_TOTP_ENCRYPTION_KEY` e, se usar webhook, `WEBHOOK_ENCRYPTION_KEY`. Mantenha os valores fora do
   repositório e estáveis entre reinicializações. Não compartilhe o `.env`.
   Em PowerShell 7, gere um valor novo por segredo com:

   ```powershell
   [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
   ```

   Copie cada saída diretamente ao `.env` privado; não reutilize o mesmo valor entre chaves.
5. Gere o par de backup com `age-keygen -o 'D:\offline\novais-age-identity.txt'` e obtenha o destinatário público com
   `age-keygen -y 'D:\offline\novais-age-identity.txt'`. Coloque apenas o `age1…` em `AGE_RECIPIENT`; guarde a identidade privada offline,
   fora do clone e do computador que executa o servidor. O script de atualização exige essa identidade para um rollback.
6. Escolha **um** perfil de rede e preencha somente sua credencial no `.env`. As duas opções e seus endereços são descritos
   abaixo. As credenciais de túnel nunca entram em argumentos de linha de comando, issues ou logs.

O campo `POSTGRES_PASSWORD` é a senha local do banco. O pepper, a chave TOTP e a credencial do túnel têm finalidades
distintas e não devem ser reutilizados. O arquivo `.env.example` contém somente valores demonstrativos.

## 2. Escolher e configurar o acesso

### Cloudflare Tunnel (recomendado)

- Escolha dois hostnames HTTPS distintos e configure-os em `API_DOMAIN` e `PANEL_DOMAIN`.
- No painel Zero Trust da Cloudflare, crie o túnel e duas rotas públicas, ambas apontando para `http://web:8080` dentro da
  rede do Compose: `api.<dominio>` e `painel.<dominio>`. `web` é o nome real do serviço Caddy; a porta `8080` é interna.
- Guarde o token em `CLOUDFLARE_TUNNEL_TOKEN`. Crie uma política Cloudflare Access para o host do painel, permitindo apenas
  o e-mail do responsável. A API não passa por Access; o Caddy deixa no host da API somente `/v1/*` e `/health`.
- O painel encaminha `/api` à API e serve o frontend nos outros caminhos. A API ainda exige login, senha, TOTP e sessão mesmo
  quando Access está ativo.

### Tailscale Funnel (API pública; painel privado à tailnet)

- Crie uma auth key no administrador Tailscale, guarde-a em `TAILSCALE_AUTH_KEY` e defina `TAILSCALE_HOSTNAME`.
- Habilite MagicDNS, HTTPS/certificados e Funnel na política da tailnet; limite o acesso ao painel na política da tailnet
  aos dispositivos do responsável. O [guia do Tailscale Serve](https://tailscale.com/docs/features/tailscale-serve) e o
  [guia do Funnel](https://tailscale.com/docs/features/tailscale-funnel) descrevem esses requisitos. A configuração versionada
  `server/deploy/tailscale/serve.json` publica somente a API em HTTPS/443 pelo Funnel; `/api` e os demais caminhos são
  negados nesse listener. O HTTPS/8443 serve o painel somente a dispositivos com acesso à tailnet.
- Depois que o nó aparecer na tailnet, use seu nome MagicDNS completo (por exemplo,
  `novais-server.sua-tailnet.ts.net`) como **ambos** `API_DOMAIN` e `PANEL_DOMAIN`. O script confere essa correspondência e
  espera o Tailscale aplicar a configuração pública da API e privada do painel antes de registrar a sessão.
- `start.ps1 -Profile tailscale` mostra `https://<host>` para a API e `https://<host>:8443` para o painel. Só o administrador
  precisa estar na tailnet para abrir o painel; os testadores usam a URL pública da API sem instalar Tailscale.

O Caddy não aceita dois sites com o mesmo nome e porta. Por isso, no perfil Tailscale os scripts definem `WEB_API_HOST` com um
nome interno sem uso. Para subir ou recriar o servidor, use `start.ps1` ou `update.ps1`, e não `docker compose up` direto.

O perfil Cloudflare usa hostnames distintos e o perfil Tailscale usa o mesmo MagicDNS hostname com portas distintas. A CI
valida o roteamento Caddy de ambos e não precisa de credenciais reais para isso.

## 3. Iniciar e acompanhar uma sessão

Abra PowerShell 7 na raiz do clone. A prévia não chama Docker, não inicia processos e não altera estado:

```powershell
pwsh -NoProfile -File .\server\scripts\start.ps1 -Profile cloudflare -Label 'beta com grupo 1' -WhatIf
```

Depois de conferir a prévia, inicie a sessão real. Para Tailscale, troque o perfil:

```powershell
pwsh -NoProfile -File .\server\scripts\start.ps1 -Profile cloudflare -Label 'beta com grupo 1'
```

O script valida o `.env`, tenta iniciar o Docker Desktop oculto se necessário, valida o Compose, sobe os serviços, aguarda
`/health/ready` e registra a sessão em `server_sessions`. As migrations são aplicadas pela API. A sessão só é registrada
depois da prontidão; no perfil Tailscale, o script também espera que o Funnel e a rota privada do painel estejam configurados.
Anote as URLs exibidas e compartilhe-as com os testadores. Não exponha uma URL privada do painel fora do grupo autorizado.

Crie o primeiro administrador com o e-mail do responsável e cadastre o segredo TOTP no autenticador:

```powershell
docker compose --project-name novais --env-file .\server\deploy\.env --file .\server\deploy\compose.yaml --profile cloudflare exec api novais-server admin create --email admin@example.invalid
```

Se a senha inicial for perdida ou precisar ser rotacionada, gere uma nova senha aleatória pelo CLI. O comando revoga as sessões
e desafios de login existentes, registra a ação e mostra a senha somente uma vez:

```powershell
docker compose --project-name novais --env-file .\server\deploy\.env --file .\server\deploy\compose.yaml --profile cloudflare exec api novais-server admin reset-password --email admin@example.invalid
```

Crie um código beta para a sessão e entregue-o pelo canal privado de convite:

```powershell
docker compose --project-name novais --env-file .\server\deploy\.env --file .\server\deploy\compose.yaml --profile cloudflare exec api novais-server beta-code create --label beta-1
```

Use `--profile tailscale` nos dois comandos Compose se iniciou pelo Tailscale. Substitua o e-mail de demonstração antes
de executar o comando de criação do administrador. Entre no painel, confira a sessão ativa e
acompanhe relatórios e envios atrasados. O app mantém relatórios consentidos na fila local se o servidor estiver desligado.

Para inspecionar o estado sem mudar os serviços:

```powershell
pwsh -NoProfile -File .\server\scripts\logs.ps1 -Profile cloudflare -Service api -Tail 100
pwsh -NoProfile -File .\server\scripts\logs.ps1 -Profile cloudflare -Service web -Tail 100 -Follow
```

`logs.ps1` aceita `api`, `web`, `postgres`, `cloudflared` ou `tailscale`, quantidade de linhas e `-Follow`. Logs são saída
dos serviços; não copie linhas para um canal público antes de revisar.

## 4. Backup e desligamento

Crie um backup cifrado durante uma sessão quando necessário:

```powershell
pwsh -NoProfile -File .\server\scripts\backup-now.ps1 -WhatIf
pwsh -NoProfile -File .\server\scripts\backup-now.ps1
```

O backup contém um `pg_dump` cifrado com `age`; os 30 mais recentes ficam no volume local e, se `RCLONE_REMOTE` e o arquivo
privado `server/deploy/rclone/rclone.conf` estiverem configurados, também no destino externo. Para criar o remote diretamente
nesse arquivo privado, execute `rclone config --config .\server\deploy\rclone\rclone.conf` e preencha `RCLONE_REMOTE` com
o nome do remote e diretório, por exemplo `drive:novais-backups`. Sem remote configurado, a cópia fica somente local e
cifrada. A chave privada de `age` não é montada durante o backup.

Ao encerrar a sessão, o script só marca `backup_ok=true` e executa Compose `down` se o contêiner confirmar a criação do
arquivo cifrado:

```powershell
pwsh -NoProfile -File .\server\scripts\stop.ps1 -Profile cloudflare -WhatIf
pwsh -NoProfile -File .\server\scripts\stop.ps1 -Profile cloudflare
```

Use `-Profile tailscale` se aplicável. O comando preserva os volumes de dados e o estado Tailscale. Se o backup falhar, os
serviços ficam ativos e a sessão não é marcada como concluída. Resolva a falha e tente novamente; não execute `down` manual
para contornar essa proteção.

Teste backup, retenção e restauração isolados antes do go-live ou após mudar o destino externo:

```powershell
pwsh -NoProfile -File .\server\scripts\restore-test.ps1 -WhatIf
pwsh -NoProfile -File .\server\scripts\restore-test.ps1
```

O teste cria o projeto aleatório `novais-test-backup-*`, usa uma identidade temporária e remove o projeto e os volumes no
`finally`. Ele não toca no projeto `novais`. Para restaurar um backup de produção, pare o servidor, faça outro backup do
estado atual, confira que a identidade offline corresponde ao destinatário e execute o subcomando `backup restore` apenas
com `--confirm-database-replacement`, seguindo `server/deploy/backup/restore.sh`. A restauração substitui o banco apontado;
confirme duas vezes o projeto `novais` e o nome do arquivo antes de usar a identidade privada. O restore de produção exige
que API/painel estejam parados e que o Postgres esteja iniciado; este exemplo presume os valores de banco do `.env.example`:

```powershell
$identity = 'D:\offline\novais-age-identity.txt'
$compose = @('--project-name', 'novais', '--env-file', '.\server\deploy\.env', '--file', '.\server\deploy\compose.yaml', '--profile', 'backup')
docker compose @compose up -d postgres
docker compose @compose exec postgres pg_isready -U novais -d novais
docker compose @compose run --rm --no-deps --volume "${identity}:/run/age/identity:ro" backup restore --file /backups/novais-1760000000-20261009T120000Z.dump.age --identity /run/age/identity --confirm-database-replacement
```

Troque o nome de exemplo pelo arquivo cifrado existente no volume. O restore cria um backup pré-restauração cifrado antes
de substituir o banco. Depois de conferir a prontidão, inicie uma nova sessão normalmente. Em uma falha de atualização,
`update.ps1` já faz esse restore de modo automatizado.

## 5. Atualizar imagens

Publique/seleciona uma release com imagens tagueadas e digests novos, atualize os três valores de imagem no `.env` e mantenha
a identidade privada offline disponível. Primeiro veja a operação planejada:

```powershell
pwsh -NoProfile -File .\server\scripts\update.ps1 -Profile cloudflare -AgeIdentityPath 'D:\offline\novais-age-identity.txt' -WhatIf
```

Então rode sem `-WhatIf` e informe a confirmação quando o PowerShell solicitar:

```powershell
pwsh -NoProfile -File .\server\scripts\update.ps1 -Profile cloudflare -AgeIdentityPath 'D:\offline\novais-age-identity.txt' -Confirm
```

O script captura os refs exatos de API/painel em execução, gera backup cifrado pré-atualização, baixa as imagens, aplica-as e
aguarda prontidão. Se a nova API ou a rota Tailscale não ficar pronta, para API/painel novos, restaura o dump e inicia os
refs anteriores. A identidade é montada só para leitura durante esse rollback. Se o rollback automático falhar, os volumes
ficam preservados para recuperação manual. Não desligue o computador durante o update.

## 6. Desenvolvimento local

`server/deploy/.env` também fornece as credenciais locais do Postgres. O modo dev usa o projeto isolado `novais-dev`, porta
127.0.0.1:5433, e abre janelas visíveis para API e painel. Por padrão semeia 10.000 execuções sintéticas; os dados são
somente demonstração:

```powershell
pwsh -NoProfile -File .\server\scripts\dev.ps1 -WhatIf
pwsh -NoProfile -File .\server\scripts\dev.ps1
pwsh -NoProfile -File .\server\scripts\dev.ps1 -NoSeed
pwsh -NoProfile -File .\server\scripts\dev.ps1 -SeedCount 500
pwsh -NoProfile -File .\server\scripts\dev.ps1 -NoSeed -ApiPort 8081
```

A API usa 127.0.0.1:8080 por padrão. Se outra aplicação já ocupar essa porta, passe `-ApiPort`; o painel em
127.0.0.1:5173 encaminha `/api` para a porta escolhida.

Feche as janelas da API e do painel ao terminar. Para parar o Postgres dev e preservar o volume, execute:

```powershell
docker compose --project-name novais-dev --env-file .\server\deploy\.env --file .\server\deploy\compose.dev.yaml down
```

Só acrescente `--volumes` quando quiser apagar deliberadamente os dados locais de desenvolvimento. Testes de integração usam
containers próprios da CI; `restore-test.ps1` cria e limpa outro projeto de teste.

## 7. Webhook e operação de falhas

Webhook é opcional. Configure `WEBHOOK_ENCRYPTION_KEY` no `.env` e depois grave a URL validada na tela Administração; a API
armazena o destino cifrado. A URL não é exibida de volta. O painel abre alertas por chave, atualiza evidências enquanto a
condição continua e fecha quando ela desaparece. `backup_stale` só existe se a política de sessão indicar backup vencido;
`server_disk` avisa acima de 85%.

Se a API não ficar pronta, consulte `logs.ps1 -Service api` e `logs.ps1 -Service postgres`; não marque sessão ou backup como
concluído manualmente. Se o túnel não ficar pronto, confira a credencial escolhida e o serviço do túnel. No perfil Tailscale,
confirme também a política Funnel, MagicDNS, HTTPS e os dois endpoints no `tailscale serve status --json`; a API pública é
porta 443 e o painel privado é 8443. Registre qualquer recuperação na auditoria administrativa do painel.

O procedimento assistido de configuração inicial, secrets de build e verificação ponta a ponta está em
[`GO-LIVE.md`](GO-LIVE.md). Regras de dados e exclusão estão em [`../../docs/PRIVACIDADE.md`](../../docs/PRIVACIDADE.md).
