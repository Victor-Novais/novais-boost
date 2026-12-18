import type { Page, Route } from '@playwright/test'
import { demoAlerts, demoPcs, demoRuns, demoAsOf, type DemoRun } from '../src/data/demo'

const pcIds = new Map(demoPcs.map((pc, index) => [pc.id, `f00d0000-0000-4000-8000-${String(index + 1).padStart(12, '0')}`]))

export async function mockDashboardApi(page: Page) {
  // The demo data ends at demoAsOf; pin the browser clock so relative periods ("últimos 90 dias") stay stable.
  await page.clock.setFixedTime(new Date(demoAsOf))
  let betaCodes = [{ id: 'b37ac0de-0000-4000-8000-000000000001', label: 'campo-1', createdAt: demoAsOf, revokedAt: null as string | null }]
  let webhookConfigured = false
  let retentionMonths = 12
  let installationRevoked = false
  let installationDeleted = false
  await page.route('**/api/filter-options', (route) => route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify({
      versions: ['0.1.0-demo', '0.2.0-demo'],
      hardware: [...new Set(demoRuns.map((run) => hardwareClass(run)))],
      windows: ['24H2', '23H2'],
    }),
  }))

  await page.route('**/api/overview*', (route) => route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(createOverview(requestUrl(route))) }))

  await page.route('**/api/tweaks**', async (route) => {
    const id = requestUrl(route).pathname.match(/^\/api\/tweaks\/([^/]+)$/)?.[1]
    if (id) return route.fulfill(json({ tweakId: id, name: 'Plano de energia equilibrado', executions: 38, reasons: [{ status: 'skipped', reason: 'hardware', count: 4 }], failuresByHardware: [{ hardwareClass: 'amd/nvidia', windowsBuild: null, appVersion: null, count: 2 }], failuresByWindows: [{ hardwareClass: null, windowsBuild: '26100', appVersion: null, count: 2 }], failuresByVersion: [{ hardwareClass: null, windowsBuild: null, appVersion: '0.2.0-demo', count: 2 }], recentRuns: [{ id: demoRuns[0].id, startedAt: demoRuns[0].startedAt, appVersion: demoRuns[0].version, mode: 'apply', status: 'failed' }] }))
    return route.fulfill(json({ items: [{ tweakId: 'power-plan-balanced', name: 'Plano de energia equilibrado', executions: 38, appliedVerified: 28, appliedUnverified: 2, alreadySet: 3, skipped: 3, failed: 2, reverted: 0, failureRatePercent: 5.26 }] }))
  })
  await page.route('**/api/diagnostics**', (route) => route.fulfill(json({ items: [{ ruleId: 'gpu-driver', title: 'Driver gráfico desatualizado', severity: 'warning', triggeredBefore: 8, triggeredAfter: 2, resolved: 6, persistent: 2, newAfter: 0, resolutionPercent: 75, suspectCount: 1 }] })))
  await page.route('**/api/gain**', (route) => route.fulfill(json({ runs: [{ hardwareClass: 'amd/nvidia', count: 12, averageGainIndex: 1.8, averageCiLow: 0.2, averageCiHigh: 2.9 }], community: [{ hardwareClass: 'amd/nvidia', group: 'gráfico', game: 'Jogo de demonstração', count: 5, averageFpsChange: 3.2, averageOnePercentLowChange: 1.8, averageCiLow: 0.4, averageCiHigh: 4.1, provenGainCount: 4 }], abWithoutProvenGain: 1 })))
  await page.route('**/api/errors**', (route) => route.fulfill(json({ items: [{ signature: 'sig-demo-01', type: 'IOException', stage: 'apply', appVersion: '0.2.0-demo', installations: 2, occurrences: 4, firstSeen: demoAsOf, lastSeen: demoAsOf, source: 'execução' }] })))
  await page.route('**/api/versions**', (route) => route.fulfill(json({ versions: [{ version: '0.2.0-demo', runs: 100, firstRunAt: demoAsOf, lastRunAt: demoAsOf, installations: 20, failedTweaks: 8, appliedTweaks: 180 }, { version: '0.1.0-demo', runs: 80, firstRunAt: demoAsOf, lastRunAt: demoAsOf, installations: 16, failedTweaks: 4, appliedTweaks: 160 }], latestDifference: { previousVersion: '0.1.0-demo', currentVersion: '0.2.0-demo', failureRateDifferencePercent: 2.7, runCountDifference: 20, installationCountDifference: 4 } })))
  await page.route('**/api/audit/findings**', (route) => route.fulfill(json({ items: [{ id: 'a1e70000-0000-4000-8000-000000000001', kind: 'tweak_failure_multi_pc', key: 'power-plan-balanced', severity: 'high', openedAt: demoAsOf, lastSeenAt: demoAsOf, evidence: { installations: 2 }, suggestedAction: 'Reproduzir o ajuste no laboratório e abrir um BUG se a falha for confirmada.' }] })))
  await page.route('**/api/audit/export', (route) => route.fulfill(json({ schemaVersion: 1, source: 'novais-server-field-audit', exportedAtUtc: demoAsOf, openFindingCount: 1, findings: [{ kind: 'tweak_failure_multi_pc', severity: 'high', count: 1 }] })))

  await page.route('**/api/admin/**', async (route) => {
    const url = requestUrl(route)
    const method = route.request().method()
    const path = url.pathname
    if (path === '/api/admin/beta-codes' && method === 'GET') return route.fulfill(json({ items: betaCodes }))
    if (path === '/api/admin/beta-codes' && method === 'POST') {
      const body = route.request().postDataJSON() as { label: string }
      const created = { id: 'b37ac0de-0000-4000-8000-000000000099', label: body.label, code: 'test-only-code-once-43-characters-0000000000' }
      betaCodes = [...betaCodes, { id: created.id, label: created.label, createdAt: demoAsOf, revokedAt: null }]
      return route.fulfill({ ...json(created), status: 201 })
    }
    const betaRevoke = path.match(/^\/api\/admin\/beta-codes\/([0-9a-f-]+)\/revoke$/)
    if (betaRevoke && method === 'POST') {
      betaCodes = betaCodes.map((row) => row.id === betaRevoke[1] ? { ...row, revokedAt: demoAsOf } : row)
      return route.fulfill({ status: 204 })
    }
    if (path === '/api/admin/installations' && method === 'GET') return route.fulfill(json({ items: installationDeleted ? [] : [{ id: 'f00d0000-0000-4000-8000-000000000001', pcName: 'PC de demonstração 01', hardwareClass: 'amd/nvidia', appVersion: '0.2.0-demo', firstSeen: demoAsOf, lastSeen: demoAsOf, revokedAt: installationRevoked ? demoAsOf : null, suspect: false }], page: 0, pageSize: 100, totalCount: installationDeleted ? 0 : 1 }))
    const installationRevoke = path.match(/^\/api\/admin\/installations\/([0-9a-f-]+)\/revoke$/)
    if (installationRevoke && method === 'POST') { installationRevoked = true; return route.fulfill({ status: 204 }) }
    const installationDelete = path.match(/^\/api\/admin\/installations\/([0-9a-f-]+)$/)
    if (installationDelete && method === 'DELETE') { installationDeleted = true; return route.fulfill({ status: 204 }) }
    if (path === '/api/admin/retention' && method === 'GET') return route.fulfill(json({ months: retentionMonths, minimumMonths: 1, maximumMonths: 120 }))
    if (path === '/api/admin/retention' && method === 'PUT') { retentionMonths = (route.request().postDataJSON() as { months: number }).months; return route.fulfill(json({ months: retentionMonths, minimumMonths: 1, maximumMonths: 120 })) }
    if (path === '/api/admin/webhook' && method === 'GET') return route.fulfill(json({ configured: webhookConfigured, host: webhookConfigured ? 'discord.com' : null }))
    if (path === '/api/admin/webhook' && method === 'PUT') { webhookConfigured = Boolean((route.request().postDataJSON() as { url: string | null }).url); return route.fulfill(json({ configured: webhookConfigured, host: webhookConfigured ? 'discord.com' : null })) }
    if (path === '/api/admin/state') return route.fulfill(json({ databaseReady: true, sessionActive: false, sessionStartedAt: null, latestBackupOk: true, diskUsagePercent: null }))
    if (path === '/api/admin/audit-log') return route.fulfill(json({ items: [{ id: 'a1d17000-0000-4000-8000-000000000001', at: demoAsOf, adminId: null, action: 'beta_code.create', target: 'b37ac0de-0000-4000-8000-000000000001', details: '{}' }], page: 0, pageSize: 100, totalCount: 1 }))
    return route.fulfill({ status: 404, contentType: 'application/problem+json', body: JSON.stringify({ title: 'Not found' }) })
  })

  await page.route('**/api/runs**', async (route) => {
    const url = requestUrl(route)
    const path = url.pathname
    const id = path.match(/^\/api\/runs\/([0-9a-f-]+)$/i)?.[1]
    const rawId = path.match(/^\/api\/runs\/([0-9a-f-]+)\/raw$/i)?.[1]
    if (rawId) {
      const run = demoRuns.find((item) => item.id === rawId)
      return route.fulfill({ status: run ? 200 : 404, contentType: 'application/json', body: JSON.stringify(run ? createReport(run) : { title: 'Not found' }) })
    }
    if (id) {
      const run = demoRuns.find((item) => item.id === id)
      return route.fulfill({ status: run ? 200 : 404, contentType: 'application/json', body: JSON.stringify(run ? { run: toRunRow(run), report: createReport(run) } : { title: 'Not found' }) })
    }

    const filtered = filterRuns(url)
    const offset = url.searchParams.has('cursor') ? 100 : 0
    const items = filtered.slice(offset, offset + 100).map(toRunRow)
    return route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({ items, nextCursor: offset + items.length < filtered.length ? `cursor-${offset + 100}` : null, totalCount: filtered.length }),
    })
  })

  await page.route('**/api/installations**', async (route) => {
    const url = requestUrl(route)
    const path = url.pathname
    const id = path.match(/^\/api\/installations\/([0-9a-f-]+)$/i)?.[1]
    if (id) {
      const pc = demoPcs.find((item) => pcIds.get(item.id) === id)
      const run = pc ? demoRuns.find((item) => item.pcId === pc.id) : undefined
      return route.fulfill({ status: pc ? 200 : 404, contentType: 'application/json', body: JSON.stringify(pc ? {
        id,
        pcName: pc.name,
        firstSeen: demoAsOf,
        lastSeen: pc.lastRunAt,
        appVersion: '0.1.0-demo',
        hardwareClass: run ? hardwareClass(run) : 'other/other',
        windowsBuild: run ? windowsBuild(run) : null,
        revoked: pc.revoked,
        runCount: pc.runCount,
        lastRunAt: pc.lastRunAt,
        health: pc.health,
        cpu: pc.cpu,
        gpu: pc.gpu,
        windowsVersion: run ? windowsVersion(run) : null,
      } : { title: 'Not found' }) })
    }

    const filteredRuns = filterRuns(url)
    const matching = new Set(filteredRuns.map((run) => run.pcId))
    const filteredPcs = demoPcs.filter((pc) => matching.has(pc.id) && (!url.searchParams.get('q') || [pc.name, pc.cpu, pc.gpu, pc.windows].some((value) => value.toLowerCase().includes(url.searchParams.get('q')!.toLowerCase()))))
    const pageIndex = Number(url.searchParams.get('page') ?? '0')
    const pageSize = Number(url.searchParams.get('pageSize') ?? '50')
    const items = filteredPcs.slice(pageIndex * pageSize, (pageIndex + 1) * pageSize).map((pc) => {
      const run = demoRuns.find((item) => item.pcId === pc.id)!
      return {
        id: pcIds.get(pc.id),
        pcName: pc.name,
        firstSeen: demoAsOf,
        lastSeen: pc.lastRunAt,
        appVersion: '0.1.0-demo',
        hardwareClass: hardwareClass(run),
        windowsBuild: windowsBuild(run),
        revoked: pc.revoked,
        runCount: filteredRuns.filter((item) => item.pcId === pc.id).length,
        lastRunAt: pc.lastRunAt,
        health: pc.health,
        cpu: pc.cpu,
        gpu: pc.gpu,
        windowsVersion: windowsVersion(run),
      }
    })
    return route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ items, totalCount: filteredPcs.length, page: pageIndex, pageSize }) })
  })
}

