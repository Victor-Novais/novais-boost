# Painel web NOVAIS boost

Aplicação React do painel privado do beta. O contrato TypeScript é gerado de `server/docs/openapi.json`.

## Desenvolvimento

```powershell
pnpm install --frozen-lockfile
pnpm run generate:api
pnpm run dev
```

O servidor de desenvolvimento encaminha `/api` para `http://127.0.0.1:8080`. Defina `VITE_API_PROXY_TARGET` para usar
outra origem. A API e o PostgreSQL de desenvolvimento são iniciados pelo roteiro de `server/scripts/dev.ps1`.

## Verificações

```powershell
pnpm run lint
pnpm run typecheck
pnpm run test:coverage
pnpm run build
pnpm exec playwright install chromium
pnpm run e2e
```
