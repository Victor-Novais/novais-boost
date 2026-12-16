import { useState } from 'react'
import { flexRender, useTable } from '@tanstack/react-table'
import type { ColumnDef } from '@tanstack/react-table'
import { ArrowDownWideNarrow, ArrowUpDown, Download, Search } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { dataTableFeatures } from '@/components/table-features'
import type { DataTableFeatures } from '@/components/table-features'
import { LoaderCircle } from 'lucide-react'

export type CsvColumn<TData> = { label: string; value: (row: TData) => string | number | null }

export function DataTable<TData extends Record<string, unknown>>({
  data,
  columns,
  csvColumns,
  csvFileName,
  searchLabel,
  emptyText,
  totalCount,
  hasMore = false,
  isLoadingMore = false,
  onLoadMore,
  onSearchChange,
}: {
  data: TData[]
  columns: ColumnDef<DataTableFeatures, TData>[]
  csvColumns: CsvColumn<TData>[]
  csvFileName: string
  searchLabel: string
  emptyText: string
  totalCount?: number
  hasMore?: boolean
  isLoadingMore?: boolean
  onLoadMore?: () => void
  onSearchChange?: (value: string) => void
}) {
  const [search, setSearch] = useState('')
  const table = useTable({
    features: dataTableFeatures,
    columns,
    data,
    globalFilterFn: 'includesString',
    initialState: { globalFilter: '', pagination: { pageIndex: 0, pageSize: 6 } },
  })

  function exportCsv() {
    const quote = (value: string | number | null) => `"${String(value ?? '').replaceAll('"', '""')}"`
    const rows = [
      csvColumns.map((column) => quote(column.label)).join(','),
      ...table.getFilteredRowModel().rows.map(({ original }) => csvColumns.map((column) => quote(column.value(original))).join(',')),
    ]
    const blob = new Blob([`\uFEFF${rows.join('\r\n')}`], { type: 'text/csv;charset=utf-8' })
    const url = URL.createObjectURL(blob)
    const anchor = document.createElement('a')
    anchor.href = url
    anchor.download = csvFileName
    anchor.click()
    URL.revokeObjectURL(url)
  }

  function updateSearch(value: string) {
    setSearch(value)
    onSearchChange?.(value)
    table.setGlobalFilter(value)
    table.setPageIndex(0)
  }

  const filteredCount = table.getFilteredRowModel().rows.length
  const pageCount = Math.max(1, table.getPageCount())
  const currentPage = table.state.pagination.pageIndex + 1

  return (
    <section className="data-table-panel" aria-label={searchLabel}>
      <div className="table-tools">
        <label className="table-search">
          <Search size={16} aria-hidden="true" />
          <span className="sr-only">{searchLabel}</span>
          <Input name="q" autoComplete="off" value={search} onChange={(event) => updateSearch(event.target.value)} placeholder={`${searchLabel}…`} />
        </label>
        <div className="table-export"><span className="export-note">{data.length.toLocaleString('pt-BR')} carregados</span><Button variant="outline" size="sm" onClick={exportCsv} aria-label={`Exportar CSV dos ${data.length.toLocaleString('pt-BR')} resultados carregados`}><Download size={15} aria-hidden="true" /> Exportar CSV</Button></div>
      </div>
      <div className="data-table-viewport">
        <Table className="data-table">
          <TableHeader>
            {table.getHeaderGroups().map((group) => (
              <TableRow key={group.id}>
                {group.headers.map((header) => (
                  <TableHead key={header.id} colSpan={header.colSpan}>
                    {header.isPlaceholder ? null : header.column.getCanSort() ? (
                      <button className="sort-trigger" type="button" onClick={header.column.getToggleSortingHandler()}>
                        {flexRender(header.column.columnDef.header, header.getContext())}
                        {header.column.getIsSorted() === 'asc' ? <ArrowDownWideNarrow size={14} aria-label="ordem crescente" /> : <ArrowUpDown size={13} aria-hidden="true" />}
                      </button>
                    ) : flexRender(header.column.columnDef.header, header.getContext())}
                  </TableHead>
                ))}
              </TableRow>
            ))}
          </TableHeader>
          <TableBody>
            {table.getRowModel().rows.length > 0 ? table.getRowModel().rows.map((row) => (
              <TableRow key={row.id}>
                {row.getAllCells().map((cell) => (
                  <TableCell key={cell.id} data-label={cell.column.columnDef.meta?.label ?? ''}>
                    {flexRender(cell.column.columnDef.cell, cell.getContext())}
                  </TableCell>
                ))}
              </TableRow>
            )) : (
              <TableRow><TableCell colSpan={columns.length} className="table-empty">{emptyText}</TableCell></TableRow>
            )}
          </TableBody>
        </Table>
      </div>
      <div className="table-pagination">
        <span>{(totalCount ?? filteredCount).toLocaleString('pt-BR')} registros</span>
        <div>
          <Button variant="outline" size="sm" onClick={() => table.previousPage()} disabled={!table.getCanPreviousPage()}>Anterior</Button>
          <span>Página {currentPage} de {pageCount} carregadas</span>
          <Button variant="outline" size="sm" onClick={() => table.nextPage()} disabled={!table.getCanNextPage()}>Próxima</Button>
        </div>
      </div>
      {hasMore && <div className="table-load-more"><Button variant="outline" size="sm" onClick={onLoadMore} disabled={isLoadingMore}>{isLoadingMore && <LoaderCircle className="spin-icon" size={15} aria-hidden="true" />}{isLoadingMore ? 'Carregando…' : 'Carregar mais resultados'}</Button></div>}
    </section>
  )
}