function createOverview(url: URL) {
  const runs = filterRuns(url)
  const applications = runs.filter((run) => run.mode === 'Aplicação')
  const gains = runs.map((run) => run.gainIndex).filter((value): value is number => value !== null).sort((first, second) => first - second)
  const middle = Math.floor(gains.length / 2)
  const activity = new Map<string, number>()
  for (const run of runs) activity.set(run.receivedAt.slice(0, 10), (activity.get(run.receivedAt.slice(0, 10)) ?? 0) + 1)
  const average = (values: number[]) => values.length ? values.reduce((total, value) => total + value, 0) / values.length : null
  return {
    statistics: {
      totalReports: runs.length,
      delayedReports: runs.filter(isDelayed).length,
      activePcs: new Set(filterRuns(url, 30).map((run) => run.pcId)).size,
      runs7Days: filterRuns(url, 7).length,
      runs30Days: filterRuns(url, 30).length,
      appliedAndVerified: applications.reduce((sum, run) => sum + run.applied, 0),
      appliedUnverified: 0,
      failedTweaks: applications.reduce((sum, run) => sum + run.failed, 0),
      averageHealthBefore: average(runs.map((run) => run.healthBefore)),
      averageHealthAfter: average(runs.map((run) => run.healthAfter)),
      medianGain: gains.length ? gains.length % 2 ? gains[middle] : (gains[middle - 1] + gains[middle]) / 2 : null,
      activity: [...activity].map(([day, reports]) => ({ day, reports })),
    },
    alerts: demoAlerts.map((alert, index) => ({
      id: `a1e70000-0000-4000-8000-${String(index + 1).padStart(12, '0')}`,
      kind: alert.title,
      key: alert.detail,
      severity: index === 0 ? 'critical' : 'warning',
      openedAt: demoAsOf,
      details: '{}',
    })),
  }
}

