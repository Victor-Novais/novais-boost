import { useId, useState, type ReactNode } from 'react'
import { Link, useNavigate, useParams, useRouterState } from '@tanstack/react-router'
import { useQueryClient } from '@tanstack/react-query'
import { ArrowDown, ArrowDownUp, ArrowLeft, ArrowUp, Copy, Download, Search } from 'lucide-react'
import type { components } from '@/api/generated'
import { useAdminAuditLog, useAdminBetaCodes, useAdminInstallations, useAdminRetention, useAdminState, useAdminWebhook, useDiagnostics, useErrors, useFieldAuditExport, useFindings, useGain, useTweak, useTweaks, useVersions, createBetaCode, deleteInstallation, revokeBetaCode, revokeInstallation, updateRetention, updateWebhook } from '@/api/analysis'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { AlertDialog, AlertDialogAction, AlertDialogCancel, AlertDialogContent, AlertDialogDescription, AlertDialogFooter, AlertDialogHeader, AlertDialogTitle } from '@/components/ui/alert-dialog'
import { Input } from '@/components/ui/input'
import { QueryState } from '@/components/query-state'
import type { DashboardSearch } from '@/router'

type Column<T> = { label: string; value: (row: T) => ReactNode; csv?: (row: T) => unknown; sortable?: boolean }
type AnalysisTableState = { query?: string; sort?: string; descending?: boolean; page?: number }

export function TweaksPage() {
  const search = useRouterState({ select: (state) => state.location.search }) as DashboardSearch
  const query = useTweaks(search)
  if (query.isLoading || query.isError || !query.data) return <QueryState loading={query.isLoading} error={query.isError || !query.data} onRetry={() => { void query.refetch() }} />
  const rows = query.data.items
  const columns: Column<components['schemas']['TweakSummary']>[] = [
    { label: 'Ajuste', value: (row) => <Link className="table-primary-link" to="/ajustes/$tweakId" params={{ tweakId: row.tweakId }} search={() => ({ ...search })}>{row.name}</Link>, csv: (row) => row.name },
    { label: 'ID', value: (row) => <code className="mono" translate="no">{row.tweakId}</code>, csv: (row) => row.tweakId },
    { label: 'Execuções', value: (row) => row.executions, csv: (row) => row.executions },
    { label: 'Aplicado e conferido', value: (row) => row.appliedVerified, csv: (row) => row.appliedVerified },
    { label: 'Sem conferência', value: (row) => row.appliedUnverified, csv: (row) => row.appliedUnverified },
    { label: 'Já estava', value: (row) => row.alreadySet, csv: (row) => row.alreadySet },
    { label: 'Pulou', value: (row) => row.skipped, csv: (row) => row.skipped },
    { label: 'Falhou', value: (row) => <strong className={Number(row.failed) ? 'analysis-danger' : ''}>{row.failed}</strong>, csv: (row) => row.failed },
    { label: 'Taxa de falha', value: (row) => formatPercent(row.failureRatePercent), csv: (row) => row.failureRatePercent },
  ]
  return <AnalysisPage title="Ajustes" description="Resultados por ajuste no recorte global atual.">
    <AnalysisTable rows={rows} columns={columns} rowKey={(row) => row.tweakId} empty="Nenhum ajuste consta neste recorte. Amplie o período ou remova filtros." exportName="novais-ajustes.csv" />
  </AnalysisPage>
}

