import { createHmac } from 'node:crypto'
import { expect, test } from '@playwright/test'

const adminEmail = process.env.NOVAIS_E2E_ADMIN_EMAIL
const adminPassword = process.env.NOVAIS_E2E_ADMIN_PASSWORD
const totpSecret = process.env.NOVAIS_E2E_TOTP_SECRET

test.skip(!process.env.NOVAIS_E2E_BASE_URL, 'Executed against the isolated Compose server fixture.')

test('authenticates against the isolated server and reviews report, tweak, and open alert', async ({ page }) => {
  if (!adminEmail || !adminPassword || !totpSecret) throw new Error('Ephemeral E2E administrator credentials are missing.')

  const runtimeErrors: string[] = []
  page.on('pageerror', (error) => runtimeErrors.push(error.message))
  page.on('console', (message) => {
    if (message.type() === 'error' && /content security policy/i.test(message.text())) runtimeErrors.push(message.text())
  })

  await page.setViewportSize({ width: 1280, height: 900 })
  await page.goto('/')
  await expect(page).toHaveURL(/\/entrar$/)
  await page.getByLabel('E-mail').fill(adminEmail)
  await page.getByLabel('Senha').fill(adminPassword)
  await page.getByRole('button', { name: 'Verificar senha' }).click()
  await expect(page.getByRole('heading', { name: 'Confirmar identidade' })).toBeVisible()
  await page.getByLabel('Código de 6 dígitos').fill(makeTotp(totpSecret))
  await page.getByRole('button', { name: 'Confirmar código' }).click()

  await expect(page).toHaveURL('/')
  await expect(page.getByRole('heading', { name: 'Visão geral' })).toBeVisible()
  await expect(page.getByRole('heading', { name: 'Último recebimento' })).toBeVisible()
  await expect(page.getByText('PC E2E 1').first()).toBeVisible({ timeout: 20_000 })

  await page.getByRole('link', { name: 'Execuções', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Execuções' })).toBeVisible()
  const reportLink = page.getByRole('link', { name: 'PC E2E 1', exact: false }).first()
  await expect(reportLink).toBeVisible()
  await reportLink.click()
  await expect(page.getByRole('heading', { name: 'PC E2E 1' })).toBeVisible()
  await expect(page.getByRole('heading', { name: 'JSON recebido' })).toBeVisible()
  await expect(page.getByText('NOVAIS_E2E_USER_SENTINEL')).toHaveCount(0)

  await page.getByRole('link', { name: 'Ajustes', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Ajustes' })).toBeVisible()
  await expect(page.getByText('e2e-privacy-failure', { exact: true })).toBeVisible()

  await page.getByRole('link', { name: 'Auditoria', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Auditoria' })).toBeVisible()
  await expect(page.getByText('Falha em mais de um PC', { exact: true })).toBeVisible({ timeout: 30_000 })
  expect(runtimeErrors).toEqual([])
})

function makeTotp(secret: string): string {
  const alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567'
  let buffer = 0
  let bits = 0
  const decoded: number[] = []
  for (const character of secret.toUpperCase()) {
    const value = alphabet.indexOf(character)
    if (value < 0) throw new Error('The ephemeral TOTP secret is not valid Base32.')
    buffer = (buffer << 5) | value
    bits += 5
    if (bits >= 8) {
      bits -= 8
      decoded.push((buffer >> bits) & 0xff)
    }
  }

  const counter = BigInt(Math.floor(Date.now() / 30_000))
  const counterBytes = Buffer.alloc(8)
  counterBytes.writeBigUInt64BE(counter)
  const digest = createHmac('sha1', Buffer.from(decoded)).update(counterBytes).digest()
  const offset = digest[digest.length - 1]! & 0x0f
  const value = ((digest[offset]! & 0x7f) << 24) |
    ((digest[offset + 1]! & 0xff) << 16) |
    ((digest[offset + 2]! & 0xff) << 8) |
    (digest[offset + 3]! & 0xff)
  return String(value % 1_000_000).padStart(6, '0')
}
