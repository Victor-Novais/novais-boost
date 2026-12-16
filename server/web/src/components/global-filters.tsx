import { useRouter, useRouterState } from '@tanstack/react-router'
import type { DashboardSearch } from '@/router'
import { Label } from '@/components/ui/label'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'
import { useDashboardFilterOptions } from '@/api/dashboard'

const periodOptions = [
    ['7d', 'Últimos 7 dias'], ['30d', 'Últimos 30 dias'], ['90d', 'Últimos 90 dias'], ['custom', 'Período personalizado'],
] as const
const modeOptions = [['all', 'Todos os modos'], ['simulation', 'Simulação'], ['apply', 'Aplicação']] as const
type FilterKey = 'period' | 'version' | 'hw' | 'windows' | 'mode'
type FilterOption = readonly [string, string]

export function GlobalFilters() {
  const router = useRouter()
  const location = useRouterState({ select: (state) => state.location })
  const search = location.search as DashboardSearch
  const optionsQuery = useDashboardFilterOptions()
  const versionOptions: ReadonlyArray<FilterOption> = [['all', 'Todas as versões'], ...(optionsQuery.data?.versions.map((value) => [value, value] as const) ?? [])]
  const hardwareOptions: ReadonlyArray<FilterOption> = [['all', 'Todo hardware'], ...(optionsQuery.data?.hardware.map((value) => [value, value.split('/').map((vendor) => vendor.toUpperCase()).join(' · ')] as const) ?? [])]
  const windowsOptions: ReadonlyArray<FilterOption> = [['all', 'Todas as versões do Windows'], ...(optionsQuery.data?.windows.map((value) => [value, value] as const) ?? [])]
  const filterOptions = {
    period: periodOptions,
    version: versionOptions,
    hw: hardwareOptions,
    windows: windowsOptions,
    mode: modeOptions,
  }

  function updateFilter(key: FilterKey, value: string) {
    const next = {
      ...search,
      [key]: value === 'all' ? undefined : value,
      ...(key === 'period' && value !== 'custom' ? { from: undefined, to: undefined } : {}),
    }
    const params = new URLSearchParams()
    for (const [name, filterValue] of Object.entries(next)) {
      if (typeof filterValue === 'string' && filterValue.length > 0) params.set(name, filterValue)
    }
    const query = params.toString()
    router.history.push(`${location.pathname}${query ? `?${query}` : ''}`)
  }

  function updateDate(key: 'from' | 'to', value: string) {
    const next = { ...search, [key]: value || undefined }
    const params = new URLSearchParams()
    for (const [name, filterValue] of Object.entries(next)) {
      if (typeof filterValue === 'string' && filterValue.length > 0) params.set(name, filterValue)
    }
    const query = params.toString()
    router.history.push(`${location.pathname}${query ? `?${query}` : ''}`)
  }

  return (
    <form className="filters" aria-label="Filtros globais" onSubmit={(event) => event.preventDefault()}>
      <FilterSelect label="Período" value={search.period ?? '7d'} options={filterOptions.period} onChange={(value) => updateFilter('period', value)} />
      <FilterSelect label="Versão" value={search.version ?? 'all'} options={filterOptions.version} onChange={(value) => updateFilter('version', value)} />
      <FilterSelect label="Hardware" value={search.hw ?? 'all'} options={filterOptions.hw} onChange={(value) => updateFilter('hw', value)} />
      <FilterSelect label="Windows" value={search.windows ?? 'all'} options={filterOptions.windows} onChange={(value) => updateFilter('windows', value)} />
      <FilterSelect label="Modo" value={search.mode ?? 'all'} options={filterOptions.mode} onChange={(value) => updateFilter('mode', value)} />
      {optionsQuery.isError && <button className="filter-error" type="button" role="alert" onClick={() => { void optionsQuery.refetch() }}>Não foi possível carregar as opções dos filtros · tentar novamente</button>}
      {search.period === 'custom' && <>
        <label className="filter-control"><span className="filter-label">De</span><input aria-label="Data inicial" className="filter-date" type="date" name="from" autoComplete="off" value={search.from ?? ''} onChange={(event) => updateDate('from', event.target.value)} /></label>
        <label className="filter-control"><span className="filter-label">Até</span><input aria-label="Data final" className="filter-date" type="date" name="to" autoComplete="off" value={search.to ?? ''} onChange={(event) => updateDate('to', event.target.value)} /></label>
      </>}
    </form>
  )
}

function FilterSelect({
  label,
  value,
  options,
  onChange,
}: {
  label: string
  value: string
  options: ReadonlyArray<readonly [string, string]>
  onChange: (value: string) => void
}) {
  return (
    <div className="filter-control">
      <Label className="filter-label">{label}</Label>
      <Select value={value} onValueChange={(next) => { if (next) onChange(next) }}>
        <SelectTrigger aria-label={label} className="filter-trigger">
          <SelectValue />
        </SelectTrigger>
        <SelectContent align="start">
          {options.map(([option, text]) => <SelectItem key={option} value={option}>{text}</SelectItem>)}
        </SelectContent>
      </Select>
    </div>
  )
}