export function TweakDetailPage() {
  const search = useRouterState({ select: (state) => state.location.search }) as DashboardSearch
  const { tweakId = '' } = useParams({ from: '/ajustes/$tweakId' })
  const query = useTweak(search, tweakId)
  if (query.isLoading || query.isError || !query.data) return <QueryState loading={query.isLoading} error={query.isError || !query.data} onRetry={() => { void query.refetch() }} />
  const data = query.data
  const reasonColumns: Column<components['schemas']['TweakReasonCount']>[] = [
    { label: 'Resultado', value: (row) => statusText(row.status), csv: (row) => statusText(row.status) },
    { label: 'Motivo', value: (row) => row.reason ? reasonText(row.reason) : 'Sem motivo registrado', csv: (row) => row.reason ?? '' },
    { label: 'Ocorrências', value: (row) => row.count, csv: (row) => row.count },
  ]
  const hardwareColumns: Column<components['schemas']['TweakFailureBreakdown']>[] = [
    { label: 'Hardware', value: (row) => row.hardwareClass ?? '—', csv: (row) => row.hardwareClass ?? '' },
    { label: 'Falhas', value: (row) => row.count, csv: (row) => row.count },
  ]
  const versionColumns: Column<components['schemas']['TweakFailureBreakdown']>[] = [
    { label: 'Versão', value: (row) => <code className="mono" translate="no">{row.appVersion}</code>, csv: (row) => row.appVersion ?? '' },
    { label: 'Falhas', value: (row) => row.count, csv: (row) => row.count },
  ]
  const windowsColumns: Column<components['schemas']['TweakFailureBreakdown']>[] = [
    { label: 'Windows', value: (row) => row.windowsBuild ?? 'Desconhecido', csv: (row) => row.windowsBuild ?? '' },
    { label: 'Falhas', value: (row) => row.count, csv: (row) => row.count },
  ]
  const runColumns: Column<components['schemas']['TweakRunReference']>[] = [
    { label: 'Iniciada', value: (row) => <time className="mono" dateTime={row.startedAt}>{formatDate(row.startedAt)}</time>, csv: (row) => row.startedAt },
    { label: 'Versão', value: (row) => <code className="mono" translate="no">{row.appVersion}</code>, csv: (row) => row.appVersion },
    { label: 'Modo', value: (row) => row.mode === 'apply' ? 'Aplicação' : 'Simulação', csv: (row) => row.mode },
    { label: 'Resultado', value: (row) => statusText(row.status), csv: (row) => row.status },
    { label: 'Abrir', value: (row) => <Link className="table-primary-link" to="/execucoes/$runId" params={{ runId: row.id }} search={() => ({ ...search })}>Execução</Link> },
  ]
  return <AnalysisPage title={data.name} description={`ID ${data.tweakId} · ${Number(data.executions).toLocaleString('pt-BR')} resultados no recorte atual.`} back={<Link to="/ajustes" search={() => ({ ...search })} className="back-link"><ArrowLeft size={14} aria-hidden="true" /> Ajustes</Link>}>
    <section className="analysis-section"><h2>Motivos registrados</h2><AnalysisTable rows={data.reasons} columns={reasonColumns} rowKey={(row) => `${row.status}-${row.reason}`} empty="Não há pulos ou falhas com motivo neste recorte." /></section>
    <div className="analysis-split"><section className="analysis-section"><h2>Falhas por hardware</h2><AnalysisTable rows={data.failuresByHardware} columns={hardwareColumns} rowKey={(row) => row.hardwareClass ?? ''} empty="Nenhuma falha registrada." /></section><section className="analysis-section"><h2>Falhas por Windows</h2><AnalysisTable rows={data.failuresByWindows} columns={windowsColumns} rowKey={(row) => row.windowsBuild ?? ''} empty="Nenhuma falha registrada." /></section><section className="analysis-section"><h2>Falhas por versão</h2><AnalysisTable rows={data.failuresByVersion} columns={versionColumns} rowKey={(row) => row.appVersion ?? ''} empty="Nenhuma falha registrada." /></section></div>
    <section className="analysis-section"><h2>Execuções recentes</h2><AnalysisTable rows={data.recentRuns} columns={runColumns} rowKey={(row) => row.id} empty="Nenhuma execução para este ajuste." /></section>
  </AnalysisPage>
}

export function DiagnosticsPage() {
  const search = useRouterState({ select: (state) => state.location.search }) as DashboardSearch
  const query = useDiagnostics(search)
  if (query.isLoading || query.isError || !query.data) return <QueryState loading={query.isLoading} error={query.isError || !query.data} onRetry={() => { void query.refetch() }} />
  const columns: Column<components['schemas']['DiagnosticSummary']>[] = [
    { label: 'Regra', value: (row) => <span><strong>{row.title}</strong><small className="analysis-subline mono">{row.ruleId}</small></span>, csv: (row) => `${row.title} (${row.ruleId})` },
    { label: 'Disparos antes', value: (row) => row.triggeredBefore, csv: (row) => row.triggeredBefore },
    { label: 'Resolvidas depois', value: (row) => row.resolved, csv: (row) => row.resolved },
    { label: 'Resolvidas (%)', value: (row) => formatPercent(row.resolutionPercent), csv: (row) => row.resolutionPercent },
    { label: 'Persistentes', value: (row) => row.persistent, csv: (row) => row.persistent },
    { label: 'Novas depois', value: (row) => row.newAfter, csv: (row) => row.newAfter },
    { label: 'Suspeitas', value: (row) => row.suspectCount, csv: (row) => row.suspectCount },
    { label: 'Gravidade', value: (row) => row.severity, csv: (row) => row.severity },
  ]
  return <AnalysisPage title="Diagnóstico" description="Regras que apareceram antes e depois da otimização, no recorte global atual."><AnalysisTable rows={query.data.items} columns={columns} rowKey={(row) => row.ruleId} empty="Nenhuma regra foi registrada neste período." exportName="novais-diagnostico.csv" /></AnalysisPage>
}

