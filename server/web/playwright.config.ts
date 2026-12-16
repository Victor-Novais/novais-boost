import { defineConfig } from '@playwright/test'

const serverE2eUrl = process.env.NOVAIS_E2E_BASE_URL
const caddySecurityTest = Boolean(process.env.NOVAIS_CSP_PANEL_URL)

export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: Boolean(process.env.CI),
  retries: process.env.CI ? 1 : 0,
  reporter: 'list',
  use: {
    baseURL: serverE2eUrl ?? 'http://127.0.0.1:5173',
    extraHTTPHeaders: serverE2eUrl ? { Host: process.env.NOVAIS_E2E_PANEL_HOST ?? 'painel.example.invalid' } : undefined,
    launchOptions: caddySecurityTest ? {
      args: ['--host-resolver-rules=MAP painel.example.invalid 127.0.0.1, MAP api.example.invalid 127.0.0.1'],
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
