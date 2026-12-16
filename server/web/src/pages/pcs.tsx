import { createColumnHelper } from '@tanstack/react-table'
import type { ColumnDef } from '@tanstack/react-table'
import { useDeferredValue, useState, type ReactNode } from 'react'
import { Link, useRouterState } from '@tanstack/react-router'
import { ArrowRight, Ban, CheckCircle2, Monitor } from 'lucide-react'
import { Badge } from '@/components/ui/badge'
import { DataTable } from '@/components/data-table'
import { PageHeading } from '@/components/page-heading'
import { HealthTrack } from '@/components/health-track'
import type { DemoPc } from '@/data/demo'
import type { DataTableFeatures } from '@/components/table-features'
import { formatDateTime } from '@/lib/format'
import { useDashboardInstallations, toDisplayInstallation } from '@/api/dashboard'
import { QueryState } from '@/components/query-state'

const column = createColumnHelper<DataTableFeatures, DemoPc>()
const columns: ColumnDef<DataTableFeatures, DemoPc>[] = column.columns([
  column.accessor('name', { header: 'PC', meta: { label: 'PC' }, cell: ({ row, getValue }) => <PcRecordLink pcId={row.original.id}>{getValue()}</PcRecordLink> }),
  column.accessor((row) => `${row.cpu} ${row.gpu}`, { id: 'hardware', header: 'Hardware', meta: { label: 'Hardware' }, cell: ({ row }) => <span>{row.original.cpu}<small className="table-subline">{row.original.gpu}</small></span> }),
  column.accessor('windows', { header: 'Windows', meta: { label: 'Windows' } }),
  column.accessor('lastRunAt', { header: 'Última execução', meta: { label: 'Última execução' }, cell: (info) => <span className="mono">{formatDateTime(info.getValue())}</span> }),
  column.accessor('runCount', { header: 'Execuções', meta: { label: 'Execuções' }, cell: (info) => <span className="tabular">{info.getValue()}</span> }),
  column.accessor('health', { header: 'Saúde atual', meta: { label: 'Saúde atual' }, cell: (info) => <span className="health-value"><HealthTrack value={info.getValue()} />{info.getValue()}</span> }),
  column.accessor('revoked', { header: 'Instalação', meta: { label: 'Instalação' }, cell: (info) => info.getValue() ? <Badge variant="destructive"><Ban size={12} aria-hidden="true" /> Revogada</Badge> : <span className="success-inline"><CheckCircle2 size={14} aria-hidden="true" /> Ativa</span> }),
])

export function PcsPage() {
  const filters = useRouterState({ select: (state) => state.location.search })
  const [queryText, setQueryText] = useState('')
  const searchText = useDeferredValue(queryText)
  const query = useDashboardInstallations(filters, searchText)
  const pcs = query.data?.pages.flatMap((page) => page.items.map(toDisplayInstallation)) ?? []
  const totalCount = Number(query.data?.pages[0]?.totalCount ?? 0)
  if (query.isLoading || query.isError) {
    return <QueryState loading={query.isLoading} error={query.isError} onRetry={() => { void query.refetch() }} />
  }
  return (
    <div className="page-stack">
      <PageHeading eyebrow="INSTALAÇÕES DE TESTE" title="PCs" description="Hardware e atividade dos PCs associados aos relatórios recebidos." />
      <div className="pc-summary-strip"><div><Monitor size={17} aria-hidden="true" /><strong>{totalCount.toLocaleString('pt-BR')} PCs</strong><span>com atividade no período</span></div><Badge variant="secondary">{pcs.filter((pc) => pc.revoked).length} revogados nesta página</Badge></div>
      <DataTable
        data={pcs}
        columns={columns}
        csvFileName="novais-pcs.csv"
        searchLabel="Buscar por PC, CPU, GPU ou Windows"
        emptyText="Nenhum PC corresponde a estes filtros. Ajuste o período ou remova um filtro."
        totalCount={totalCount}
        hasMore={query.hasNextPage}
        isLoadingMore={query.isFetchingNextPage}
        onLoadMore={() => { void query.fetchNextPage() }}
        onSearchChange={setQueryText}
        csvColumns={[
          { label: 'PC', value: (pc) => pc.name }, { label: 'CPU', value: (pc) => pc.cpu },
          { label: 'GPU', value: (pc) => pc.gpu }, { label: 'Windows', value: (pc) => pc.windows },
          { label: 'Última execução', value: (pc) => pc.lastRunAt }, { label: 'Execuções', value: (pc) => pc.runCount },
          { label: 'Saúde', value: (pc) => pc.health }, { label: 'Instalação revogada', value: (pc) => pc.revoked ? 'Sim' : 'Não' },
        ]}
      />
    </div>
  )
}

function PcRecordLink({ pcId, children }: { pcId: string; children: ReactNode }) {
  const search = useRouterState({ select: (state) => state.location.search })
  return <Link className="table-primary-link" to="/pcs/$pcId" params={{ pcId }} search={() => ({ ...search })}>{children} <ArrowRight size={13} aria-hidden="true" /></Link>
}