export function GainPage() {
  const search = useRouterState({ select: (state) => state.location.search }) as DashboardSearch
  const query = useGain(search)
  if (query.isLoading || query.isError || !query.data) return <QueryState loading={query.isLoading} error={query.isError || !query.data} onRetry={() => { void query.refetch() }} />
  const communityColumns: Column<components['schemas']['CommunityGainGroup']>[] = [
    { label: 'Hardware', value: (row) => row.hardwareClass, csv: (row) => row.hardwareClass },
    { label: 'Grupo', value: (row) => row.group, csv: (row) => row.group },
    { label: 'Jogo', value: (row) => row.game, csv: (row) => row.game },
    { label: 'A/B', value: (row) => row.count, csv: (row) => row.count },
    { label: 'FPS médio', value: (row) => formatPercent(row.averageFpsChange), csv: (row) => row.averageFpsChange },
    { label: '1% low', value: (row) => formatPercent(row.averageOnePercentLowChange), csv: (row) => row.averageOnePercentLowChange },
    { label: 'IC 95%', value: (row) => `${formatPercent(row.averageCiLow)} a ${formatPercent(row.averageCiHigh)}`, csv: (row) => `${row.averageCiLow}..${row.averageCiHigh}` },
    { label: 'Com ganho comprovado', value: (row) => row.provenGainCount, csv: (row) => row.provenGainCount },
  ]
  const runColumns: Column<components['schemas']['RunGainGroup']>[] = [
    { label: 'Hardware', value: (row) => row.hardwareClass, csv: (row) => row.hardwareClass },
    { label: 'Medições GN-01', value: (row) => row.count, csv: (row) => row.count },
    { label: 'GN-01 médio', value: (row) => formatPercent(row.averageGainIndex), csv: (row) => row.averageGainIndex },
    { label: 'IC médio', value: (row) => row.averageCiLow == null || row.averageCiHigh == null ? '—' : `${formatPercent(row.averageCiLow)} a ${formatPercent(row.averageCiHigh)}`, csv: (row) => row.averageCiLow == null || row.averageCiHigh == null ? '' : `${row.averageCiLow}..${row.averageCiHigh}` },
  ]
  return <AnalysisPage title="Ganho" description="GN-01 e intervalos de confiança permanecem associados à execução ou ao grupo A/B medido.">
    <p className="analysis-note">{Number(query.data.abWithoutProvenGain).toLocaleString('pt-BR')} ensaios A/B sem limite inferior do IC acima de zero.</p>
    <section className="analysis-section"><h2>GN-01 por hardware</h2><AnalysisTable rows={query.data.runs} columns={runColumns} rowKey={(row) => row.hardwareClass} empty="Nenhuma medição GN-01 neste recorte." exportName="novais-gn01.csv" /></section>
    <section className="analysis-section"><h2>Resultados A/B por grupo e jogo</h2><AnalysisTable rows={query.data.community} columns={communityColumns} rowKey={(row) => `${row.hardwareClass}-${row.group}-${row.game}`} empty="Nenhum resultado coletivo neste recorte." exportName="novais-ganho-ab.csv" /></section>
  </AnalysisPage>
}

export function ErrorsPage() {
  const search = useRouterState({ select: (state) => state.location.search }) as DashboardSearch
  const query = useErrors(search)
  if (query.isLoading || query.isError || !query.data) return <QueryState loading={query.isLoading} error={query.isError || !query.data} onRetry={() => { void query.refetch() }} />
  const columns: Column<components['schemas']['ErrorSignatureSummary']>[] = [
    { label: 'Assinatura', value: (row) => <code className="mono" translate="no">{row.signature}</code>, csv: (row) => row.signature },
    { label: 'Tipo', value: (row) => row.type, csv: (row) => row.type },
    { label: 'Etapa', value: (row) => row.stage, csv: (row) => row.stage },
    { label: 'Versão', value: (row) => <code className="mono" translate="no">{row.appVersion}</code>, csv: (row) => row.appVersion },
    { label: 'PCs', value: (row) => row.installations, csv: (row) => row.installations },
    { label: 'Ocorrências', value: (row) => row.occurrences, csv: (row) => row.occurrences },
    { label: 'Primeira vez', value: (row) => <time className="mono">{formatDate(row.firstSeen)}</time>, csv: (row) => row.firstSeen },
    { label: 'Última vez', value: (row) => <time className="mono">{formatDate(row.lastSeen)}</time>, csv: (row) => row.lastSeen },
  ]
  return <AnalysisPage title="Erros" description="Assinaturas redigidas agrupadas por etapa, versão e quantidade de instalações."><AnalysisTable rows={query.data.items} columns={columns} rowKey={(row) => `${row.signature}-${row.appVersion}-${row.source}`} empty="Nenhum erro foi recebido neste recorte." exportName="novais-erros.csv" /></AnalysisPage>
}

