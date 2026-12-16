import { useMemo, type ReactNode } from 'react'
import { Link, useRouterState } from '@tanstack/react-router'
import { ArrowDownRight, ArrowRight, ArrowUpRight, Check, Clock3, HeartPulse, TriangleAlert } from 'lucide-react'
import { useDashboardOverview, useDashboardRuns, toDisplayRun } from '@/api/dashboard'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { PageHeading } from '@/components/page-heading'
import { QueryState } from '@/components/query-state'
import type { DashboardSearch } from '@/router'
import { formatDateTime, formatDelay, formatTime } from '@/lib/format'
import { isDelayed } from '@/lib/activity'

const chartView = { width: 720, height: 180, left: 18, right: 8, top: 10, bottom: 6 }

export function OverviewPage() {
  const search = useRouterState({ select: (state) => state.location.search }) as DashboardSearch
  const overview = useDashboardOverview(search)
  const recentRuns = useDashboardRuns(search)
  const statistics = overview.data?.statistics
  const selectedRuns = useMemo(() => recentRuns.data?.pages.flatMap((page) => page.items.map(toDisplayRun)) ?? [], [recentRuns.data])
  const chartData = useMemo(() => buildActivitySeries(statistics?.activity ?? [], search), [statistics?.activity, search])
  const totalReports = Number(statistics?.totalReports ?? 0)
  const delayedCount = Number(statistics?.delayedReports ?? 0)
  const latest = selectedRuns[0]
  const applied = Number(statistics?.appliedAndVerified ?? 0)
  const unverified = Number(statistics?.appliedUnverified ?? 0)
  const failed = Number(statistics?.failedTweaks ?? 0)
  const attempts = applied + unverified + failed
  const verifiedPercent = attempts === 0 ? 0 : applied / attempts * 100
  const failurePercent = attempts === 0 ? 0 : failed / attempts * 100
  const healthBefore = statistics?.averageHealthBefore === null || statistics?.averageHealthBefore === undefined ? null : Number(statistics.averageHealthBefore)
  const healthAfter = statistics?.averageHealthAfter === null || statistics?.averageHealthAfter === undefined ? null : Number(statistics.averageHealthAfter)
  const medianGain = statistics?.medianGain === null || statistics?.medianGain === undefined ? null : Number(statistics.medianGain)

  if (overview.isLoading || recentRuns.isLoading || overview.isError || recentRuns.isError) {
    return <QueryState loading={overview.isLoading || recentRuns.isLoading} error={overview.isError || recentRuns.isError} onRetry={() => { void overview.refetch(); void recentRuns.refetch() }} />
  }

  const plotWidth = chartView.width - chartView.left - chartView.right
  const plotHeight = chartView.height - chartView.top - chartView.bottom
  const slotWidth = plotWidth / Math.max(chartData.length, 1)
  const barWidth = Math.min(32, slotWidth * 0.64)
  const maximumReports = Math.max(1, ...chartData.map((item) => item.runs))
  const labelCount = Math.min(7, chartData.length)
  const labelIndices = new Set(Array.from({ length: labelCount }, (_, index) => (
    chartData.length <= 1 ? 0 : Math.round(index * (chartData.length - 1) / (labelCount - 1))
  )))

  return (
    <div className="page-stack">
      <PageHeading eyebrow="PAINEL DE OPERAÇÃO" title="Visão geral" description="Atividade dos relatórios e envios atrasados, com hardware e execução no mesmo contexto." />

      <section className="summary-banner" aria-label="Resumo do período">
        <div className="summary-icon"><Clock3 size={20} aria-hidden="true" /></div>
        <div><span className="summary-kicker">ATIVIDADE NO RECORTE ATUAL</span><p>{totalReports === 0 ? <strong>Nenhum relatório chegou neste período.</strong> : <><strong>{delayedCount} {delayedCount === 1 ? 'relatório chegou' : 'relatórios chegaram'} com atraso</strong> e {overview.data?.alerts.length ?? 0} alertas aguardam revisão.</>}</p></div>
        <Link to="/execucoes" search={() => ({ ...search })} className="summary-link">Ver execuções <ArrowRight size={15} aria-hidden="true" /></Link>
      </section>

      <section className="metric-grid" aria-label="Indicadores principais">
        <MetricCard label="PCs ativos · 30 dias" value={formatCount(Number(statistics?.activePcs ?? 0))} detail="com relatório recebido" icon={<span className="metric-dot violet" />} href="/pcs" search={search} />
        <MetricCard label="Execuções · 7 dias" value={formatCount(Number(statistics?.runs7Days ?? 0))} detail="relatórios recebidos" icon={<span className="metric-dot lilac" />} href="/execucoes" search={search} />
        <MetricCard label="Execuções · 30 dias" value={formatCount(Number(statistics?.runs30Days ?? 0))} detail="relatórios recebidos" icon={<span className="metric-dot lilac" />} href="/execucoes" search={search} />
        <MetricCard label="Ajustes conferidos" value={formatPercent(verifiedPercent)} detail="das tentativas de aplicação" icon={<Check size={18} />} direction="up" href="/execucoes" search={search} />
        <MetricCard label="Taxa de falha" value={formatPercent(failurePercent)} detail="das tentativas de aplicação" icon={<TriangleAlert size={18} />} direction="down" href="/execucoes" search={search} />
        <MetricCard label="Saúde média" value={healthBefore === null || healthAfter === null ? '—' : `${Math.round(healthBefore)} → ${Math.round(healthAfter)}`} detail={healthBefore === null || healthAfter === null ? 'sem pontuações disponíveis' : `antes e depois · ${healthAfter - healthBefore >= 0 ? '+' : ''}${Math.round(healthAfter - healthBefore)} pontos`} icon={<HeartPulse size={18} />} href="/execucoes" search={search} />
        <MetricCard label="Mediana GN-01" value={medianGain === null ? '—' : `${medianGain > 0 ? '+' : ''}${medianGain.toFixed(1)}%`} detail="nas medições A/B disponíveis" icon={<ArrowUpRight size={18} />} href="/execucoes" search={search} />
      </section>

      <div className="overview-grid">
        <Card className="chart-card">
          <CardHeader className="panel-heading">
            <div><span className="panel-eyebrow">ATIVIDADE</span><CardTitle>Relatórios recebidos por dia</CardTitle><p className="panel-description">{formatCount(totalReports)} execuções no recorte aplicado</p></div>
            <Badge variant="outline">{periodLabel(search)}</Badge>
          </CardHeader>
          <CardContent>
            <div className="activity-chart" role="img" aria-label="Gráfico diário de relatórios recebidos">
              <svg className="activity-chart-svg" viewBox={`0 0 ${chartView.width} ${chartView.height}`} aria-hidden="true">
                <g className="chart-grid">
                  {[0, 1, 2, 3].map((line) => {
                    const y = chartView.top + plotHeight * line / 3
                    return <line key={line} className="chart-gridline" x1={chartView.left} y1={y} x2={chartView.width - chartView.right} y2={y} />
                  })}
                </g>
                <g className="chart-bars">
                  {chartData.map((item, index) => {
                    const barHeight = plotHeight * item.runs / maximumReports
                    const x = chartView.left + index * slotWidth + (slotWidth - barWidth) / 2
                    const y = chartView.top + plotHeight - barHeight
                    return (
                      <rect
                        key={item.date}
                        className="activity-bar"
                        x={x}
                        y={y}
                        width={barWidth}
                        height={barHeight}
                        rx={Math.min(4, barWidth / 2)}
                      >
                        <title>{`${item.day}: ${formatCount(item.runs)} relatórios`}</title>
                      </rect>
                    )
                  })}
                </g>
              </svg>
              <div className="chart-axis-labels" aria-hidden="true">
                {chartData.map((item, index) => labelIndices.has(index) ? (
                  <span key={item.date} className="chart-axis-label">{item.day}</span>
                ) : null)}
              </div>
            </div>
            <div className="chart-summary"><span><i aria-hidden="true" /> Relatórios recebidos</span><strong>{formatCount(totalReports)} no recorte</strong><span className="chart-period">{periodLabel(search)}</span></div>
            <table className="sr-only"><caption>Quantidade de relatórios recebidos por dia</caption><thead><tr><th>Dia</th><th>Relatórios</th></tr></thead><tbody>{chartData.map((item) => <tr key={item.date}><td>{item.date}</td><td>{item.runs}</td></tr>)}</tbody></table>
          </CardContent>
        </Card>

        <Card className="arrival-card">
          <CardHeader className="panel-heading">
            <div><span className="panel-eyebrow">FOLHA DE SESSÃO</span><CardTitle>Último recebimento</CardTitle><p className="panel-description">Início da execução e chegada ao servidor</p></div>
            {latest && <span className="received-state"><i aria-hidden="true" /> Recebido</span>}
          </CardHeader>
          <CardContent>
            {latest ? <>
              <div className="arrival-pc"><span className="pc-avatar">{latest.pcName.slice(-2)}</span><div><strong>{latest.pcName}</strong><span>{latest.hardware} · {latest.windows}</span></div></div>
              <div className="arrival-track" aria-label={`Relatório recebido após ${formatDelay(latest.startedAt, latest.receivedAt)}`}>
                <div className="track-event"><span className="track-point start" /><span className="track-label">Iniciada</span><strong className="mono">{formatTime(latest.startedAt)}</strong></div>
                <div className="track-line"><span /></div>
                <div className="track-event end"><span className="track-point finish" /><span className="track-label">Recebida</span><strong className="mono">{formatTime(latest.receivedAt)}</strong></div>
              </div>
              <div className="arrival-meta"><span>Tempo de envio</span><Badge variant={isDelayed(latest) ? 'secondary' : 'outline'} className={isDelayed(latest) ? 'delay-badge' : ''}>{formatDelay(latest.startedAt, latest.receivedAt)}</Badge><span>Modo</span><strong>{latest.mode}</strong></div>
              <Link to="/execucoes/$runId" params={{ runId: latest.id }} search={() => ({ ...search })} className="card-link">Abrir execução <ArrowRight size={15} aria-hidden="true" /></Link>
            </> : <p className="empty-state">Não há relatórios neste recorte. Amplie o período ou remova um filtro.</p>}
          </CardContent>
        </Card>
      </div>

      <div className="lower-grid">
        <Card className="recent-card">
          <CardHeader className="section-card-heading"><div><span className="panel-eyebrow">ACOMPANHAMENTO</span><CardTitle>Execuções recentes</CardTitle></div><Button variant="ghost" size="sm" render={<Link to="/execucoes" search={() => ({ ...search })} />}>Ver todas <ArrowRight size={14} aria-hidden="true" /></Button></CardHeader>
          <CardContent className="recent-list">
            {selectedRuns.length > 0 ? selectedRuns.slice(0, 4).map((run) => (
              <Link key={run.id} to="/execucoes/$runId" params={{ runId: run.id }} search={() => ({ ...search })} className="recent-row">
                <span className="recent-status" aria-hidden="true">{run.failed > 0 ? <TriangleAlert size={16} /> : <Check size={16} />}</span>
                <span className="recent-pc"><strong>{run.pcName}</strong><span>{run.hardware} · {run.mode}</span></span>
                <span className="recent-time"><strong className="mono">{formatDateTime(run.startedAt)}</strong><span>{isDelayed(run) ? <Badge className="delay-badge">Atraso {formatDelay(run.startedAt, run.receivedAt)}</Badge> : 'Recebida em seguida'}</span></span>
                <ArrowRight className="recent-arrow" size={15} aria-hidden="true" />
              </Link>
            )) : <p className="empty-state">Nenhuma execução corresponde aos filtros atuais.</p>}
          </CardContent>
        </Card>

        <Card id="alerts" className="alerts-card">
          <CardHeader className="section-card-heading"><div><span className="panel-eyebrow">REVISÃO</span><CardTitle>Alertas abertos</CardTitle></div><Badge variant="secondary">{overview.data?.alerts.length ?? 0}</Badge></CardHeader>
          <CardContent className="alert-list">
            {overview.data?.alerts.length ? overview.data.alerts.map((alert) => <div className="alert-row" key={alert.id}><span className="alert-severity"><TriangleAlert size={16} aria-hidden="true" /></span><div><strong>{alert.kind}</strong><p>{alert.key} · {formatDateTime(alert.openedAt)}</p><Badge variant={alert.severity === 'critical' ? 'destructive' : 'outline'}>{alert.severity === 'critical' ? 'Alta' : alert.severity === 'warning' ? 'Média' : 'Informativa'}</Badge></div></div>) : <p className="empty-state">Nenhum alerta aberto aguarda revisão.</p>}
            <Link to="/execucoes" search={() => ({ ...search })} className="card-link">Ver execuções <ArrowRight size={15} aria-hidden="true" /></Link>
          </CardContent>
        </Card>
      </div>
    </div>
  )
}

