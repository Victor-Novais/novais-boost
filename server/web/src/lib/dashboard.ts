import type { DashboardSearch } from '@/router'
import { demoAsOf, type DemoPc, type DemoRun } from '@/data/demo'

export type DashboardMetrics = {
  activePcs: number
  executions7d: number
  executions30d: number
  verifiedPercent: number
  failurePercent: number
  healthBefore: number
  healthAfter: number
  medianGain: number | null
  delayedCount: number
}

export function getDashboardMetrics(runs: DemoRun[], pcs: DemoPc[], now = Date.parse(demoAsOf)): DashboardMetrics {
  const executions7d = runs.filter((run) => Date.parse(run.startedAt) >= now - 7 * 86_400_000)
  const executions30d = runs.filter((run) => Date.parse(run.startedAt) >= now - 30 * 86_400_000)
  const applications = runs.filter((run) => run.mode === 'Aplicação')
  const planned = applications.reduce((total, run) => total + run.applied + run.failed, 0)
  const applied = applications.reduce((total, run) => total + run.applied, 0)
  const failed = applications.reduce((total, run) => total + run.failed, 0)
  const gains = runs.map((run) => run.gainIndex).filter((gain): gain is number => gain !== null).sort((a, b) => a - b)
  const middle = Math.floor(gains.length / 2)
  const medianGain = gains.length === 0 ? null : gains.length % 2 === 1 ? gains[middle] : (gains[middle - 1] + gains[middle]) / 2

  return {
    activePcs: pcs.filter((pc) => Date.parse(pc.lastRunAt) >= now - 30 * 86_400_000).length,
    executions7d: executions7d.length,
    executions30d: executions30d.length,
    verifiedPercent: planned === 0 ? 0 : (applied / planned) * 100,
    failurePercent: planned === 0 ? 0 : (failed / planned) * 100,
    healthBefore: average(runs.map((run) => run.healthBefore)),
    healthAfter: average(runs.map((run) => run.healthAfter)),
    medianGain,
    delayedCount: runs.filter(isDelayed).length,
  }
}

export function isDelayed(run: DemoRun): boolean {
  return Date.parse(run.receivedAt) - Date.parse(run.startedAt) > 60_000
}

export function getDailyActivity(runs: DemoRun[], filters: DashboardSearch): { day: string; runs: number }[] {
  const now = Date.parse(demoAsOf)
  const periodDays = filters.period === '90d' ? 90 : filters.period === '30d' ? 30 : 7
  const from = filters.from ? Date.parse(filters.from) : now - (periodDays - 1) * 86_400_000
  const through = filters.to ? Date.parse(filters.to) : now
  const firstDay = new Date(from)
  firstDay.setUTCHours(0, 0, 0, 0)
  const lastDay = new Date(through)
  lastDay.setUTCHours(0, 0, 0, 0)
  const counts = new Map<string, number>()

  for (const run of runs) {
    const day = run.receivedAt.slice(0, 10)
    counts.set(day, (counts.get(day) ?? 0) + 1)
  }

  const days = Math.min(90, Math.max(1, Math.floor((lastDay.getTime() - firstDay.getTime()) / 86_400_000) + 1))
  return Array.from({ length: days }, (_, index) => {
    const date = new Date(firstDay.getTime() + index * 86_400_000)
    const day = date.toISOString().slice(0, 10)
    return {
      day: new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: 'short', timeZone: 'UTC' }).format(date),
      runs: counts.get(day) ?? 0,
    }
  })
}

function average(values: number[]): number {
  return values.length === 0 ? 0 : values.reduce((sum, value) => sum + value, 0) / values.length
}