function filterRuns(url: URL, lastDays?: number): DemoRun[] {
  const params = url.searchParams
  const from = params.get('from')
  const to = params.get('to')
  const search = params.get('q')?.toLowerCase()
  const mode = params.get('mode')
  const version = params.get('version')
  const hardware = params.get('hw')?.toLowerCase()
  const windows = params.get('windows')?.toLowerCase()
  const lower = from ? Date.parse(`${from}T00:00:00Z`) : lastDays ? Date.parse(demoAsOf) - lastDays * 86_400_000 : Number.NEGATIVE_INFINITY
  const upper = to ? Date.parse(`${to}T00:00:00Z`) + 86_400_000 : Number.POSITIVE_INFINITY
  return demoRuns.filter((run) => {
    const cpuVendor = run.hardware.split(' · ')[0].toLowerCase()
    const gpuVendor = run.hardware.split(' · ')[1]?.toLowerCase() ?? 'other'
    return Date.parse(run.startedAt) >= lower && Date.parse(run.startedAt) < upper &&
      (!mode || mode === 'all' || (mode === 'apply' ? run.mode === 'Aplicação' : run.mode === 'Simulação')) &&
      (!version || version === run.version) &&
      (!hardware || hardware === `${cpuVendor}/${gpuVendor}` || hardware === cpuVendor) &&
      (!windows || run.windows.toLowerCase().includes(windows)) &&
      (!search || [run.pcName, run.cpu, run.gpu, run.version].some((value) => value.toLowerCase().includes(search)))
  })
}

