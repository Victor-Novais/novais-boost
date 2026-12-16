import { describe, expect, it } from 'vitest'
import type { DashboardSearch } from '@/router'
import type { DemoPc, DemoRun } from '@/data/demo'
import { getDailyActivity, getDashboardMetrics, isDelayed } from './dashboard'
import { filterPcs, filterRuns, getPcTimeline, getRunById } from './filters'
import { formatDateTime, formatDelay, formatPercent, formatTime } from './format'

const baseRun: DemoRun = {
  id: 'run-1', pcId: 'pc-1', pcName: 'PC de demonstração 01', hardware: 'AMD · NVIDIA', cpu: 'AMD CPU', gpu: 'NVIDIA GPU',
  windows: 'Windows 11 · 24H2', version: '1.0.0', mode: 'Aplicação', level: 'Seguro', startedAt: '2026-12-16T12:00:00Z',
  receivedAt: '2026-12-16T12:02:00Z', applied: 4, failed: 1, healthBefore: 60, healthAfter: 70, gainIndex: 1.5,
}

const pc: DemoPc = {
  id: 'pc-1', name: 'PC de demonstração 01', cpu: 'AMD CPU', gpu: 'NVIDIA GPU', windows: 'Windows 11 · 24H2',
  lastRunId: 'run-1', lastRunAt: '2026-12-16T12:02:00Z', runCount: 1, health: 70, revoked: false,
}

describe('dashboard filters', () => {
  it('filters by date, version, hardware, Windows and mode, then sorts newest first', () => {
    const old = { ...baseRun, id: 'run-old', startedAt: '2026-11-01T12:00:00Z', version: '0.9.0' }
    const simulation = { ...baseRun, id: 'run-simulation', mode: 'Simulação' as const, startedAt: '2026-12-16T13:00:00Z' }
    const current = { ...baseRun, id: 'run-current', startedAt: '2026-12-16T14:00:00Z' }
    const filters: DashboardSearch = { period: '30d', version: '1.0.0', hw: 'amd', windows: '24H2', mode: 'apply' }

    expect(filterRuns([old, simulation, baseRun, current], filters).map((run) => run.id)).toEqual(['run-current', 'run-1'])
    expect(filterRuns([old, baseRun], { ...filters, hw: 'intel' })).toEqual([])
  })

  it('applies an inclusive custom date range and returns PCs with matching executions', () => {
    const nextDay = { ...baseRun, id: 'next-day', startedAt: '2026-12-17T00:00:00Z' }
    const filters: DashboardSearch = { period: 'custom', from: '2026-12-16', to: '2026-12-16' }

    expect(filterRuns([nextDay, baseRun], filters).map((run) => run.id)).toEqual(['run-1'])
    expect(filterPcs([pc], filters, [baseRun])).toEqual([pc])
    expect(filterPcs([pc], { ...filters, mode: 'simulation' }, [baseRun])).toEqual([])
  })

  it('resolves execution details and applies global filters to a PC timeline', () => {
    const olderRun = { ...baseRun, id: 'run-old', startedAt: '2026-12-15T12:00:00Z' }
    const simulationRun = { ...baseRun, id: 'run-simulation', mode: 'Simulação' as const }
    const runs = [baseRun, olderRun, simulationRun]

    expect(getRunById(runs, 'run-1')).toBe(baseRun)
    expect(getRunById(runs, 'missing')).toBeUndefined()
    expect(getPcTimeline('pc-1', runs, { period: 'custom', from: '2026-12-16', to: '2026-12-16', mode: 'apply' })).toEqual([baseRun])
    expect(getPcTimeline('other-pc', runs, {})).toEqual([])
  })
})

describe('dashboard metrics and activity', () => {
  it('calculates application verification, failure, health, median gain and delayed reports', () => {
    const second = { ...baseRun, id: 'run-2', mode: 'Simulação' as const, startedAt: '2026-12-15T12:00:00Z', receivedAt: '2026-12-15T12:00:10Z', applied: 0, failed: 0, healthBefore: 80, healthAfter: 80, gainIndex: 3.5 }
    const metrics = getDashboardMetrics([baseRun, second], [pc], Date.parse('2026-12-16T15:00:00Z'))

    expect(metrics).toMatchObject({ activePcs: 1, executions7d: 2, executions30d: 2, verifiedPercent: 80, failurePercent: 20, healthBefore: 70, healthAfter: 75, medianGain: 2.5, delayedCount: 1 })
    expect(isDelayed(baseRun)).toBe(true)
    expect(isDelayed({ ...baseRun, receivedAt: '2026-12-16T12:00:20Z' })).toBe(false)
  })

  it('handles empty data and calculates chart buckets for standard and custom periods', () => {
    expect(getDashboardMetrics([], [], Date.parse('2026-12-16T15:00:00Z'))).toMatchObject({ verifiedPercent: 0, failurePercent: 0, healthBefore: 0, healthAfter: 0, medianGain: null })
    const sevenDays = getDailyActivity([baseRun], { period: '7d' })
    const custom = getDailyActivity([baseRun], { period: 'custom', from: '2026-12-15', to: '2026-12-16' })
    const ninetyDays = getDailyActivity([], { period: '90d' })

    expect(sevenDays).toHaveLength(7)
    expect(custom).toHaveLength(2)
    expect(custom.reduce((sum, row) => sum + row.runs, 0)).toBe(1)
    expect(ninetyDays).toHaveLength(90)
  })
})

describe('localized dashboard formatting', () => {
  it('formats dates, times, percentages and delivery delays', () => {
    expect(formatDateTime('2026-12-16T12:34:00Z')).toContain('dez.')
    expect(formatTime('2026-12-16T12:34:00Z')).toMatch(/\d{2}:34/)
    expect(formatDelay('2026-12-16T12:00:00Z', '2026-12-16T12:00:20Z')).toBe('na mesma hora')
    expect(formatDelay('2026-12-16T12:00:00Z', '2026-12-16T12:15:00Z')).toBe('15 min')
    expect(formatDelay('2026-12-16T12:00:00Z', '2026-12-16T14:00:00Z')).toBe('2 h')
    expect(formatDelay('2026-12-16T12:00:00Z', '2026-12-16T14:15:00Z')).toBe('2 h 15 min')
    expect(formatDelay('2026-12-16T12:00:00Z', '2026-12-16T11:00:00Z')).toBe('na mesma hora')
    expect(formatPercent(0.125)).toContain('%')
  })
})
