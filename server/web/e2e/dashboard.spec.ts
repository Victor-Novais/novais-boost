import { expect, test } from '@playwright/test'
import AxeBuilder from '@axe-core/playwright'
import { mockDashboardApi } from './mock-dashboard-api'

declare global {
  interface Window {
    __dashboardVitals?: { lcp: number | null; interactions: number[]; eventTimingSupported: boolean }
  }
}

const csrfToken = 'a'.repeat(43)

async function mockSession(page: import('@playwright/test').Page) {
  await page.route('**/api/me', (route) => route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify({ email: 'operator@example.invalid', csrfToken }),
  }))
}

test('protects the dashboard and completes both login steps', async ({ page }) => {
  await mockDashboardApi(page)
  let authenticated = false
  await page.route('**/api/me', (route) => route.fulfill({
    status: authenticated ? 200 : 401,
    contentType: 'application/problem+json',
    body: JSON.stringify(authenticated ? { email: 'operator@example.invalid', csrfToken } : { title: 'Unauthorized' }),
  }))
  await page.route('**/api/auth/login', (route) => route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify({ challengeToken: 'b'.repeat(43) }),
  }))
  await page.route('**/api/auth/totp', (route) => {
    authenticated = true
    return route.fulfill({
      status: 200,
      contentType: 'application/json',
      headers: { 'Set-Cookie': 'novais-admin-session=opaque-session; HttpOnly; Secure; SameSite=Strict; Path=/' },
      body: JSON.stringify({ csrfToken }),
    })
  })
  await page.route('**/api/auth/logout', async (route) => {
    expect(route.request().headers()['x-csrf-token']).toBe(csrfToken)
    await route.fulfill({ status: 204 })
  })

  await page.goto('/')
  await expect(page).toHaveURL(/\/entrar$/)
  await page.getByLabel('E-mail').fill('operator@example.invalid')
  await page.getByLabel('Senha').fill('senha-de-demonstracao')
  await page.getByRole('button', { name: 'Verificar senha' }).click()
  await expect(page.getByRole('heading', { name: 'Confirmar identidade' })).toBeVisible()
  await page.getByLabel('Código de 6 dígitos').fill('123456')
  await page.getByRole('button', { name: 'Confirmar código' }).click()
  await expect(page).toHaveURL('/')
  await expect(page.getByRole('heading', { name: 'Visão geral' })).toBeVisible()
  await page.getByRole('button', { name: 'Sair do painel' }).click()
  await expect(page).toHaveURL('/entrar')
})

test('shows the report activity and delayed submissions on a 10k run set', async ({ page }) => {
  await mockDashboardApi(page)
  await page.addInitScript(() => {
    window.__dashboardVitals = { lcp: null, interactions: [], eventTimingSupported: false }
    const lcpObserver = new PerformanceObserver((list) => {
      const entries = list.getEntries()
      const latest = entries.at(-1)
      if (latest && window.__dashboardVitals) window.__dashboardVitals.lcp = latest.startTime
    })
    lcpObserver.observe({ type: 'largest-contentful-paint', buffered: true })

    try {
      const eventObserver = new PerformanceObserver((list) => {
        if (window.__dashboardVitals) {
          window.__dashboardVitals.interactions.push(...list.getEntries().map((entry) => entry.duration))
        }
      })
      eventObserver.observe({ type: 'event', buffered: true, durationThreshold: 16 } as PerformanceObserverInit)
      window.__dashboardVitals.eventTimingSupported = true
    } catch {
      // Chromium without Event Timing cannot verify the local INP budget.
    }
  })
  await mockSession(page)
  await page.setViewportSize({ width: 1280, height: 900 })
  await page.goto('/?period=90d')
  await page.waitForLoadState('networkidle')

  await expect(page.getByRole('heading', { name: 'Relatórios recebidos por dia' })).toBeVisible()
  await expect(page.getByText('10.000 execuções no recorte aplicado')).toBeVisible()
  await expect(page.getByText(/relatórios chegaram com atraso/)).toBeVisible()
  await expect.poll(() => page.evaluate(() => window.__dashboardVitals?.lcp ?? null)).not.toBeNull()
  const lcp = await page.evaluate(() => window.__dashboardVitals?.lcp ?? null)
  expect(lcp, 'Largest Contentful Paint is available').not.toBeNull()
  expect(lcp, 'LCP stays below 2.5 seconds with 10,000 reports').toBeLessThan(2500)
  await page.getByRole('button', { name: 'Ativar tema escuro' }).click()
  await expect.poll(() => page.evaluate(() => window.__dashboardVitals?.interactions.length ?? 0)).toBeGreaterThan(0)
  const inpProbe = await page.evaluate(() => window.__dashboardVitals)
  expect(inpProbe?.eventTimingSupported, 'Chromium Event Timing is available').toBe(true)
  expect(inpProbe?.interactions.length, 'the theme toggle produced an interaction sample').toBeGreaterThan(0)
  expect(Math.max(...(inpProbe?.interactions ?? [])), 'sampled interaction stays below 200 ms').toBeLessThan(200)
  await page.getByRole('button', { name: 'Ativar tema claro' }).click()
  const initialScrollWidth = await page.evaluate(() => document.documentElement.scrollWidth)
  expect(initialScrollWidth).toBeLessThanOrEqual(1280)

  const desktopAxe = await new AxeBuilder({ page }).analyze()
  expect(desktopAxe.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id)).toEqual([])

  await page.getByRole('link', { name: 'Execuções', exact: true }).click()
  await expect(page).toHaveURL(/period=90d/)
  await expect(page.getByText('10.000 registros')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Próxima' })).toBeEnabled()
  await page.getByRole('button', { name: 'Carregar mais resultados' }).click()
  await expect(page.getByText('200 carregados')).toBeVisible()
  await page.getByRole('textbox', { name: /Buscar por PC/ }).fill('PC de demonstração 01')
  await expect(page.getByText(/registros/).first()).toContainText('834')

  await page.setViewportSize({ width: 390, height: 844 })
  await page.goto('/?period=90d')
  await page.waitForLoadState('networkidle')
  const mobileScrollWidth = await page.evaluate(() => document.documentElement.scrollWidth)
  expect(mobileScrollWidth).toBeLessThanOrEqual(390)
  const mobileAxe = await new AxeBuilder({ page }).analyze()
  expect(mobileAxe.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id)).toEqual([])
})

