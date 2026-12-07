# Backend da base anônima (F21)

Cloudflare Workers + D1. Endpoints:

| Método | Caminho | O que faz |
|---|---|---|
| `POST` | `/v1/results` | Recebe o resultado de um "Provar ajustes" (formato `CommunityResult` do app). Campos extras são recusados. |
| `GET` | `/v1/evidence?cpu=...&gpu=...` | Média e IC 95% da mudança no 1% low por ajuste, para aquela CPU e GPU. Ajustes com menos de 3 resultados não aparecem. |
| `POST` | `/v1/beta-report` | Receptor alternativo dos relatórios beta: valida o convite, consentimento e schema, grava o relatório em `beta_reports` e aceita `action: "delete"` para apagar os dados de uma instalação. |

O app só promove um ajuste a `measured` com **N ≥ 30** e o intervalo inteiro acima de zero (`Community.IsProven`).

## Publicar

```
cd backend
npm test                                  # node --test (lógica pura)
npx wrangler d1 create novais-boost-results   # cole o database_id no wrangler.toml
npm run db:init
npm run deploy
```

Depois, no app, o endereço publicado (ex.: `https://novais-boost-results.<conta>.workers.dev`) vai em
`CommunityClient.DefaultEndpoint` (para todos) ou em `community.endpoint` no `settings.json` (só neste PC).
Enquanto não houver endereço, o app não mostra a tela de consentimento e não envia nada.

### Receptor beta alternativo (F55.6)

Após a revisão e provisionamento do responsável por P-07, cadastre o mesmo código aleatório dos convites como segredo do
Worker, sem o colocar em `wrangler.toml`, GitHub ou no repositório:

```powershell
npx wrangler secret put BETA_CODE
```

O segredo só é lido em `env.BETA_CODE`. Configure nos convites o endpoint HTTPS terminado em
`/v1/beta-report`. O Worker aceita o mesmo envelope v1 do Apps Script, corpos de até 256 KiB e no máximo 20 envios por
instalação por dia UTC. A ação `delete` remove todas as linhas daquele ID da tabela `beta_reports`; o convite e o código
nunca entram no D1. A resposta de exclusão só confirma sucesso depois de a instrução D1 terminar. Os relatórios são
pseudonimizados e ficam separados da base agregada pública; a retenção deve ser aprovada pelo responsável em P-07 antes de
qualquer implantação. A rota ainda não foi publicada nem configurada com segredo real.

## Painel público e promoção (F32)

- `GET /v1/summary`: agregados por classe de hardware (par de fabricantes), nunca modelos. Ajustes com menos de 3 resultados na classe não aparecem.
- `backend/public/index.html`: a página que lê `/v1/summary` (publicada junto com o Worker por `[assets]` no `wrangler.toml`).
- `worse` em `/v1/evidence`: quantos resultados vieram `Worse`. Um ajuste só é promovido a `measured` com N ≥ 30, IC acima de zero e `worse` igual a zero.
- Testes locais, sem deploy: `npm test` (usam um D1 de mentira).

## Privacidade

Nenhuma coluna guarda IP, nome, e-mail, número de série, nome do PC ou lista de programas; a data é só o mês.
Mantenha o `observability` desligado no `wrangler.toml`. Política completa: [docs/PRIVACIDADE.md](../docs/PRIVACIDADE.md).