export function VersionsPage() {
  const search = useRouterState({ select: (state) => state.location.search }) as DashboardSearch
  const query = useVersions(search)
  if (query.isLoading || query.isError || !query.data) return <QueryState loading={query.isLoading} error={query.isError || !query.data} onRetry={() => { void query.refetch() }} />
  const columns: Column<components['schemas']['VersionSummary']>[] = [
    { label: 'Versão', value: (row) => <code className="mono" translate="no">{row.version}</code>, csv: (row) => row.version },
    { label: 'Execuções', value: (row) => row.runs, csv: (row) => row.runs },
    { label: 'PCs', value: (row) => row.installations, csv: (row) => row.installations },
    { label: 'Falhas', value: (row) => row.failedTweaks, csv: (row) => row.failedTweaks },
    { label: 'Aplicações', value: (row) => row.appliedTweaks, csv: (row) => row.appliedTweaks },
    { label: 'Primeira execução', value: (row) => <time className="mono">{formatDate(row.firstRunAt)}</time>, csv: (row) => row.firstRunAt },
    { label: 'Última execução', value: (row) => <time className="mono">{formatDate(row.lastRunAt)}</time>, csv: (row) => row.lastRunAt },
  ]
  const delta = query.data.latestDifference
  return <AnalysisPage title="Versões" description="Comparação das duas versões mais recentes no recorte global atual.">
    {delta ? <div className="analysis-note" role="status"><strong>{delta.currentVersion} × {delta.previousVersion}</strong><span>Variação na taxa de falha: {formatPercent(delta.failureRateDifferencePercent)} · {Number(delta.runCountDifference) > 0 ? '+' : ''}{delta.runCountDifference} execuções · {Number(delta.installationCountDifference) > 0 ? '+' : ''}{delta.installationCountDifference} PCs</span></div> : <p className="analysis-note">São necessárias duas versões com execuções para calcular diferenças.</p>}
    <AnalysisTable rows={query.data.versions} columns={columns} rowKey={(row) => row.version} empty="Nenhuma versão no recorte atual." exportName="novais-versoes.csv" />
  </AnalysisPage>
}

export function AuditPage() {
  const query = useFindings()
  const fieldExport = useFieldAuditExport()
  if (query.isLoading || query.isError || !query.data || fieldExport.isLoading || fieldExport.isError || !fieldExport.data) return <QueryState loading={query.isLoading || fieldExport.isLoading} error={query.isError || fieldExport.isError || !query.data || !fieldExport.data} onRetry={() => { void query.refetch(); void fieldExport.refetch() }} />
  const columns: Column<components['schemas']['AuditFinding']>[] = [
    { label: 'Achado', value: (row) => <span><strong>{findingName(row.kind)}</strong><small className="analysis-subline mono">{row.key}</small></span>, csv: (row) => `${row.kind}: ${row.key}` },
    { label: 'Gravidade', value: (row) => <Badge variant={row.severity === 'high' ? 'destructive' : 'outline'}>{severityText(row.severity)}</Badge>, csv: (row) => row.severity },
    { label: 'Aberto em', value: (row) => <time className="mono">{formatDate(row.openedAt)}</time>, csv: (row) => row.openedAt },
    { label: 'Última evidência', value: (row) => <time className="mono">{formatDate(row.lastSeenAt)}</time>, csv: (row) => row.lastSeenAt },
    { label: 'Ação sugerida', value: (row) => row.suggestedAction, csv: (row) => row.suggestedAction },
  ]
  const openCount = Number(fieldExport.data.openFindingCount)
  const findingLabel = openCount === 1 ? 'achado aberto' : 'achados abertos'
  return <AnalysisPage title="Auditoria" description="Achados abertos, evidência de origem e uma ação recomendada para revisão."><div className="analysis-toolbar"><span>{openCount.toLocaleString('pt-BR')} {findingLabel}, agregados sem identificadores</span><Button variant="outline" size="sm" onClick={() => downloadJson('audit.json', fieldExport.data)}><Download size={14} aria-hidden="true" /> Exportar audit.json</Button></div><AnalysisTable rows={query.data.items} columns={columns} rowKey={(row) => row.id} empty="Nenhum achado aguarda revisão." exportName="novais-auditoria.csv" /></AnalysisPage>
}