function MetricCard({ label, value, detail, icon, direction, href, search }: { label: string; value: string; detail: string; icon: ReactNode; direction?: 'up' | 'down'; href: '/' | '/pcs' | '/execucoes'; search: DashboardSearch }) {
  const Indicator = direction === 'down' ? ArrowDownRight : ArrowUpRight
  return (
    <Link to={href} search={() => ({ ...search })} className="metric-link">
      <Card className="metric-card"><CardContent>
        <div className="metric-top"><span>{label}</span><span className="metric-icon">{icon}</span></div>
        <div className="metric-value tabular">{value}</div>
        <div className="metric-detail">{direction && <span className={direction === 'up' ? 'metric-trend positive' : 'metric-trend neutral'}><Indicator size={14} /></span>}{detail}</div>
      </CardContent></Card>
    </Link>
  )
}

function formatCount(value: number): string {
  return value.toLocaleString('pt-BR')
}

function formatPercent(value: number): string {
  return `${new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 1 }).format(value)}%`
}

function periodLabel(search: DashboardSearch): string {
  if (search.period === 'custom' && search.from && search.to) return `${search.from}–${search.to}`
  if (search.period === '90d') return '90 dias'
  if (search.period === '30d') return '30 dias'
  return '7 dias'
}

function buildActivitySeries(activity: { day: string; reports: number | string }[], search: DashboardSearch) {
  const end = search.period === 'custom' && search.to ? new Date(`${search.to}T00:00:00Z`) : new Date()
  const start = search.period === 'custom' && search.from ? new Date(`${search.from}T00:00:00Z`) : new Date(end)
  if (!(search.period === 'custom' && search.from)) start.setUTCDate(start.getUTCDate() - ((search.period === '90d' ? 90 : search.period === '30d' ? 30 : 7) - 1))
  start.setUTCHours(0, 0, 0, 0)
  end.setUTCHours(0, 0, 0, 0)
  const firstDay = Math.min(start.getTime(), end.getTime())
  const days = Math.min(90, Math.max(1, Math.floor((end.getTime() - firstDay) / 86_400_000) + 1))
  const counts = new Map(activity.map((item) => [item.day, Number(item.reports)]))
  return Array.from({ length: days }, (_, index) => {
    const date = new Date(firstDay + index * 86_400_000)
    return {
      date: date.toISOString().slice(0, 10),
      day: new Intl.DateTimeFormat('pt-BR', { day: '2-digit', month: 'short', timeZone: 'UTC' }).format(date),
      runs: counts.get(date.toISOString().slice(0, 10)) ?? 0,
    }
  })
}
