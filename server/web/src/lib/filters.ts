import { demoAsOf, type DemoPc, type DemoRun } from '@/data/demo'
import type { DashboardSearch } from '@/router'

export function filterRuns(runs: DemoRun[], filters: DashboardSearch): DemoRun[] {
  const now = Date.parse(demoAsOf)
  const days = filters.period === '90d' ? 90 : filters.period === '30d' ? 30 : 7
  const cutoff = Date.parse(filters.from ?? new Date(now - days * 86_400_000).toISOString())
  const upper = filters.to ? Date.parse(filters.to) + 86_400_000 : Number.POSITIVE_INFINITY

  return runs.filter((run) => {
    const modeMatches = filters.mode === undefined || filters.mode === 'all' || (filters.mode === 'simulation' ? run.mode === 'Simulação' : filters.mode === 'apply' && run.mode === 'Aplicação')
    const hardwareMatches = !filters.hw || run.hardware.toLowerCase().includes(filters.hw.toLowerCase())
    const versionMatches = !filters.version || run.version === filters.version
    const windowsMatches = !filters.windows || run.windows.includes(filters.windows)
    const date = Date.parse(run.startedAt)
    return modeMatches && hardwareMatches && versionMatches && windowsMatches && date >= cutoff && date < upper
  }).sort((first, second) => Date.parse(second.startedAt) - Date.parse(first.startedAt))
}

export function filterPcs(pcs: DemoPc[], filters: DashboardSearch, runs: DemoRun[]): DemoPc[] {
  const matchingPcIds = new Set(filterRuns(runs, filters).map((run) => run.pcId))
  return pcs.filter((pc) => matchingPcIds.has(pc.id))
}

export function getRunById(runs: DemoRun[], runId: string): DemoRun | undefined {
  return runs.find((run) => run.id === runId)
}

export function getPcTimeline(pcId: string, runs: DemoRun[], filters: DashboardSearch): DemoRun[] {
  return filterRuns(runs, filters).filter((run) => run.pcId === pcId)
}