test('renders the twelve report sections and the PC timeline', async ({ page }) => {
  await mockDashboardApi(page)
  await mockSession(page)
  await page.goto('/execucoes/9ef1d66c-6f43-48d8-830b-a87000000001?period=90d')
  await expect(page.getByRole('heading', { name: 'JSON recebido' })).toBeVisible()
  await expect(page.getByRole('navigation', { name: 'Seções deste relatório' }).getByRole('link')).toHaveCount(12)

  const fourthPcId = 'f00d0000-0000-4000-8000-000000000004'
  await page.goto(`/pcs/${fourthPcId}?period=90d`)
  await expect(page.getByRole('heading', { name: 'Linha do tempo de execuções' })).toBeVisible()
  await expect(page.getByText('PC de demonstração 04', { exact: true }).first()).toBeVisible()
})

test('keeps theme and custom date filters usable', async ({ page }) => {
  await mockDashboardApi(page)
  await mockSession(page)
  await page.setViewportSize({ width: 1280, height: 900 })
  await page.goto('/')
  await page.getByRole('combobox', { name: 'Período' }).click()
  await page.getByRole('option', { name: 'Período personalizado' }).click()
  await page.getByLabel('Data inicial').fill('2026-12-15')
  await page.getByLabel('Data final').fill('2026-12-16')
  await expect(page).toHaveURL(/from=2026-12-15/)
  await expect(page).toHaveURL(/to=2026-12-16/)

  await page.getByRole('button', { name: 'Ativar tema escuro' }).click()
  await expect(page.locator('html')).toHaveClass(/dark/)
  await expect(page.locator('meta[name="theme-color"]')).toHaveAttribute('content', '#17121f')
})

