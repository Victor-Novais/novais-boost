export type DemoRun = {
  id: string
  pcId: string
  pcName: string
  hardware: string
  cpu: string
  gpu: string
  windows: string
  version: string
  mode: 'Simulação' | 'Aplicação'
  level: string
  startedAt: string
  receivedAt: string
  applied: number
  failed: number
  healthBefore: number
  healthAfter: number
  gainIndex: number | null
}

export type DemoPc = {
  id: string
  name: string
  cpu: string
  gpu: string
  windows: string
  lastRunId: string
  lastRunAt: string
  runCount: number
  health: number
  revoked: boolean
}

const featuredRuns: DemoRun[] = [
  {
    id: '9ef1d66c-6f43-48d8-830b-a87000000001', pcId: 'demo-pc-04', pcName: 'PC de demonstração 04',
    hardware: 'AMD · NVIDIA', cpu: 'AMD Ryzen 7 7800X3D', gpu: 'NVIDIA GeForce RTX 4070', windows: 'Windows 11 · 24H2',
    version: '0.1.0-demo', mode: 'Aplicação', level: 'Seguro', startedAt: '2026-12-16T11:02:18Z', receivedAt: '2026-12-16T11:05:21Z',
    applied: 8, failed: 0, healthBefore: 80, healthAfter: 90, gainIndex: 1.2,
  },
  {
    id: '9ef1d66c-6f43-48d8-830b-a87000000002', pcId: 'demo-pc-02', pcName: 'PC de demonstração 02',
    hardware: 'Intel · NVIDIA', cpu: 'Intel Core i7-14700K', gpu: 'NVIDIA GeForce RTX 4080', windows: 'Windows 11 · 23H2',
    version: '0.1.0-demo', mode: 'Simulação', level: 'Competitivo', startedAt: '2026-12-16T10:41:00Z', receivedAt: '2026-12-16T10:41:11Z',
    applied: 0, failed: 0, healthBefore: 76, healthAfter: 76, gainIndex: null,
  },
  {
    id: '9ef1d66c-6f43-48d8-830b-a87000000003', pcId: 'demo-pc-01', pcName: 'PC de demonstração 01',
    hardware: 'AMD · AMD', cpu: 'AMD Ryzen 5 7600', gpu: 'AMD Radeon RX 7800 XT', windows: 'Windows 11 · 24H2',
    version: '0.1.0-demo', mode: 'Aplicação', level: 'Equilibrado', startedAt: '2026-12-16T09:16:00Z', receivedAt: '2026-12-16T09:29:00Z',
    applied: 6, failed: 1, healthBefore: 71, healthAfter: 78, gainIndex: 0.8,
  },
  {
    id: '9ef1d66c-6f43-48d8-830b-a87000000004', pcId: 'demo-pc-03', pcName: 'PC de demonstração 03',
    hardware: 'Intel · NVIDIA', cpu: 'Intel Core i5-13600K', gpu: 'NVIDIA GeForce RTX 4070 SUPER', windows: 'Windows 11 · 23H2',
    version: '0.1.0-demo', mode: 'Aplicação', level: 'Seguro', startedAt: '2026-12-15T22:18:00Z', receivedAt: '2026-12-16T02:28:00Z',
    applied: 5, failed: 1, healthBefore: 68, healthAfter: 74, gainIndex: -0.3,
  },
  {
    id: '9ef1d66c-6f43-48d8-830b-a87000000005', pcId: 'demo-pc-04', pcName: 'PC de demonstração 04',
    hardware: 'AMD · NVIDIA', cpu: 'AMD Ryzen 7 7800X3D', gpu: 'NVIDIA GeForce RTX 4070', windows: 'Windows 11 · 24H2',
    version: '0.1.0-demo', mode: 'Aplicação', level: 'Seguro', startedAt: '2026-12-15T18:02:00Z', receivedAt: '2026-12-15T18:02:08Z',
    applied: 7, failed: 0, healthBefore: 79, healthAfter: 88, gainIndex: 1.1,
  },
  {
    id: '9ef1d66c-6f43-48d8-830b-a87000000006', pcId: 'demo-pc-05', pcName: 'PC de demonstração 05',
    hardware: 'AMD · NVIDIA', cpu: 'AMD Ryzen 9 7900X', gpu: 'NVIDIA GeForce RTX 4070 Ti', windows: 'Windows 11 · 24H2',
    version: '0.1.0-demo', mode: 'Simulação', level: 'Seguro', startedAt: '2026-12-15T15:45:00Z', receivedAt: '2026-12-15T15:45:09Z',
    applied: 0, failed: 0, healthBefore: 82, healthAfter: 82, gainIndex: null,
  },
]

