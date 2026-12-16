# Go-live assistido do servidor beta

Este roteiro é a F67 e deve ser executado com o responsável presente. A F66 preparou e testou o código, mas não criou
contas, domínio, túnel, segredos, imagem de produção ou servidor ativo. Pare se algum gate P-13, P-14, P-16, P-17 ou P-18
estiver pendente. Não copie valores reais para este repositório, tickets, screenshots ou logs.

Para o detalhe operacional de cada script, consulte [`OPERACAO.md`](OPERACAO.md). O servidor roda somente durante sessões
combinadas com os testadores.

## 1. Escolha o acesso externo — P-14

Escolha uma das duas opções antes de preencher o `.env`:

### Cloudflare com domínio próprio

1. Registre um domínio e crie a conta Cloudflare que ficará sob controle do responsável.
2. Em Zero Trust, crie o túnel `novais` e guarde o token para `CLOUDFLARE_TUNNEL_TOKEN` no `.env` privado.
3. Crie os hosts `api.<dominio>` e `painel.<dominio>`, ambos roteados para `http://web:8080` dentro do Compose.
4. Crie uma política Access para `painel.<dominio>` que permita somente o e-mail do responsável. A API usa o próprio token
   por instalação; não a coloque atrás do Access.
5. Defina `API_DOMAIN=api.<dominio>` e `PANEL_DOMAIN=painel.<dominio>`.

### Tailscale sem domínio comprado

1. Crie uma conta Tailscale, habilite MagicDNS, HTTPS/certificados e Funnel na política da tailnet.
2. Crie uma auth key para o nó do servidor e guarde-a somente em `TAILSCALE_AUTH_KEY` no `.env` privado. Defina
   `TAILSCALE_HOSTNAME=novais-server` ou outro nome disponível.
3. O serviço publica somente a API no Funnel. O painel permanece na tailnet, na porta HTTPS 8443; limite o acesso aos
   dispositivos do responsável na política da tailnet.
4. Use o nome MagicDNS completo (por exemplo, `novais-server.sua-tailnet.ts.net`) em `API_DOMAIN` e `PANEL_DOMAIN`.
   Selecione `-Profile tailscale` nos comandos PowerShell abaixo.

Não habilite Cloudflare e Tailscale ao mesmo tempo. Os scripts conferem que o perfil e os endereços selecionados concordam.

## 2. Prepare imagens e configuração privada

1. Abra a execução de `Server images` correspondente à tag `server-vX.Y.Z` validada. Copie os três digests imutáveis do
   resumo da execução. Os nomes são `novais-server-api`, `novais-server-web` e `novais-server-backup`; use o mesmo tag e
   digest para as três imagens. A workflow não publica `latest`.
2. Se os pacotes GHCR estiverem privados, crie um token GitHub com `read:packages` e autentique o Docker. Digite o token
   no prompt, sem colocá-lo nos argumentos do comando:

   ```powershell
   docker login ghcr.io --username SEU_USUARIO_GITHUB
   ```

3. Copie o exemplo e abra o arquivo privado. Execute a partir da raiz do clone:

   ```powershell
   Copy-Item .\server\deploy\.env.example .\server\deploy\.env
   notepad .\server\deploy\.env
   ```

4. Preencha `SERVER_VERSION` e as imagens usando este formato, substituindo cada placeholder pelo tag e digest copiados:

   ```text
   SERVER_API_IMAGE=ghcr.io/victor-novais/novais-server-api:server-vX.Y.Z@sha256:<digest-api>
   SERVER_WEB_IMAGE=ghcr.io/victor-novais/novais-server-web:server-vX.Y.Z@sha256:<digest-web>
   SERVER_BACKUP_IMAGE=ghcr.io/victor-novais/novais-server-backup:server-vX.Y.Z@sha256:<digest-backup>
   ```

5. Gere valores aleatórios separados para `POSTGRES_PASSWORD` e `BETA_TOKEN_PEPPER`:

   ```powershell
   [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
   ```

   Gere valores Base64 separados para `ADMIN_TOTP_ENCRYPTION_KEY` e `WEBHOOK_ENCRYPTION_KEY`:

   ```powershell
   [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
   ```

   Não reutilize valores entre os campos. Guarde-os num cofre de senhas e mantenha-os estáveis entre reinicializações.
6. Gere a chave de backup num computador/dispositivo offline e mantenha a identidade privada fora do host do servidor:

   ```powershell
   age-keygen -o D:\offline\novais-age-identity.txt
   age-keygen -y D:\offline\novais-age-identity.txt
   ```

   Copie somente o destinatário público `age1...` para `AGE_RECIPIENT` no `.env`. Não copie a identidade privada para o
   clone, `.env`, volume Docker ou log.
7. Defina `RCLONE_REMOTE` depois de configurar o P-17. Deixe vazios os campos de integrações opcionais que não escolheu.
   Mantenha `.env` e `server/deploy/rclone/rclone.conf` fora de backups públicos e do Git.

## 3. Prepare o backup externo — P-17

No host do servidor, configure o remote no arquivo privado e escreva o nome do remote mais diretório em `RCLONE_REMOTE` no
`.env`:

```powershell
rclone config --config .\server\deploy\rclone\rclone.conf
```

Exemplo de valor, se esse for o destino escolhido: `drive:novais-backups`. A cópia é cifrada com `age` antes do envio.
Sem remote externo configurado, os backups ficam somente no volume local.

## 4. Confira a prévia e inicie uma sessão

Use o perfil escolhido em P-14. `-WhatIf` não inicia Docker nem altera o servidor:

```powershell
pwsh -NoProfile -File .\server\scripts\start.ps1 -Profile cloudflare -Label 'beta com grupo 1' -WhatIf
```

Depois de conferir a prévia e todos os valores, remova `-WhatIf` para iniciar:

```powershell
pwsh -NoProfile -File .\server\scripts\start.ps1 -Profile cloudflare -Label 'beta com grupo 1'
```

Para Tailscale, troque `cloudflare` por `tailscale`. O script valida o Compose, espera `/health/ready`, confirma as rotas
Tailscale quando aplicável e registra a sessão. Confira a API em `https://<API_DOMAIN>/health` e o painel em
`https://<PANEL_DOMAIN>`; no Tailscale, o painel usa `https://<PANEL_DOMAIN>:8443`. Não prossiga enquanto o estado de
prontidão estiver vermelho.

## 5. Crie o administrador — P-18

No terminal PowerShell aberto na raiz do clone, rode o comando do perfil escolhido:

```powershell
$adminEmail = Read-Host 'E-mail do administrador'
docker compose --project-name novais --env-file .\server\deploy\.env --file .\server\deploy\compose.yaml --profile cloudflare exec api novais-server admin create --email $adminEmail
```

Para Tailscale, troque o perfil `cloudflare` por `tailscale`.

O CLI mostra uma senha inicial e um URI TOTP uma única vez. Salve a senha num cofre e cadastre o TOTP num autenticador
privado. Não cole a saída em logs nem screenshots. Entre no painel; a senha/TOTP da aplicação continuam obrigatórios mesmo
com Cloudflare Access ou Tailscale.

## 6. Configure alertas opcionais — P-16

O `WEBHOOK_ENCRYPTION_KEY` já deve estar no `.env` antes de iniciar a API. Entre em **Administração → Webhook**, informe a
URL HTTPS permitida do Discord ou Telegram e salve. O painel mostra apenas estado/host; a URL completa é cifrada no banco e
nunca é retornada. Revise as permissões do canal/bot antes de ativar. A CI valida o envio; no go-live, confirme a configuração
na tela e verifique a entrega quando surgir um alerta real. Se não quiser webhook, mantenha o campo vazio.

## 7. Crie o código e prepare o exe — P-13

1. Gere um código aleatório por sessão. O valor só é mostrado uma vez:

   ```powershell
   docker compose --project-name novais --env-file .\server\deploy\.env --file .\server\deploy\compose.yaml --profile cloudflare exec api novais-server beta-code create --label beta-1
   ```

   Troque o perfil se escolheu Tailscale. Guarde o código em um cofre temporário até cadastrá-lo nos segredos; o banco
   mantém apenas o hash.
2. Cadastre os dois segredos no repositório GitHub. O `gh` abre um prompt para cada valor; não use `--body` com valores
   reais nem os coloque no histórico do terminal:

   ```powershell
   gh secret set NOVAIS_SERVER_URL
   gh secret set NOVAIS_BETA_CODE
   ```

   Informe `https://<API_DOMAIN>` no primeiro e o código recém-gerado no segundo.
3. Gere um artefato de teste oficial sem publicar release:

   ```powershell
   gh workflow run release.yml --ref main --field version=0.1.0
   gh run list --workflow release.yml --limit 5
   gh run download <run-id> --name release-0.1.0
   ```

   `SIGNING_PFX_BASE64` e `SIGNING_PFX_PASSWORD` continuam necessários para distribuir uma release pública assinada; não
   crie tag `v*` até o gate de assinatura de código estar resolvido.
4. No Windows de teste, localize o exe baixado e aceite separadamente o consentimento do beta. Confira a configuração e a
   conectividade sem enviar relatório:

   ```powershell
   $exe = Get-ChildItem . -Recurse -Filter 'NOVAIS boost.exe' | Select-Object -First 1 -ExpandProperty FullName
   & $exe --beta-status --testar
   ```

   A tela deve mostrar o host do servidor, consentimento ativo, instalação e servidor online. Rode então uma sessão de
   simulação consentida. Verifique no painel se o relatório chegou; não aplique ajustes reais durante a validação do
   go-live. `--testar` consulta `/health`; ele não envia relatório e não executa ajustes.

## 8. Verifique retenção, encerramento e fila atrasada

Com os serviços de produção ligados, confira primeiro os backups isolados e a restauração sem tocar no banco `novais`:

```powershell
pwsh -NoProfile -File .\server\scripts\restore-test.ps1 -WhatIf
pwsh -NoProfile -File .\server\scripts\restore-test.ps1
```

Depois encerre a sessão. O script só para os containers depois de confirmar backup cifrado:

```powershell
pwsh -NoProfile -File .\server\scripts\stop.ps1 -Profile cloudflare -WhatIf
pwsh -NoProfile -File .\server\scripts\stop.ps1 -Profile cloudflare
```

Com o servidor desligado, faça uma sessão curta em modo de simulação com consentimento; o app deve guardar o relatório na
fila local e mostrar servidor offline com:

```powershell
& '.\NOVAIS boost.exe' --beta-status --testar
```

Reinicie o servidor com o comando `start.ps1` da seção 4 e abra o app novamente para o Guardian tentar a fila. Confirme no
painel que a execução aparece como recebida com atraso. Se falhar, mantenha a fila local e investigue os logs privados antes
de repetir a sessão.

## Encerramento

Depois de conferir a execução atrasada, use `stop.ps1` para produzir backup cifrado, registrar o fim da sessão e desligar os
serviços. Preserve a identidade `age` offline. Para atualizações futuras, use `update.ps1 -AgeIdentityPath <identidade>`:
ele exige backup antes da troca e restaura banco/imagens anteriores se `/health/ready` não voltar.