export function AdminPage() {
  const codes = useAdminBetaCodes()
  const retention = useAdminRetention()
  const webhook = useAdminWebhook()
  const state = useAdminState()
  const audit = useAdminAuditLog()
  const queryClient = useQueryClient()
  const [label, setLabel] = useState('')
  const [newCode, setNewCode] = useState<components['schemas']['CreatedBetaCodeResponse'] | null>(null)
  const [retentionValue, setRetentionValue] = useState<number | null>(null)
  const [webhookUrl, setWebhookUrl] = useState('')
  const [installationSearch, setInstallationSearch] = useState('')
  const [installationPage, setInstallationPage] = useState(0)
  const filteredInstallations = useAdminInstallations(installationSearch, installationPage)
  const [confirmDelete, setConfirmDelete] = useState<components['schemas']['AdminInstallationSummary'] | null>(null)
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')
  const queries = [codes, retention, webhook, state, audit, filteredInstallations]
  const loading = queries.some((query) => query.isLoading)
  const failed = queries.find((query) => query.isError)

  async function runAction(action: () => Promise<void>, success: string) {
    setBusy(true); setError(''); setMessage('')
    try { await action(); setMessage(success); await queryClient.invalidateQueries() }
    catch (reason) { setError(reason instanceof Error ? reason.message : 'Não foi possível concluir a ação.') }
    finally { setBusy(false) }
  }

  if (loading || failed || !codes.data || !filteredInstallations.data || !retention.data || !webhook.data || !state.data || !audit.data) return <QueryState loading={loading} error={Boolean(failed) || !loading} onRetry={() => { for (const query of queries) void query.refetch() }} />
  const codeColumns: Column<components['schemas']['BetaCodeSummary']>[] = [
    { label: 'Rótulo', value: (row) => row.label, csv: (row) => row.label },
    { label: 'Criado', value: (row) => <time className="mono">{formatDate(row.createdAt)}</time>, csv: (row) => row.createdAt },
    { label: 'Estado', value: (row) => row.revokedAt ? <Badge variant="outline">Revogado</Badge> : <Badge>Ativo</Badge>, csv: (row) => row.revokedAt ? 'Revogado' : 'Ativo' },
    { label: 'Ação', value: (row) => <Button size="sm" variant="outline" disabled={busy || Boolean(row.revokedAt)} onClick={() => void runAction(async () => { await revokeBetaCode(row.id) }, 'Código beta revogado.')}>Revogar</Button> },
  ]
  const installationColumns: Column<components['schemas']['AdminInstallationSummary']>[] = [
    { label: 'PC', value: (row) => <span><strong>{row.pcName}</strong><small className="analysis-subline mono">{row.id}</small></span>, csv: (row) => row.pcName },
    { label: 'Hardware', value: (row) => row.hardwareClass, csv: (row) => row.hardwareClass },
    { label: 'Versão', value: (row) => <code className="mono" translate="no">{row.appVersion}</code>, csv: (row) => row.appVersion },
    { label: 'Último envio', value: (row) => <time className="mono">{formatDate(row.lastSeen)}</time>, csv: (row) => row.lastSeen },
    { label: 'Estado', value: (row) => row.revokedAt ? 'Revogado' : row.suspect ? 'Suspeito' : 'Ativo', csv: (row) => row.revokedAt ? 'Revogado' : row.suspect ? 'Suspeito' : 'Ativo' },
    { label: 'Ações', value: (row) => <span className="admin-row-actions"><Button size="sm" variant="outline" disabled={busy || Boolean(row.revokedAt)} onClick={() => void runAction(async () => { await revokeInstallation(row.id) }, 'Instalação revogada.')}>Revogar</Button><Button size="sm" variant="destructive" disabled={busy} onClick={() => setConfirmDelete(row)}>Excluir</Button></span> },
  ]
  const auditColumns: Column<components['schemas']['AuditLogSummary']>[] = [
    { label: 'Data', value: (row) => <time className="mono">{formatDate(row.at)}</time>, csv: (row) => row.at },
    { label: 'Ação', value: (row) => <code className="mono" translate="no">{row.action}</code>, csv: (row) => row.action },
    { label: 'Alvo', value: (row) => row.target ? <code className="mono" translate="no">{row.target}</code> : '—', csv: (row) => row.target ?? '' },
  ]
  return <AnalysisPage title="Administração" description="Acesso restrito para operar códigos, instalações e retenção de dados.">
    {message && <p className="analysis-success" role="status">{message}</p>}{error && <p className="form-error" role="alert">{error}</p>}
    <section className="analysis-section"><h2>Estado do servidor</h2><dl className="admin-status-grid"><div><dt>Banco</dt><dd>{state.data.databaseReady ? 'Pronto' : 'Indisponível'}</dd></div><div><dt>Sessão de teste</dt><dd>{state.data.sessionActive ? `Ativa desde ${formatDate(state.data.sessionStartedAt ?? '')}` : 'Desligada'}</dd></div><div><dt>Último backup</dt><dd>{state.data.latestBackupOk === true ? 'Concluído' : state.data.latestBackupOk === false ? 'Falhou' : 'Ainda não registrado'}</dd></div><div><dt>Disco usado</dt><dd>{state.data.diskUsagePercent == null ? 'Sem leitura' : formatPercent(state.data.diskUsagePercent)}</dd></div></dl></section>
    <section className="analysis-section"><h2>Códigos do beta</h2><form className="admin-inline-form" onSubmit={(event) => { event.preventDefault(); void runAction(async () => { const code = await createBetaCode(label); setNewCode(code); setLabel('') }, 'Código criado. Copie-o agora; ele não será exibido novamente.') }}><label>Rótulo do código<Input name="betaCodeLabel" autoComplete="off" value={label} onChange={(event) => setLabel(event.target.value)} maxLength={100} required /></label><Button type="submit" disabled={busy || !label.trim()}>Criar código</Button></form>{newCode && <div className="one-time-secret" role="status"><strong>Código exibido uma única vez</strong><code translate="no">{newCode.code}</code><Button variant="outline" size="sm" onClick={() => { void navigator.clipboard.writeText(newCode.code).then(() => setMessage('Código copiado.')) }}><Copy size={14} aria-hidden="true" /> Copiar código</Button></div>}<AnalysisTable rows={codes.data.items} columns={codeColumns} rowKey={(row) => row.id} empty="Nenhum código foi criado." exportName="novais-codigos-beta.csv" /></section>
    <section className="analysis-section"><h2>Instalações</h2><label className="analysis-search"><Search size={15} aria-hidden="true" /><span className="sr-only">Buscar instalação</span><Input name="installationSearch" autoComplete="off" value={installationSearch} onChange={(event) => { setInstallationSearch(event.target.value); setInstallationPage(0) }} placeholder="Buscar por PC ou classe de hardware" /></label><AnalysisTable rows={filteredInstallations.data.items} columns={installationColumns} rowKey={(row) => row.id} empty="Nenhuma instalação corresponde à busca." exportName="novais-instalacoes.csv" /><div className="admin-pagination"><span>{Number(filteredInstallations.data.totalCount).toLocaleString('pt-BR')} instalações · página {installationPage + 1}</span><div><Button size="sm" variant="outline" disabled={installationPage === 0} onClick={() => setInstallationPage((page) => page - 1)}>Anterior</Button><Button size="sm" variant="outline" disabled={(installationPage + 1) * Number(filteredInstallations.data.pageSize) >= Number(filteredInstallations.data.totalCount)} onClick={() => setInstallationPage((page) => page + 1)}>Próxima</Button></div></div></section>
    <section className="analysis-section"><h2>Retenção</h2><form className="admin-inline-form" onSubmit={(event) => { event.preventDefault(); const months = retentionValue ?? Number(retention.data.months); void runAction(async () => { await updateRetention(months) }, 'Período de retenção atualizado.') }}><label>Meses para manter relatórios<Input name="retentionMonths" autoComplete="off" type="number" min={1} max={120} value={retentionValue ?? Number(retention.data.months)} onChange={(event) => setRetentionValue(event.target.value === '' ? null : Number(event.target.value))} /></label><span className="field-hint">Permitido: 1 a 120 meses. Atual: {retention.data.months} meses.</span><Button type="submit" disabled={busy}>Salvar retenção</Button></form></section>
    <section className="analysis-section"><h2>Webhook de alertas</h2><p className="analysis-note">{webhook.data.configured ? `Configurado para ${webhook.data.host ?? 'destino permitido'}. A URL fica cifrada no banco.` : 'Nenhum destino configurado. A URL nunca é devolvida pela API.'}</p><form className="admin-inline-form" onSubmit={(event) => { event.preventDefault(); void runAction(async () => { await updateWebhook(webhookUrl) }, webhookUrl.trim() ? 'Webhook cifrado e salvo.' : 'Webhook removido.') }}><label>URL HTTPS de webhook Discord ou Telegram<Input name="webhookUrl" autoComplete="off" type="url" aria-describedby="webhook-url-hint" value={webhookUrl} onChange={(event) => setWebhookUrl(event.target.value)} placeholder="https://discord.com/api/webhooks/…" /></label><span id="webhook-url-hint" className="field-hint">No Telegram, acrescente somente ?chat_id=123 ou ?chat_id=@canal. A URL fica cifrada ao salvar.</span><Button type="submit" disabled={busy}>Salvar webhook</Button></form></section>
    <section className="analysis-section"><div className="analysis-section-heading"><h2>Registro de auditoria</h2><Button variant="outline" size="sm" onClick={() => downloadJson('novais-admin-audit.json', audit.data.items.map((row) => ({ ...row, details: parseJson(row.details) })))}><Download size={14} aria-hidden="true" /> Exportar JSON administrativo</Button></div><AnalysisTable rows={audit.data.items} columns={auditColumns} rowKey={(row) => row.id} empty="Nenhuma ação administrativa registrada." exportName="novais-admin-audit.csv" /><p className="analysis-note">Exportação contém os 100 eventos administrativos mais recentes carregados.</p></section>
    <DeleteInstallationDialog installation={confirmDelete} busy={busy} onClose={() => setConfirmDelete(null)} onConfirm={() => { if (!confirmDelete) return; const id = confirmDelete.id; void runAction(async () => { await deleteInstallation(id); setConfirmDelete(null) }, 'Instalação e dados associados excluídos.') }} />
  </AnalysisPage>
}