export const demoAsOf = '2026-12-16T23:59:00Z'
const hardwareProfiles = [
  { cpu: 'AMD Ryzen 5 7600', gpu: 'AMD Radeon RX 7800 XT', hardware: 'AMD · AMD', windows: 'Windows 11 · 24H2' },
  { cpu: 'Intel Core i7-14700K', gpu: 'NVIDIA GeForce RTX 4080', hardware: 'Intel · NVIDIA', windows: 'Windows 11 · 23H2' },
  { cpu: 'AMD Ryzen 7 7800X3D', gpu: 'NVIDIA GeForce RTX 4070', hardware: 'AMD · NVIDIA', windows: 'Windows 11 · 24H2' },
  { cpu: 'Intel Core i5-13600K', gpu: 'NVIDIA GeForce RTX 4070 SUPER', hardware: 'Intel · NVIDIA', windows: 'Windows 11 · 23H2' },
  { cpu: 'AMD Ryzen 9 7900X', gpu: 'NVIDIA GeForce RTX 4070 Ti', hardware: 'AMD · NVIDIA', windows: 'Windows 11 · 24H2' },
  { cpu: 'Intel Core i5-14600K', gpu: 'AMD Radeon RX 7900 GRE', hardware: 'Intel · AMD', windows: 'Windows 11 · 24H2' },
  { cpu: 'AMD Ryzen 7 7700', gpu: 'NVIDIA GeForce RTX 4060 Ti', hardware: 'AMD · NVIDIA', windows: 'Windows 11 · 23H2' },
  { cpu: 'Intel Core i9-14900K', gpu: 'NVIDIA GeForce RTX 4090', hardware: 'Intel · NVIDIA', windows: 'Windows 11 · 24H2' },
  { cpu: 'AMD Ryzen 5 9600X', gpu: 'AMD Radeon RX 9070', hardware: 'AMD · AMD', windows: 'Windows 11 · 24H2' },
  { cpu: 'Intel Core Ultra 7 265K', gpu: 'Intel Arc B580', hardware: 'Intel · Intel', windows: 'Windows 11 · 24H2' },
  { cpu: 'AMD Ryzen 7 5800X3D', gpu: 'NVIDIA GeForce RTX 4070', hardware: 'AMD · NVIDIA', windows: 'Windows 11 · 23H2' },
  { cpu: 'Intel Core i7-12700K', gpu: 'NVIDIA GeForce RTX 3070', hardware: 'Intel · NVIDIA', windows: 'Windows 11 · 23H2' },
] as const

function createSyntheticRun(index: number): DemoRun {
  const pcNumber = index % hardwareProfiles.length + 1
  const profile = hardwareProfiles[pcNumber - 1]
  const dayOffset = index % 90
  const withinDayOffset = Math.floor(index / 90) * 11
  const started = Date.parse(demoAsOf) - dayOffset * 86_400_000 - withinDayOffset * 60_000
  const delay = index % 19 === 0 ? 4 * 60 * 60_000 : index % 7 === 0 ? 13 * 60_000 : (index % 3 + 1) * 1_000
  const isApplication = index % 3 === 0
  const healthBefore = 60 + index % 31

  return {
    id: `9ef1d66c-6f43-48d8-830b-${(index + 100).toString(16).padStart(12, '0')}`,
    pcId: `demo-pc-${String(pcNumber).padStart(2, '0')}`,
    pcName: `PC de demonstração ${String(pcNumber).padStart(2, '0')}`,
    hardware: profile.hardware,
    cpu: profile.cpu,
    gpu: profile.gpu,
    windows: profile.windows,
    version: index % 4 === 0 ? '0.2.0-demo' : '0.1.0-demo',
    mode: isApplication ? 'Aplicação' : 'Simulação',
    level: index % 2 === 0 ? 'Seguro' : 'Competitivo',
    startedAt: new Date(started).toISOString(),
    receivedAt: new Date(started + delay).toISOString(),
    applied: isApplication ? 5 + index % 6 : 0,
    failed: isApplication && index % 37 === 0 ? 1 : 0,
    healthBefore,
    healthAfter: isApplication ? Math.min(100, healthBefore + 6 + index % 5) : healthBefore,
    gainIndex: isApplication && index % 5 !== 0 ? Number(((index % 35) / 10 - 1.2).toFixed(1)) : null,
  }
}

export const demoRuns: DemoRun[] = [
  ...featuredRuns,
  ...Array.from({ length: 10_000 - featuredRuns.length }, (_, index) => createSyntheticRun(index)),
].sort((first, second) => Date.parse(second.startedAt) - Date.parse(first.startedAt))

export const demoPcs: DemoPc[] = hardwareProfiles.map((profile, index) => {
  const pcId = `demo-pc-${String(index + 1).padStart(2, '0')}`
  const pcRuns = demoRuns.filter((run) => run.pcId === pcId)
  const latestRun = pcRuns[0]
  return {
    id: pcId,
    name: `PC de demonstração ${String(index + 1).padStart(2, '0')}`,
    cpu: profile.cpu,
    gpu: profile.gpu,
    windows: profile.windows,
    lastRunId: latestRun.id,
    lastRunAt: latestRun.receivedAt,
    runCount: pcRuns.length,
    health: latestRun.healthAfter,
    revoked: index === 11,
  }
})

const chartEnd = new Date(demoAsOf)
chartEnd.setUTCHours(0, 0, 0, 0)
const chartCounts = new Map<string, number>()
for (const run of demoRuns) {
  const day = run.receivedAt.slice(0, 10)
  chartCounts.set(day, (chartCounts.get(day) ?? 0) + 1)
}
export const demoChart = Array.from({ length: 7 }, (_, index) => {
  const date = new Date(chartEnd.getTime() - (6 - index) * 86_400_000)
  const dayKey = date.toISOString().slice(0, 10)
  return {
    day: new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: 'short', timeZone: 'UTC' }).format(date),
    runs: chartCounts.get(dayKey) ?? 0,
  }
})

export const demoAlerts = [
  { id: 'alert-1', severity: 'Alta', title: 'Um ajuste falhou em dois PCs', detail: 'O mesmo ajuste apareceu como falha em execuções de 2 instalações.' },
  { id: 'alert-2', severity: 'Média', title: 'Relatório recebido com atraso', detail: 'Uma execução chegou 4 h depois de ter sido iniciada.' },
]
