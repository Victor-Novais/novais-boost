# Deploy do Worker e do D1 (P-07)

Este guia deixa o deploy reproduzível, mas não cria conta, banco, segredo nem publica o Worker. P-07 só passa quando o responsável provisionar Cloudflare e revisar privacidade, retenção e acesso.

## 1. Verificações locais sem credencial

```powershell
Set-Location backend
npm ci
npm test
npx wrangler --version
```

Os testes usam D1 falso e não fazem requests de produção. Preserve `observability.enabled = false` em `wrangler.toml`; a configuração evita habilitar os logs de observabilidade do Worker.

## 2. Provisionar depois de P-07

Entre na conta Cloudflare que o responsável aprovou e crie o D1. O comando abaixo altera a conta externa e deve ser executado apenas por essa pessoa:

```powershell
npm run db:init
npm run deploy
```

Antes desses dois comandos, entre na conta aprovada com `npx wrangler login`, crie o banco com `npx wrangler d1 create novais-boost-results` e copie o `database_id` retornado para `wrangler.toml`. Não copie tokens de acesso para esse arquivo. Revise nome, conta, permissões, retenção e endpoint antes de continuar.

Para habilitar o receptor beta alternativo, cadastre o código do beta como segredo sem argumento na linha de comando; o Wrangler solicita o valor interativamente:

```powershell
npx wrangler secret put BETA_CODE
```

Use em cada convite o endpoint HTTPS `/v1/beta-report` e o mesmo código. Não compartilhe o D1 com testadores. A configuração e o deploy desse segredo são parte de P-07 e não são feitos pelo agente.

## 3. Inicializar e publicar

`npm run db:init` aplica `schema.sql` no D1 remoto e `npm run deploy` publica o Worker e os assets estáticos. São operações remotas; não rode sem aprovação do proprietário da conta e revisão do conteúdo:

```powershell
npm run db:init
npm run deploy
```

Depois do deploy, guarde o host `https://<nome>.<conta>.workers.dev` em um cofre de configuração. Só atualize `CommunityClient.DefaultEndpoint` após revisar consentimento, política de privacidade e política de retenção. O app mantém o envio desligado até a pessoa ativar o opt-in.

## 4. Checagem pós-deploy pelo responsável

```powershell
$base = 'https://<worker-publicado>'
Invoke-RestMethod "$base/v1/summary"
Invoke-RestMethod "$base/v1/evidence?cpu=<classe-cpu>&gpu=<classe-gpu>"
```

Uma classe sem dados pode retornar agregados vazios. Não publique dados de máquinas, modelos exatos, nomes, caminhos, contas ou identificadores; os endpoints e o schema guardam somente classes amplas, jogo, ajuste, veredito, amostras, intervalo e mês.

## Rollback

Se aparecer erro, interrompa o uso do endpoint no cliente e siga o fluxo de rollback do Cloudflare Workers/D1 sob a conta do responsável. Não remova o banco como tentativa de rollback: isso apagaria os resultados aceitos. Registre o incidente e a decisão em `docs/DECISOES.md` antes de religar o opt-in.