function toRunRow(run: DemoRun) {
  return {
    id: run.id,
    installationId: pcIds.get(run.pcId),
    startedAt: run.startedAt,
    receivedAt: run.receivedAt,
    pcName: run.pcName,
    appVersion: run.version,
    mode: run.mode === 'Aplicação' ? 'apply' : 'simulation',
    level: run.level.toLowerCase(),
    hardwareClass: hardwareClass(run),
    cpu: run.cpu,
    gpu: run.gpu,
    windowsVersion: windowsVersion(run),
    windowsBuild: windowsBuild(run),
    healthBefore: run.healthBefore,
    healthAfter: run.healthAfter,
    gainIndex: run.gainIndex,
    appliedTweaks: run.applied,
    tweakCount: run.applied + run.failed,
    failedTweaks: run.failed,
  }
}

function createReport(run: DemoRun) {
  return {
    schemaVersion: 1,
    identification: { pcName: '[redigido]', installationId: pcIds.get(run.pcId), appVersion: run.version, startedAt: run.startedAt, duration: '00:02:00', mode: run.mode === 'Aplicação' ? 'apply' : 'simulation', selectedLevel: run.level.toLowerCase(), game: null, profile: null },
    hardwareAndSystem: { cpu: run.cpu, gpus: [{ model: run.gpu, driverVersion: null }], ramGigabytes: 32, ramMegatransfersPerSecond: 6000, windowsVersion: windowsVersion(run), windowsBuild: windowsBuild(run), architecture: 'x64', antiCheatsDetected: [] },
    diagnosisBefore: { healthScore: run.healthBefore, problems: [], keyMetrics: [], resolvedProblems: [], continuingProblems: [], newProblems: [] },
    plan: { included: [], excluded: [] },
    protection: { restorePointCreated: true, restorePointSkipReason: null, backupId: 'fixture-backup', savedValueCount: 2 },
    tweakResults: [],
    repairs: { results: [] },
    diagnosisAfter: { healthScore: run.healthAfter, problems: [], keyMetrics: [], resolvedProblems: [], continuingProblems: [], newProblems: [] },
    measurement: { notMeasuredReason: 'Medição A/B não solicitada', abTest: null },
    errorsAndWarnings: { errors: [], warnings: [], stageDurations: [] },
    testerOpinion: { rating: 5, comment: 'Fixture de navegador' },
    consent: { userConsentGiven: true, dataSent: ['execução'], sentAt: run.receivedAt, payloadSha256: '0'.repeat(64) },
  }
}

function hardwareClass(run: DemoRun): string {
  const [cpu = 'other', gpu = 'other'] = run.hardware.split(' · ')
  return `${cpu.toLowerCase()}/${gpu.toLowerCase()}`
}

function windowsVersion(run: DemoRun): string {
  return run.windows.split(' · ')[0] ?? 'Windows 11'
}

function windowsBuild(run: DemoRun): string {
  return run.windows.split(' · ')[1] ?? '24H2'
}

function isDelayed(run: DemoRun): boolean {
  return Date.parse(run.receivedAt) - Date.parse(run.startedAt) > 60_000
}

function requestUrl(route: Route): URL {
  return new URL(route.request().url(), 'http://localhost')
}

function json(body: unknown) {
  return { status: 200, contentType: 'application/json', body: JSON.stringify(body) }
}