function DeleteInstallationDialog({ installation, busy, onClose, onConfirm }: { installation: components['schemas']['AdminInstallationSummary'] | null; busy: boolean; onClose: () => void; onConfirm: () => void }) {
  return <AlertDialog open={Boolean(installation)} onOpenChange={(open) => { if (!open && !busy) onClose() }}><AlertDialogContent><AlertDialogHeader><AlertDialogTitle>Excluir instalação e dados?</AlertDialogTitle><AlertDialogDescription>Esta ação remove relatórios, erros e resultados coletivos vinculados a <strong>{installation?.pcName}</strong>. O evento de exclusão permanece no registro administrativo.</AlertDialogDescription></AlertDialogHeader><AlertDialogFooter><AlertDialogCancel disabled={busy}>Cancelar</AlertDialogCancel><AlertDialogAction variant="destructive" disabled={busy} onClick={onConfirm}>{busy ? 'Excluindo…' : 'Excluir dados'}</AlertDialogAction></AlertDialogFooter></AlertDialogContent></AlertDialog>
}

function AnalysisPage({ title, description, back, children }: { title: string; description: string; back?: ReactNode; children: ReactNode }) {
  return <div className="page-stack"><header className="analysis-heading">{back}<h1 className="page-title">{title}</h1><p className="page-description">{description}</p></header>{children}</div>
}

