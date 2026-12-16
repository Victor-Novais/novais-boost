import { useState, type ReactNode } from 'react'
import { Link, useParams, useRouterState } from '@tanstack/react-router'
import { ArrowLeft, Check, Clipboard, Clock3, TriangleAlert } from 'lucide-react'
import { useDashboardRun, toDisplayRun } from '@/api/dashboard'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { PageHeading } from '@/components/page-heading'
import { QueryState } from '@/components/query-state'
import { runSections } from '@/data/run-sections'
import { formatDateTime, formatDelay, formatTime } from '@/lib/format'

type JsonRecord = Record<string, unknown>

export function RunDetailPage() {
  const { runId } = useParams({ from: '/execucoes/$runId' })
  const search = useRouterState({ select: (state) => state.location.search })
  const query = useDashboardRun(runId)
  const [copyStatus, setCopyStatus] = useState('')

  if (query.isLoading || query.isError) {
    return <QueryState loading={query.isLoading} error={query.isError} onRetry={() => { void query.refetch() }} />
  }
  if (!query.data) {
    return <div className="page-stack"><PageHeading eyebrow="EXECUÇÃO" title="Relatório não encontrado" description="O servidor não encontrou esta execução ou ela já foi removida." /><Link to="/execucoes" search={() => ({ ...search })} className="back-link"><ArrowLeft size={15} aria-hidden="true" /> Voltar às execuções</Link></div>
  }

  const run = toDisplayRun(query.data.run)
  const report = asRecord(query.data.report)
  const identification = asRecord(report.identification)
  const duration = valueText(identification.duration) || 'Não informada'
  const sections = [
    report.identification,
    report.hardwareAndSystem,
    report.diagnosisBefore,
    report.plan,
    report.protection,
    report.tweakResults,
    report.repairs,
    report.diagnosisAfter,
    report.measurement,
    report.errorsAndWarnings,
    report.testerOpinion,
    report.consent,
  ]

  async function copyReport() {
    try {
      await navigator.clipboard.writeText(JSON.stringify(query.data?.report ?? {}, null, 2))
      setCopyStatus('JSON copiado para a área de transferência.')
    } catch {
      setCopyStatus('Não foi possível copiar automaticamente. Selecione o JSON e copie manualmente.')
    }
  }

  return (
    <div className="page-stack">
      <Link to="/execucoes" search={() => ({ ...search })} className="back-link"><ArrowLeft size={15} aria-hidden="true" /> Todas as execuções</Link>
      <PageHeading eyebrow="RELATÓRIO RECEBIDO" title={run.pcName} description={`${run.hardware} · ${run.windows}`} action={<Badge variant="secondary">{run.mode}</Badge>} />

      <Card className="detail-sheet-card">
        <CardContent className="detail-sheet">
          <div className="detail-id"><span>ID da execução</span><strong className="mono">{run.id}</strong></div>
          <div className="detail-time"><Clock3 size={17} aria-hidden="true" /><div><span>Iniciada</span><strong className="mono">{formatDateTime(run.startedAt)}</strong></div></div>
          <div className="detail-time"><Check size={17} aria-hidden="true" /><div><span>Recebida</span><strong className="mono">{formatDateTime(run.receivedAt)}</strong></div></div>
          <div className="detail-delay"><span>Tempo de envio</span><Badge className={Date.parse(run.receivedAt) - Date.parse(run.startedAt) > 60_000 ? 'delay-badge' : ''}>{formatDelay(run.startedAt, run.receivedAt)}</Badge></div>
        </CardContent>
      </Card>

      <nav className="section-index" aria-label="Seções deste relatório">
        {runSections.map((section, index) => <a key={section} href={`#section-${index + 1}`}><span>{String(index + 1).padStart(2, '0')}</span>{section}</a>)}
      </nav>

      <div className="run-content-grid">
        <div className="run-sections">
          <ReportSection index={0} title={runSections[0]}><DetailPair label="PC" value={run.pcName} /><DetailPair label="Modo" value={run.mode} /><DetailPair label="Início" value={formatTime(run.startedAt)} /><DetailPair label="Versão" value={run.version} /><DetailPair label="Duração" value={duration} /><JsonBlock value={sections[0]} /></ReportSection>
          <ReportSection index={1} title={runSections[1]}><JsonBlock value={sections[1]} /></ReportSection>
          <ReportSection index={2} title={runSections[2]}><ScorePair label="Saúde antes" value={run.healthBefore} /><JsonBlock value={sections[2]} /></ReportSection>
          <ReportSection index={3} title={runSections[3]}><JsonBlock value={sections[3]} /></ReportSection>
          <ReportSection index={4} title={runSections[4]}><JsonBlock value={sections[4]} /></ReportSection>
          <ReportSection index={5} title={runSections[5]}><p className="section-note">{run.applied} ajuste(s) aplicado(s) e conferido(s); {run.failed} falha(s).</p><JsonBlock value={sections[5]} /></ReportSection>
          <ReportSection index={6} title={runSections[6]}><JsonBlock value={sections[6]} /></ReportSection>
          <ReportSection index={7} title={runSections[7]}><ScorePair label="Saúde depois" value={run.healthAfter} /><JsonBlock value={sections[7]} /></ReportSection>
          <ReportSection index={8} title={runSections[8]}><DetailPair label="GN-01" value={run.gainIndex === null ? 'Sem medição A/B' : `${run.gainIndex > 0 ? '+' : ''}${run.gainIndex.toFixed(1)}%`} /><JsonBlock value={sections[8]} /></ReportSection>
          <ReportSection index={9} title={runSections[9]}>{run.failed > 0 ? <div className="failure-inline"><TriangleAlert size={15} aria-hidden="true" /> {run.failed} falha(s) nesta execução</div> : null}<JsonBlock value={sections[9]} /></ReportSection>
          <ReportSection index={10} title={runSections[10]}><JsonBlock value={sections[10]} /></ReportSection>
          <ReportSection index={11} title={runSections[11]}><JsonBlock value={sections[11]} /></ReportSection>
        </div>

        <aside className="raw-report-card">
          <Card>
            <CardHeader className="section-card-heading"><div><span className="panel-eyebrow">EVIDÊNCIA REDIGIDA</span><CardTitle>JSON recebido</CardTitle></div><Badge variant="outline">Redigido</Badge></CardHeader>
            <CardContent><p className="panel-description">Conteúdo do relatório armazenado pelo servidor, com valores pessoais redigidos antes da gravação.</p><pre className="json-preview" aria-label="JSON redigido recebido">{JSON.stringify(query.data.report, null, 2)}</pre><Button variant="outline" className="copy-button" onClick={copyReport}><Clipboard size={15} aria-hidden="true" /> Copiar JSON</Button><p className="sr-only" aria-live="polite">{copyStatus}</p></CardContent>
          </Card>
        </aside>
      </div>
    </div>
  )
}

