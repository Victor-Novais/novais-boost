import { expect, test } from '@playwright/test'

declare global {
  interface Window {
    __cspProbeExecuted?: boolean
  }
}

const panelUrl = process.env.NOVAIS_CSP_PANEL_URL
const panelHost = process.env.NOVAIS_CSP_PANEL_HOST
const apiUrl = process.env.NOVAIS_CSP_API_URL
const apiHost = process.env.NOVAIS_CSP_API_HOST

test('Caddy sends strict security headers and blocks an injected inline script', async ({ page }) => {
  test.skip(!panelUrl || !panelHost || !apiUrl || !apiHost, 'Executed against the Caddy Compose fixture.')

  await page.setExtraHTTPHeaders({ Host: panelHost! })
  const panelResponse = await page.goto(panelUrl!)
  expect(panelResponse?.status()).toBe(200)
  const panelHeaders = await panelResponse!.allHeaders()
  expectSecurityHeaders(panelHeaders)

  const apiResponse = await page.request.get(apiUrl!, { headers: { Host: apiHost! } })
  expect(apiResponse.status()).toBe(200)
  expectSecurityHeaders(await apiResponse.allHeaders())

  await page.evaluate(() => {
    const script = document.createElement('script')
    script.textContent = 'window.__cspProbeExecuted = true'
    document.body.append(script)
  })
  await expect.poll(() => page.evaluate(() => window.__cspProbeExecuted)).toBeUndefined()
})

function expectSecurityHeaders(headers: Record<string, string>) {
  const csp = headers['content-security-policy']
  expect(csp).toContain("default-src 'self'")
  expect(csp).toContain("script-src 'self'")
  expect(csp).toContain("style-src 'self'")
  expect(csp).toContain("object-src 'none'")
  expect(csp).toContain("frame-ancestors 'none'")
  expect(csp).not.toContain('unsafe-inline')
  expect(csp).not.toContain('unsafe-eval')
  expect(headers['strict-transport-security']).toContain('max-age=31536000')
  expect(headers['x-content-type-options']).toBe('nosniff')
  expect(headers['x-frame-options']).toBe('DENY')
  expect(headers['referrer-policy']).toBe('no-referrer')
  expect(headers['permissions-policy']).toContain('camera=()')
}
