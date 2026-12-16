import { createColumnHelper } from '@tanstack/react-table'
import type { ColumnDef } from '@tanstack/react-table'
import { useDeferredValue, useState, type ReactNode } from 'react'
import { Link, useRouterState } from '@tanstack/react-router'
import { ArrowRight, Check, TriangleAlert } from 'lucide-react'
import { Badge } from '@/components/ui/badge'
import { DataTable } from '@/components/data-table'
import { PageHeading } from '@/components/page-heading'
import type { DemoRun } from '@/data/demo'
import type { DataTableFeatures } from '@/components/table-features'
import { formatDateTime, formatDelay } from '@/lib/format'
import { useDashboardRuns, toDisplayRun } from '@/api/dashboard'
import { QueryState } from '@/components/query-state'

const column = createColumnHelper<DataTableFeatures, DemoRun>()
const columns: ColumnDef<DataTableFeatures, DemoRun>[] = column.columns([
  column.accessor('pcName', { header: 'PC', meta: { label: 'PC' }, cell: ({ row, getValue }) => <RunRecordLink runId={row.original.id}>{getValue()}</RunRecordLink> }),
  column.accessor((row) => row.hardware, { id: 'hardware', header: 'Hardware', meta: { label: 'Hardware' }, cell: ({ row }) => <span>{row.original.cpu}<small className="table-subline">{row.original.gpu}</small></span> }),
  column.accessor('version', { header: 'Versão', meta: { label: 'Versão' }, cell: (info) => <span className="mono">{info.getValue()}</span> }),
  column.accessor('mode', { header: 'Modo', meta: { label: 'Modo' }, cell: (info) => <Badge variant={info.getValue() === 'Aplicação' ? 'secondary' : 'outline'}>{info.getValue()}</Badge> }),
  column.accessor('startedAt', { header: 'Iniciada', meta: { label: 'Iniciada' }, cell: (info) => <span className="mono">{formatDateTime(info.getValue())}</span> }),
  column.accessor((row) => Date.parse(row.receivedAt) - Date.parse(row.startedAt), { id: 'receivedAt', header: 'Recebimento', meta: { label: 'Recebimento' }, cell: ({ row }) => {
    const delayed = Date.parse(row.original.receivedAt) - Date.parse(row.original.startedAt) > 60_000
    return delayed ? <Badge className="delay-badge">Atraso · {formatDelay(row.original.startedAt, row.original.receivedAt)}</Badge> : <span className="success-inline"><Check size={14} aria-hidden="true" /> Em seguida</span>
  } }),
  column.accessor('failed', { header: 'Resultado', meta: { label: 'Resultado' }, cell: ({ row }) => row.original.failed > 0 ? <span className="failure-inline"><TriangleAlert size={14} aria-hidden="true" /> {row.original.failed} falha(s)</span> : <span className="success-inline"><Check size={14} aria-hidden="true" /> {row.original.applied} conferidos</span> }),
])

export function RunsPage() {
  const filters = useRouterState({ select: (state) => state.location.search })
  const [queryText, setQueryText] = useState('')
  const searchText = useDeferredValue(queryText)
  const query = useDashboardRuns(filters, searchText)
  const runs = query.data?.pages.flatMap((page) => page.items.map(toDisplayRun)) ?? []
  const totalCount = Number(query.data?.pages[0]?.totalCount ?? 0)
  if (query.isLoading || query.isError) {
    return <QueryState loading={query.isLoading} error={query.isError} onRetry={() => { void query.refetch() }} />
  }
  return (
    <div className="page-stack">
      <PageHeading eyebrow="RELATÓRIOS DO BETA" title="Execuções" description="Cada linha mostra onde a sessão começou e quando chegou ao servidor." />
      <div className="list-context"><div><strong>{totalCount.toLocaleString('pt-BR')} execuções</strong><span> no recorte atual</span></div><p>Busca, ordenação e exportação se aplicam ao resultado filtrado.</p></div>
      <DataTable
        data={runs}
        columns={columns}
        csvFileName="novais-execucoes.csv"
        searchLabel="Buscar por PC, CPU, GPU ou versão"
        emptyText="Nenhuma execução corresponde a estes filtros. Ajuste o período ou remova um filtro."
        totalCount={totalCount}
        hasMore={query.hasNextPage}
        isLoadingMore={query.isFetchingNextPage}
        onLoadMore={() => { void query.fetchNextPage() }}
        onSearchChange={setQueryText}
        csvColumns={[
          { label: 'PC', value: (run) => run.pcName }, { label: 'CPU', value: (run) => run.cpu },
          { label: 'GPU', value: (run) => run.gpu }, { label: 'Versão', value: (run) => run.version },
          { label: 'Modo', value: (run) => run.mode }, { label: 'Iniciada', value: (run) => run.startedAt },
          { label: 'Recebida', value: (run) => run.receivedAt }, { label: 'Falhas', value: (run) => run.failed },
        ]}
      />
    </div>
  )
}

function RunRecordLink({ runId, children }: { runId: string; children: ReactNode }) {
  const search = useRouterState({ select: (state) => state.location.search })
  return <Link className="table-primary-link" to="/execucoes/$runId" params={{ runId }} search={() => ({ ...search })}>{children} <ArrowRight size={13} aria-hidden="true" /></Link>
}