function ReportSection({ index, title, children }: { index: number; title: string; children: ReactNode }) {
  return <section className="report-section" id={`section-${index + 1}`} aria-labelledby={`section-title-${index + 1}`}><div className="report-section-heading"><span>{String(index + 1).padStart(2, '0')}</span><h2 id={`section-title-${index + 1}`}>{title}</h2></div><div className="report-section-body">{children}</div></section>
}

function DetailPair({ label, value }: { label: string; value: string }) {
  return <div className="detail-pair"><span>{label}</span><strong>{value}</strong></div>
}

function ScorePair({ label, value }: { label: string; value: number }) {
  return <div className="score-pair"><span>{label}</span><strong className="tabular">{value || '—'}<small>{value ? '/100' : ''}</small></strong><span className="health-track"><i style={{ width: `${Math.max(0, Math.min(100, value))}%` }} /></span></div>
}

function JsonBlock({ value }: { value: unknown }) {
  if (value === null || value === undefined) return <p className="section-note">Nenhum dado registrado nesta seção.</p>
  if (Array.isArray(value) && value.length === 0) return <p className="section-note">Nenhum item registrado nesta seção.</p>
  return <pre className="detail-json">{JSON.stringify(value, null, 2)}</pre>
}

function asRecord(value: unknown): JsonRecord {
  return typeof value === 'object' && value !== null && !Array.isArray(value) ? value as JsonRecord : {}
}

function valueText(value: unknown): string {
  return typeof value === 'string' || typeof value === 'number' ? String(value) : ''
}
