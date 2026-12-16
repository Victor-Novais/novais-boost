import { createRootRoute, createRoute, createRouter, Outlet, redirect } from '@tanstack/react-router'
import { lazy, Suspense } from 'react'
import { TooltipProvider } from '@/components/ui/tooltip'
import { Button } from '@/components/ui/button'
import { DashboardShell } from '@/components/dashboard-shell'
import { queryClient } from '@/api/query-client'

const LoginPage = lazy(() => import('@/pages/login').then((module) => ({ default: module.LoginPage })))
const OverviewPage = lazy(() => import('@/pages/overview').then((module) => ({ default: module.OverviewPage })))
const RunsPage = lazy(() => import('@/pages/runs').then((module) => ({ default: module.RunsPage })))
const RunDetailPage = lazy(() => import('@/pages/run-detail').then((module) => ({ default: module.RunDetailPage })))
const PcsPage = lazy(() => import('@/pages/pcs').then((module) => ({ default: module.PcsPage })))
const PcDetailPage = lazy(() => import('@/pages/pc-detail').then((module) => ({ default: module.PcDetailPage })))

export type DashboardSearch = {
  period?: '7d' | '30d' | '90d' | 'custom'
  version?: string
  hw?: string
  windows?: string
  mode?: 'all' | 'simulation' | 'apply'
  from?: string
  to?: string
}

function parseSearch(search: Record<string, unknown>): DashboardSearch {
  const period = search.period === '7d' || search.period === '30d' || search.period === '90d' || search.period === 'custom' ? search.period : undefined
  const mode = search.mode === 'simulation' || search.mode === 'apply' || search.mode === 'all' ? search.mode : undefined
  return {
    period,
    version: typeof search.version === 'string' ? search.version : undefined,
    hw: typeof search.hw === 'string' ? search.hw : undefined,
    windows: typeof search.windows === 'string' ? search.windows : undefined,
    mode,
    from: isDate(search.from) ? search.from : undefined,
    to: isDate(search.to) ? search.to : undefined,
  }
}

async function requireSession() {
  const response = await fetch('/api/me', { credentials: 'include', headers: { Accept: 'application/json' } })
  if (response.status === 401 || response.status === 403) {
    sessionStorage.removeItem('novais-csrf')
    queryClient.clear()
    throw redirect({ to: '/entrar' })
  }
  if (!response.ok) throw new Error('A API do painel está indisponível.')
  const identity = await response.json() as { csrfToken?: string }
  if (!identity.csrfToken) throw new Error('A sessão do painel não retornou a proteção CSRF.')
  sessionStorage.setItem('novais-csrf', identity.csrfToken)
}

function isDate(value: unknown): value is string {
  if (typeof value !== 'string' || !/^\d{4}-\d{2}-\d{2}$/.test(value)) return false
  const date = new Date(`${value}T00:00:00.000Z`)
  return !Number.isNaN(date.getTime()) && date.toISOString().slice(0, 10) === value
}

const rootRoute = createRootRoute({
  validateSearch: parseSearch,
  component: () => (
    <TooltipProvider>
      <Suspense fallback={<div className="route-loading" role="status">Carregando painel…</div>}>
        <Outlet />
      </Suspense>
    </TooltipProvider>
  ),
  errorComponent: ({ reset }) => <main className="route-error" role="alert"><p className="eyebrow">PAINEL INDISPONÍVEL</p><h1>Não foi possível carregar esta página.</h1><p>Confira se o servidor de beta está ativo e tente novamente.</p><Button onClick={reset}>Tentar novamente</Button></main>,
})

const loginRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/entrar',
  component: LoginPage,
})

const overviewRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  beforeLoad: requireSession,
  component: () => <DashboardShell><OverviewPage /></DashboardShell>,
})

const runsRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/execucoes',
  beforeLoad: requireSession,
  component: () => <DashboardShell><RunsPage /></DashboardShell>,
})

const runDetailRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/execucoes/$runId',
  beforeLoad: requireSession,
  component: () => <DashboardShell><RunDetailPage /></DashboardShell>,
})

const pcsRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/pcs',
  beforeLoad: requireSession,
  component: () => <DashboardShell><PcsPage /></DashboardShell>,
})

const pcDetailRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/pcs/$pcId',
  beforeLoad: requireSession,
  component: () => <DashboardShell><PcDetailPage /></DashboardShell>,
})

const routeTree = rootRoute.addChildren([loginRoute, overviewRoute, runsRoute, runDetailRoute, pcsRoute, pcDetailRoute])

export const router = createRouter({
  routeTree,
  defaultPendingComponent: () => <div className="route-loading" role="status">Carregando painel…</div>,
  defaultPendingMs: 100,
  defaultPendingMinMs: 150,
})

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router
  }
}