test('analyses are filterable, exportable and admin changes are protected', async ({ page }) => {
  await mockDashboardApi(page)
  await mockSession(page)
  await page.setViewportSize({ width: 1280, height: 900 })
  await page.goto('/ajustes?period=30d&version=0.2.0-demo')
  await expect(page.getByRole('heading', { name: 'Ajustes' })).toBeVisible()
  await expect(page.getByRole('cell', { name: '28', exact: true })).toBeVisible()
  await page.getByRole('searchbox', { name: 'Buscar nesta tabela' }).fill('Plano de energia')
  await expect(page).toHaveURL(/analysisTables=/)
  await page.getByRole('button', { name: 'Ordenar por Ajuste' }).click()
  await expect(page).toHaveURL(/analysisTables=/)
  const tweaksAxe = await new AxeBuilder({ page }).analyze()
  expect(tweaksAxe.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id)).toEqual([])
  await page.getByRole('link', { name: 'Plano de energia equilibrado' }).click()
  await expect(page.getByRole('heading', { name: 'Plano de energia equilibrado' })).toBeVisible()
  await expect(page.getByText('Hardware incompatível')).toBeVisible()
  await expect(page.getByText('amd/nvidia')).toBeVisible()
  await expect(page.getByText('26100')).toBeVisible()
  const tweakDetailAxe = await new AxeBuilder({ page }).analyze()
  expect(tweakDetailAxe.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id)).toEqual([])

  await page.getByRole('link', { name: 'Diagnóstico', exact: true }).click()
  await expect(page.getByText('Driver gráfico desatualizado')).toBeVisible()
  await expect(page.getByText('75%')).toBeVisible()
  await expect(page.getByRole('cell', { name: '1', exact: true })).toBeVisible()
  const diagnosticsAxe = await new AxeBuilder({ page }).analyze()
  expect(diagnosticsAxe.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id)).toEqual([])
  await page.getByRole('link', { name: 'Ganho', exact: true }).click()
  await expect(page.getByText('Jogo de demonstração')).toBeVisible()
  const gainAxe = await new AxeBuilder({ page }).analyze()
  expect(gainAxe.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id)).toEqual([])
  await page.getByRole('link', { name: 'Erros', exact: true }).click()
  await expect(page.getByText('sig-demo-01')).toBeVisible()
  await page.getByRole('link', { name: 'Versões', exact: true }).click()
  await expect(page.getByText(/Variação na taxa de falha/)).toBeVisible()
  await page.getByRole('link', { name: 'Auditoria', exact: true }).click()
  await expect(page.getByText('Falha em mais de um PC')).toBeVisible()
  await expect(page.getByText(/1 achado aberto/)).toBeVisible()
  const fieldExportPromise = page.waitForEvent('download')
  await page.getByRole('button', { name: 'Exportar audit.json' }).click()
  expect((await fieldExportPromise).suggestedFilename()).toBe('audit.json')
  const auditAxe = await new AxeBuilder({ page }).analyze()
  expect(auditAxe.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id)).toEqual([])
  await page.setViewportSize({ width: 390, height: 844 })
  const auditMobileWidth = await page.evaluate(() => document.documentElement.scrollWidth)
  expect(auditMobileWidth).toBeLessThanOrEqual(390)
  const mobileAuditSort = page.locator('select[name^="analysisSort"]')
  await expect(mobileAuditSort).toBeVisible()
  await mobileAuditSort.selectOption('Gravidade')
  await expect(page).toHaveURL(/analysisTables=/)
  const auditMobileAxe = await new AxeBuilder({ page }).analyze()
  expect(auditMobileAxe.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id)).toEqual([])
  await page.setViewportSize({ width: 1280, height: 900 })

  await page.getByRole('link', { name: 'Administração', exact: true }).click()
  await expect(page.getByText('Banco', { exact: true })).toBeVisible()
  const adminAxe = await new AxeBuilder({ page }).analyze()
  expect(adminAxe.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id)).toEqual([])
  await page.setViewportSize({ width: 390, height: 844 })
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390)
  const adminMobileAxe = await new AxeBuilder({ page }).analyze()
  expect(adminMobileAxe.violations.filter((violation) => ['serious', 'critical'].includes(violation.impact ?? '')).map((violation) => violation.id)).toEqual([])
  await page.setViewportSize({ width: 1280, height: 900 })
  await page.getByLabel('Rótulo do código').fill('sessao-de-campo')
  await page.getByRole('button', { name: 'Criar código' }).click()
  await expect(page.getByText('Código exibido uma única vez')).toBeVisible()
  await expect(page.getByText('test-only-code-once-43-characters-0000000000')).toBeVisible()

  await page.getByLabel('Meses para manter relatórios').fill('18')
  await page.getByRole('button', { name: 'Salvar retenção' }).click()
  await expect(page.getByRole('status').filter({ hasText: 'Período de retenção atualizado.' })).toBeVisible()
  await page.getByLabel('URL HTTPS de webhook Discord ou Telegram').fill('https://discord.com/api/webhooks/123456/example')
  await page.getByRole('button', { name: 'Salvar webhook' }).click()
  await expect(page.getByRole('status').filter({ hasText: 'Webhook cifrado e salvo.' })).toBeVisible()

  await page.getByRole('button', { name: 'Excluir', exact: true }).click()
  await expect(page.getByRole('alertdialog')).toBeVisible()
  await page.getByRole('button', { name: 'Cancelar' }).click()
  await expect(page.getByRole('alertdialog')).not.toBeVisible()
  await page.getByRole('button', { name: 'Excluir', exact: true }).click()
  await page.getByRole('button', { name: 'Excluir dados' }).click()
  await expect(page.getByRole('status').filter({ hasText: 'Instalação e dados associados excluídos.' })).toBeVisible()

  const download = page.waitForEvent('download')
  await page.getByRole('button', { name: 'Exportar JSON administrativo' }).click()
  expect((await download).suggestedFilename()).toBe('novais-admin-audit.json')
})

test('shows loading, empty and API error states with a next step', async ({ page }) => {
  await mockDashboardApi(page)
  await page.route('**/api/me', async (route) => {
    await page.waitForTimeout(350)
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({ email: 'operator@example.invalid', csrfToken }),
    })
  })
  await page.goto('/', { waitUntil: 'commit' })
  await expect(page.getByRole('status')).toHaveText(/Carregando (painel|dados do servidor)…/)
  await expect(page.getByRole('heading', { name: 'Visão geral' })).toBeVisible()

  await page.goto('/execucoes?period=custom&from=2020-01-01&to=2020-01-02')
  await expect(page.getByText('Nenhuma execução corresponde a estes filtros. Ajuste o período ou remova um filtro.')).toBeVisible()

  await page.unroute('**/api/me')
  await page.route('**/api/me', (route) => route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ email: 'operator@example.invalid', csrfToken }) }))
  await page.unroute('**/api/overview*')
  await page.route('**/api/overview*', (route) => route.fulfill({
    status: 503,
    contentType: 'application/problem+json',
    body: JSON.stringify({ title: 'Service unavailable' }),
  }))
  await page.goto('/')
  await expect(page.getByRole('alert').getByText('Não foi possível carregar os dados do servidor.')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Tentar novamente' })).toBeEnabled()
})
