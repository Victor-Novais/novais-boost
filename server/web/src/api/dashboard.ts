import { useInfiniteQuery, useQuery } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components } from '@/api/generated'
import type { DashboardSearch } from '@/router'

type QueryFilter = NonNullable<NonNullable<import('@/api/generated').operations['GetAdminOverview']['parameters']['query']>>

function getDateFilter(search: DashboardSearch): Pick<QueryFilter, 'from' | 'to'> {
  if (search.period === 'custom') return { from: search.from, to: search.to }
  const days = search.period === '90d' ? 90 : search.period === '30d' ? 30 : 7
  const end = new Date()
  const start = new Date(end)
  start.setUTCDate(start.getUTCDate() - (days - 1))
  return { from: toDateString(start), to: toDateString(end) }
}

function toDateString(date: Date): string {
  return date.toISOString().slice(0, 10)
}

export function toDashboardQuery(search: DashboardSearch, q?: string, installationId?: string) {
  const dates = getDateFilter(search)
  return {
    ...dates,
    version: search.version,
    hw: search.hw,
    windows: search.windows,
    mode: search.mode === 'all' ? undefined : search.mode,
    q: q?.trim() || undefined,
    installationId,
  }
}

async function unwrap<T>(request: Promise<{ data?: T; error?: unknown; response: Response }>): Promise<T> {
  const result = await request
  if (!result.response.ok || result.data === undefined) {
    const error = result.error as { title?: string; detail?: string } | undefined
    throw new Error(error?.detail ?? error?.title ?? 'Não foi possível carregar os dados do painel.')
  }
  return result.data
}

export function useDashboardOverview(search: DashboardSearch) {
  const query = toDashboardQuery(search)
  return useQuery({
    queryKey: ['dashboard-overview', query],
    queryFn: () => unwrap(api.GET('/api/overview', { params: { query } })),
    retry: false,
  })
}

export function useDashboardRuns(search: DashboardSearch, q?: string, installationId?: string) {
  const query = toDashboardQuery(search, q, installationId)
  return useInfiniteQuery({
    queryKey: ['dashboard-runs', query],
    initialPageParam: '',
    queryFn: ({ pageParam }) => unwrap(api.GET('/api/runs', {
      params: { query: { ...query, cursor: pageParam || undefined, pageSize: 100 } },
    })),
    getNextPageParam: (lastPage) => lastPage.nextCursor ?? undefined,
    retry: false,
  })
}

export function useDashboardInstallations(search: DashboardSearch, q?: string) {
  const query = toDashboardQuery(search, q)
  return useInfiniteQuery({
    queryKey: ['dashboard-installations', query],
    initialPageParam: 0,
    queryFn: ({ pageParam }) => unwrap(api.GET('/api/installations', {
      params: { query: { ...query, page: pageParam, pageSize: 100 } },
    })),
    getNextPageParam: (lastPage) => {
      const next = Number(lastPage.page) + 1
      return next * Number(lastPage.pageSize) < Number(lastPage.totalCount) ? next : undefined
    },
    retry: false,
  })
}

export function useDashboardRun(id: string) {
  return useQuery({
    queryKey: ['dashboard-run', id],
    queryFn: () => unwrap(api.GET('/api/runs/{id}', { params: { path: { id } } })),
    retry: false,
  })
}

export function useDashboardInstallation(id: string) {
  return useQuery({
    queryKey: ['dashboard-installation', id],
    queryFn: () => unwrap(api.GET('/api/installations/{id}', { params: { path: { id } } })),
    retry: false,
  })
}

export function useDashboardFilterOptions() {
  return useQuery({
    queryKey: ['dashboard-filter-options'],
    queryFn: () => unwrap(api.GET('/api/filter-options')),
    staleTime: 5 * 60_000,
    retry: false,
  })
}

export type RunRow = components['schemas']['RunDashboardRow']
export type InstallationRow = components['schemas']['InstallationDashboardRow']
export type RunDetail = components['schemas']['AdminRunDetailResponse']

export function toDisplayRun(row: RunRow) {
  const [cpuVendor, gpuVendor] = row.hardwareClass.split('/')
  return {
    id: row.id,
    pcId: row.installationId,
    pcName: row.pcName,
    hardware: `${vendorName(cpuVendor)} · ${vendorName(gpuVendor)}`,
    cpu: row.cpu ?? 'Não informado',
    gpu: row.gpu ?? 'Não informado',
    windows: [row.windowsVersion, row.windowsBuild].filter(Boolean).join(' · ') || 'Não informado',
    version: row.appVersion,
    mode: row.mode === 'apply' ? 'Aplicação' as const : 'Simulação' as const,
    level: row.level ?? 'Não informado',
    startedAt: row.startedAt,
    receivedAt: row.receivedAt,
    applied: Number(row.appliedTweaks),
    failed: Number(row.failedTweaks),
    healthBefore: row.healthBefore === null ? 0 : Number(row.healthBefore),
    healthAfter: row.healthAfter === null ? 0 : Number(row.healthAfter),
    gainIndex: row.gainIndex === null ? null : Number(row.gainIndex),
  }
}

export function toDisplayInstallation(row: InstallationRow) {
  return {
    id: row.id,
    name: row.pcName,
    cpu: row.cpu ?? 'Não informado',
    gpu: row.gpu ?? 'Não informado',
    windows: [row.windowsVersion, row.windowsBuild].filter(Boolean).join(' · ') || 'Não informado',
    lastRunId: '',
    lastRunAt: row.lastRunAt ?? row.lastSeen,
    runCount: Number(row.runCount),
    health: row.health === null ? 0 : Number(row.health),
    revoked: row.revoked,
  }
}

function vendorName(value: string | undefined): string {
  switch (value?.toLowerCase()) {
    case 'amd': return 'AMD'
    case 'intel': return 'Intel'
    case 'nvidia': return 'NVIDIA'
    case 'other': return 'Outro'
    default: return value ?? 'Outro'
  }
}