function AnalysisTable<T>({ rows, columns, rowKey, empty, exportName }: { rows: T[]; columns: Column<T>[]; rowKey: (row: T) => string; empty: string; exportName?: string }) {
  const tableId = useId()
  const pathname = useRouterState({ select: (state) => state.location.pathname })
  const stateKey = `${pathname}:${tableId}`
  const navigate = useNavigate() as unknown as (options: { search: (previous: DashboardSearch) => DashboardSearch; replace: true }) => Promise<void>
  const routeSearch = useRouterState({ select: (state) => state.location.search }) as DashboardSearch
  const storedState = readAnalysisTableState(routeSearch.analysisTables)[stateKey] ?? {}
  const searchText = storedState.query ?? ''
  const sortLabel = storedState.sort ?? null
  const descending = storedState.descending ?? false
  const page = Math.max(0, storedState.page ?? 0)
  const pageSize = 50
  function updateState(patch: Partial<AnalysisTableState>) {
    const all = readAnalysisTableState(routeSearch.analysisTables)
    const next = { ...all, [stateKey]: { ...all[stateKey], ...patch } }
    void navigate({ search: (previous) => ({ ...previous, analysisTables: JSON.stringify(next) }), replace: true })
  }
  const needle = searchText.trim().toLocaleLowerCase('pt-BR')
  const filteredRows = rows.filter((row) => !needle || columns.some((column) => column.csv && String(column.csv(row) ?? '').toLocaleLowerCase('pt-BR').includes(needle)))
  const sortColumn = columns.find((column) => column.label === sortLabel)
  const collator = new Intl.Collator('pt-BR', { numeric: true, sensitivity: 'base' })
  const orderedRows = sortColumn ? [...filteredRows].sort((left, right) => {
    const leftValue = sortColumn.csv?.(left) ?? ''
    const rightValue = sortColumn.csv?.(right) ?? ''
    const order = typeof leftValue === 'number' && typeof rightValue === 'number'
      ? leftValue - rightValue
      : collator.compare(String(leftValue), String(rightValue))
    return (descending ? -order : order) || collator.compare(rowKey(left), rowKey(right))
  }) : filteredRows
  const pageCount = Math.max(1, Math.ceil(orderedRows.length / pageSize))
  const currentPage = Math.min(page, pageCount - 1)
  const pageRows = orderedRows.slice(currentPage * pageSize, (currentPage + 1) * pageSize)
  const firstRow = orderedRows.length ? currentPage * pageSize + 1 : 0
  const lastRow = Math.min((currentPage + 1) * pageSize, orderedRows.length)

  function selectSort(column: Column<T>) {
    if (column.sortable === false || !column.csv) return
    if (sortLabel === column.label) updateState({ descending: !descending, page: 0 })
    else updateState({ sort: column.label, descending: false, page: 0 })
  }

  return <div className="analysis-table-wrap">
    <div className="analysis-toolbar"><label className="analysis-search" htmlFor={`analysis-search-${tableId}`}><Search size={15} aria-hidden="true" /><span className="sr-only">Buscar nesta tabela</span><Input id={`analysis-search-${tableId}`} name={`analysisSearch${tableId}`} autoComplete="off" type="search" value={searchText} onChange={(event) => updateState({ query: event.target.value.slice(0, 100), page: 0 })} placeholder="Buscar nas linhas…" /></label><label className="analysis-mobile-sort" htmlFor={`analysis-sort-${tableId}`}><span>Ordenar por</span><select id={`analysis-sort-${tableId}`} name={`analysisSort${tableId}`} value={sortLabel ?? ''} onChange={(event) => updateState({ sort: event.target.value || undefined, descending: false, page: 0 })}><option value="">Ordem padrão</option>{columns.filter((column) => column.sortable !== false && column.csv).map((column) => <option key={column.label} value={column.label}>{column.label}</option>)}</select></label>{sortLabel && <Button className="analysis-mobile-sort-direction" size="sm" variant="outline" onClick={() => updateState({ descending: !descending })} aria-label={`${descending ? 'Decrescente' : 'Crescente'} por ${sortLabel}`}><ArrowDownUp size={14} aria-hidden="true" />{descending ? 'Decrescente' : 'Crescente'}</Button>}<span>{orderedRows.length.toLocaleString('pt-BR')} de {rows.length.toLocaleString('pt-BR')} linhas</span>{exportName && orderedRows.length > 0 && <ExportButton filename={exportName} columns={columns} rows={orderedRows} />}</div>
    <table className="analysis-table"><thead><tr>{columns.map((column) => {
      const sortable = column.sortable !== false && Boolean(column.csv)
      const active = sortLabel === column.label
      return <th key={column.label} scope="col" aria-sort={active ? descending ? 'descending' : 'ascending' : 'none'}>{sortable ? <button className="analysis-sort-button" type="button" onClick={() => selectSort(column)} aria-label={`Ordenar por ${column.label}${active ? descending ? ', decrescente' : ', crescente' : ''}`}>{column.label}{active ? descending ? <ArrowDown size={13} aria-hidden="true" /> : <ArrowUp size={13} aria-hidden="true" /> : <ArrowDownUp size={13} aria-hidden="true" />}</button> : column.label}</th>
    })}</tr></thead><tbody>{pageRows.length ? pageRows.map((row) => <tr key={rowKey(row)}>{columns.map((column) => <td key={column.label} data-label={column.label}>{column.value(row)}</td>)}</tr>) : <tr><td className="analysis-empty" colSpan={columns.length}>{rows.length && needle ? 'Nenhuma linha corresponde à busca.' : empty}</td></tr>}</tbody></table>
    {(orderedRows.length > pageSize || exportName) && <div className="analysis-table-footer"><span>{firstRow}–{lastRow} de {orderedRows.length.toLocaleString('pt-BR')} linhas</span>{orderedRows.length > pageSize && <div className="admin-pagination"><Button size="sm" variant="outline" disabled={currentPage === 0} onClick={() => updateState({ page: Math.max(0, currentPage - 1) })}>Anterior</Button><span>Página {currentPage + 1} de {pageCount}</span><Button size="sm" variant="outline" disabled={currentPage + 1 >= pageCount} onClick={() => updateState({ page: Math.min(pageCount - 1, currentPage + 1) })}>Próxima</Button></div>}</div>}
  </div>
}

