import { Link, useParams, useRouterState } from '@tanstack/react-router'
import type { ReactNode } from 'react'
import { ArrowLeft, ArrowRight, Cpu, Gpu, Monitor, ShieldCheck } from 'lucide-react'
import { useDashboardInstallation, useDashboardRuns, toDisplayInstallation, toDisplayRun } from '@/api/dashboard'
import { Badge } from '@/components/ui/badge'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { PageHeading } from '@/components/page-heading'
import { QueryState } from '@/components/query-state'
import { formatDateTime } from '@/lib/format'

export function PcDetailPage() {
  const { pcId } = useParams({ from: '/pcs/$pcId' })
  const search = useRouterState({ select: (state) => state.location.search })
  const pcQuery = useDashboardInstallation(pcId)
  const runsQuery = useDashboardRuns(search, undefined, pcId)
  if (pcQuery.isLoading || runsQuery.isLoading || pcQuery.isError || runsQuery.isError) {
    return <QueryState loading={pcQuery.isLoading || runsQuery.isLoading} error={pcQuery.isError || runsQuery.isError} onRetry={() => { void pcQuery.refetch(); void runsQuery.refetch() }} />
  }
  if (!pcQuery.data) return <div className="page-stack"><PageHeading eyebrow="PC" title="PC não encontrado" description="O servidor não encontrou esta instalação ou ela já foi removida." /><Link to="/pcs" search={() => ({ ...search })} className="back-link"><ArrowLeft size={15} aria-hidden="true" /> Voltar aos PCs</Link></div>

  const pc = toDisplayInstallation(pcQuery.data)
  const timeline = runsQuery.data?.pages.flatMap((page) => page.items.map(toDisplayRun)) ?? []
  const runCount = Number(runsQuery.data?.pages[0]?.totalCount ?? 0)

  return (
    <div className="page-stack">
      <Link to="/pcs" search={() => ({ ...search })} className="back-link"><ArrowLeft size={15} aria-hidden="true" /> Todos os PCs</Link>
      <PageHeading eyebrow="INSTALAÇÃO DE TESTE" title={pc.name} description={`${pc.windows} · atividade e hardware associados aos relatórios recebidos.`} action={<Badge variant={pc.revoked ? 'destructive' : 'secondary'}>{pc.revoked ? 'Instalação revogada' : 'Instalação ativa'}</Badge>} />

      <div className="pc-detail-grid">
        <Card className="hardware-card"><CardHeader className="section-card-heading"><div><span className="panel-eyebrow">CONFIGURAÇÃO</span><CardTitle>Hardware e sistema</CardTitle></div><Monitor size={20} aria-hidden="true" /></CardHeader><CardContent className="hardware-list"><HardwareItem icon={<Cpu size={17} />} label="Processador" value={pc.cpu} /><HardwareItem icon={<Gpu size={17} />} label="Placa de vídeo" value={pc.gpu} /><HardwareItem icon={<Monitor size={17} />} label="Windows" value={pc.windows} /></CardContent></Card>
        <Card className="pc-health-card"><CardHeader><span className="panel-eyebrow">RESUMO DO PC</span><CardTitle>Atividade registrada</CardTitle></CardHeader><CardContent><div className="pc-health-value">{pc.health || '—'}{pc.health > 0 && <small>/100</small>}</div><p>{pc.health > 0 ? 'Pontuação da execução mais recente registrada.' : 'Nenhuma pontuação de saúde foi registrada.'}</p><div className="health-track wide"><i style={{ width: `${Math.max(0, Math.min(100, pc.health))}%` }} /></div><div className="pc-health-stats"><div><span>Execuções no recorte</span><strong>{runCount}</strong></div><div><span>Última atividade</span><strong className="mono">{formatDateTime(pc.lastRunAt)}</strong></div></div><div className="section-callout"><ShieldCheck size={16} aria-hidden="true" /><span>A linha do tempo mostra somente relatórios recebidos pelo servidor.</span></div></CardContent></Card>
      </div>

      <Card className="timeline-card"><CardHeader className="section-card-heading"><div><span className="panel-eyebrow">HISTÓRICO</span><CardTitle>Linha do tempo de execuções</CardTitle></div><Badge variant="outline">{timeline.length.toLocaleString('pt-BR')} de {runCount.toLocaleString('pt-BR')} execuções</Badge></CardHeader><CardContent className="timeline-list">{timeline.length ? timeline.map((run) => <Link className="timeline-row" key={run.id} to="/execucoes/$runId" params={{ runId: run.id }} search={() => ({ ...search })}><span className="timeline-marker" aria-hidden="true" /><span className="timeline-main"><strong>{run.mode} · {run.level}</strong><span>{run.applied} ajustes conferidos · saúde {run.healthBefore || '—'} → {run.healthAfter || '—'}</span></span><span className="timeline-date mono">{formatDateTime(run.startedAt)}</span><span className="timeline-delay">{run.failed ? <Badge variant="destructive">{run.failed} falha(s)</Badge> : <Badge variant="secondary">Recebida</Badge>}</span><ArrowRight size={15} aria-hidden="true" /></Link>) : <p className="empty-state">Este PC ainda não tem execuções neste recorte.</p>}{runsQuery.hasNextPage && <button className="timeline-load-more" type="button" onClick={() => { void runsQuery.fetchNextPage() }} disabled={runsQuery.isFetchingNextPage}>{runsQuery.isFetchingNextPage ? 'Carregando…' : 'Carregar mais execuções'}</button>}</CardContent></Card>
    </div>
  )
}

function HardwareItem({ icon, label, value }: { icon: ReactNode; label: string; value: string }) {
  return <div className="hardware-item"><span className="hardware-icon">{icon}</span><div><span>{label}</span><strong>{value}</strong></div></div>
}
