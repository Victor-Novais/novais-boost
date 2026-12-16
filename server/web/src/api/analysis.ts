import { useQuery } from '@tanstack/react-query'
import { api } from '@/api/client'
import type { components, operations } from '@/api/generated'
import { toDashboardQuery } from '@/api/dashboard'
import type { DashboardSearch } from '@/router'

type AnalysisFilter = NonNullable<operations['GetAdminTweaks']['parameters']['query']>
type AdminError = { title?: string; detail?: string }

async function unwrap<T>(request: Promise<{ data?: T; error?: unknown; response: Response }>): Promise<T> {
  const result = await request
  if (!result.response.ok || result.data === undefined) {
    const error = result.error as AdminError | undefined
    throw new Error(error?.detail ?? error?.title ?? 'Não foi possível carregar os dados do painel.')
  }
  return result.data
}

async function complete(request: Promise<{ error?: unknown; response: Response }>): Promise<void> {
  const result = await request
  if (!result.response.ok) {
    const error = result.error as AdminError | undefined
    throw new Error(error?.detail ?? error?.title ?? 'Não foi possível salvar a alteração.')
  }
}

function getAnalysisFilter(search: DashboardSearch): AnalysisFilter {
  const query = toDashboardQuery(search)
  return { from: query.from, to: query.to, version: query.version, hw: query.hw, windows: query.windows, mode: query.mode }
}

export function useTweaks(search: DashboardSearch, q?: string) {
  const query = { ...getAnalysisFilter(search), q }
  return useQuery({ queryKey: ['analysis-tweaks', query], queryFn: () => unwrap(api.GET('/api/tweaks', { params: { query } })), retry: false })
}

export function useTweak(search: DashboardSearch, id: string) {
  const query = getAnalysisFilter(search)
  return useQuery({ queryKey: ['analysis-tweak', query, id], queryFn: () => unwrap(api.GET('/api/tweaks/{id}', { params: { path: { id }, query } })), retry: false, enabled: Boolean(id) })
}

export function useDiagnostics(search: DashboardSearch) {
  const query = getAnalysisFilter(search)
  return useQuery({ queryKey: ['analysis-diagnostics', query], queryFn: () => unwrap(api.GET('/api/diagnostics', { params: { query } })), retry: false })
}

export function useGain(search: DashboardSearch) {
  const query = getAnalysisFilter(search)
  return useQuery({ queryKey: ['analysis-gain', query], queryFn: () => unwrap(api.GET('/api/gain', { params: { query } })), retry: false })
}

export function useErrors(search: DashboardSearch) {
  const query = getAnalysisFilter(search)
  return useQuery({ queryKey: ['analysis-errors', query], queryFn: () => unwrap(api.GET('/api/errors', { params: { query } })), retry: false })
}

export function useVersions(search: DashboardSearch) {
  const query = getAnalysisFilter(search)
  return useQuery({ queryKey: ['analysis-versions', query], queryFn: () => unwrap(api.GET('/api/versions', { params: { query } })), retry: false })
}

export function useFindings(severity?: 'high' | 'medium' | 'low') {
  const query = { severity }
  return useQuery({ queryKey: ['audit-findings', query], queryFn: () => unwrap(api.GET('/api/audit/findings', { params: { query } })), retry: false })
}

export function useFieldAuditExport() {
  return useQuery({ queryKey: ['field-audit-export'], queryFn: () => unwrap(api.GET('/api/audit/export')), retry: false })
}

export function useAdminBetaCodes() {
  return useQuery({ queryKey: ['admin-beta-codes'], queryFn: () => unwrap(api.GET('/api/admin/beta-codes')), retry: false })
}

export function useAdminInstallations(q?: string, page = 0) {
  const query = { q, page, pageSize: 50 }
  return useQuery({ queryKey: ['admin-installations', query], queryFn: () => unwrap(api.GET('/api/admin/installations', { params: { query } })), retry: false })
}

export function useAdminRetention() {
  return useQuery({ queryKey: ['admin-retention'], queryFn: () => unwrap(api.GET('/api/admin/retention')), retry: false })
}

export function useAdminWebhook() {
  return useQuery({ queryKey: ['admin-webhook'], queryFn: () => unwrap(api.GET('/api/admin/webhook')), retry: false })
}

export function useAdminState() {
  return useQuery({ queryKey: ['admin-state'], queryFn: () => unwrap(api.GET('/api/admin/state')), retry: false, refetchInterval: 30_000 })
}

export function useAdminAuditLog() {
  const query = { page: 0, pageSize: 100 }
  return useQuery({ queryKey: ['admin-audit-log', query], queryFn: () => unwrap(api.GET('/api/admin/audit-log', { params: { query } })), retry: false })
}

export async function createBetaCode(label: string): Promise<components['schemas']['CreatedBetaCodeResponse']> {
  return unwrap(api.POST('/api/admin/beta-codes', { body: { label } }))
}

export async function revokeBetaCode(id: string) {
  return complete(api.POST('/api/admin/beta-codes/{id}/revoke', { params: { path: { id } } }))
}

export async function revokeInstallation(id: string) {
  return complete(api.POST('/api/admin/installations/{id}/revoke', { params: { path: { id } } }))
}

export async function deleteInstallation(id: string) {
  return complete(api.DELETE('/api/admin/installations/{id}', { params: { path: { id } } }))
}

export async function updateRetention(months: number) {
  return unwrap(api.PUT('/api/admin/retention', { body: { months } }))
}

export async function updateWebhook(url: string) {
  return unwrap(api.PUT('/api/admin/webhook', { body: { url: url.trim() || null } }))
}

export async function listFindings() {
  return unwrap(api.GET('/api/audit/findings'))
}
