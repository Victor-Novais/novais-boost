import type { ReactNode } from 'react'
import { Button } from '@/components/ui/button'

export function QueryState({
  loading,
  error,
  onRetry,
  children,
}: {
  loading: boolean
  error: boolean
  onRetry: () => void
  children?: ReactNode
}) {
  if (loading) return <p className="query-state" role="status">Carregando dados do servidor…</p>
  if (error) return <div className="query-error" role="alert"><p>Não foi possível carregar os dados do servidor.</p><Button variant="outline" size="sm" onClick={onRetry}>Tentar novamente</Button></div>
  return children ?? null
}