function readAnalysisTableState(value: string | undefined): Record<string, AnalysisTableState> {
  if (!value) return {}
  try {
    const parsed: unknown = JSON.parse(value)
    if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) return {}
    const states: Record<string, AnalysisTableState> = {}
    for (const [key, value] of Object.entries(parsed)) {
      if (!value || typeof value !== 'object' || Array.isArray(value)) continue
      const item = value as Record<string, unknown>
      const page = typeof item.page === 'number' && Number.isSafeInteger(item.page) && item.page >= 0 && item.page <= 100_000 ? item.page : 0
      states[key] = {
        query: typeof item.query === 'string' ? item.query.slice(0, 100) : '',
        sort: typeof item.sort === 'string' ? item.sort.slice(0, 100) : undefined,
        descending: typeof item.descending === 'boolean' ? item.descending : false,
        page,
      }
    }
    return states
  } catch { return {} }
}

function ExportButton<T>({ filename, columns, rows }: { filename: string; columns: Column<T>[]; rows: T[] }) {
  return <Button variant="outline" size="sm" onClick={() => downloadCsv(filename, columns, rows)}><Download size={14} aria-hidden="true" /> Exportar CSV</Button>
}

function downloadCsv<T>(filename: string, columns: Column<T>[], rows: T[]) {
  const quote = (value: unknown) => {
    let text = String(value ?? '')
    if (/^[=+\-@\t\r]/.test(text)) text = `'${text}`
    return `"${text.replaceAll('"', '""')}"`
  }
  const content = [columns.map((column) => quote(column.label)).join(','), ...rows.map((row) => columns.map((column) => quote(column.csv?.(row) ?? '')).join(','))].join('\r\n')
  download(filename, `\uFEFF${content}`, 'text/csv;charset=utf-8')
}

function downloadJson(filename: string, value: unknown) {
  download(filename, `${JSON.stringify(value, null, 2)}\n`, 'application/json;charset=utf-8')
}

function download(filename: string, content: string, type: string) {
  const url = URL.createObjectURL(new Blob([content], { type }))
  const anchor = document.createElement('a')
  anchor.href = url; anchor.download = filename; anchor.click()
  window.setTimeout(() => URL.revokeObjectURL(url), 0)
}

function parseJson(value: string): unknown { try { return JSON.parse(value) as unknown } catch { return value } }
function formatDate(value: string): string { return value ? new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short' }).format(new Date(value)) : '—' }
function formatPercent(value: number | string): string { const number = Number(value); return `${number > 0 ? '+' : ''}${new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 2 }).format(number)}%` }
function statusText(value: string | null): string { return ({ appliedVerified: 'Aplicado e conferido', appliedUnverified: 'Aplicado sem conferência', alreadySet: 'Já estava', skipped: 'Pulou', failed: 'Falhou', reverted: 'Revertido', pending: 'Sem resultado' } as Record<string, string>)[value ?? ''] ?? value ?? 'Sem resultado' }
function reasonText(value: string): string { return ({ hardware: 'Hardware incompatível', antiCheat: 'Proteção anti-cheat', windowsVersion: 'Versão do Windows', level: 'Nível do ajuste', experimental: 'Experimental', userDeselected: 'Desmarcado pelo testador', unreadable: 'Estado não pôde ser lido', managedPc: 'PC gerenciado' } as Record<string, string>)[value] ?? value }
function severityText(value: string): string { return ({ high: 'Alta', medium: 'Média', low: 'Baixa' } as Record<string, string>)[value] ?? value }
function findingName(kind: string): string { return ({ tweak_failure_multi_pc: 'Falha em mais de um PC', tweak_unverified: 'Aplicação sem conferência', version_regression: 'Regressão de versão', new_error_signature: 'Nova assinatura de erro', error_spike: 'Pico de erros', rule_persistent: 'Regra persistente', rule_suspect: 'Regra suspeita', gain_negative: 'Ganho negativo', installation_suspect: 'Instalação suspeita', server_backup_stale: 'Backup atrasado', server_disk: 'Disco acima do limite' } as Record<string, string>)[kind] ?? kind }
