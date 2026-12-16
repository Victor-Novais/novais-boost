import { defineConfig } from '@playwright/test'

const serverE2eUrl = process.env.NOVAIS_E2E_BASE_URL
const caddySecurityTest = Boolean(process.env.NOVAIS_CSP_PANEL_URL)
const hostResolverRule = serverE2eUrl
  ? 'MAP localhost 127.0.0.1'
  : caddySecurityTest ? 'MAP painel.example.invalid 127.0.0.1' : undefined

export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: Boolean(process.env.CI),
  retries: process.env.CI ? 1 : 0,
  reporter: 'list',
  use: {
    baseURL: serverE2eUrl ?? 'http://127.0.0.1:5173',
    launchOptions: hostResolverRule ? {
      args: [`--host-resolver-rules=${hostResolverRule}`],
    } : undefined,
    trace: 'retain-on-failure',
  },
  webServer: process.env.NOVAIS_CSP_PANEL_URL || serverE2eUrl ? undefined : {
    command: 'pnpm run dev --host 127.0.0.1 --port 5173',
    url: 'http://127.0.0.1:5173',
    reuseExistingServer: !process.env.CI,
    timeout: 30_000,
  },
})
