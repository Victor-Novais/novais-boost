import { useState, type ReactNode } from 'react'
import { Link, useNavigate, useRouterState } from '@tanstack/react-router'
import { useQueryClient } from '@tanstack/react-query'
import { Activity, AlertTriangle, BarChart3, Bug, ChartNoAxesCombined, ChevronRight, CircleHelp, Computer, GitCompareArrows, LogOut, Menu, Moon, ScrollText, Settings2, SlidersHorizontal, Sun, Waypoints } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { GlobalFilters } from '@/components/global-filters'
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle, SheetTrigger } from '@/components/ui/sheet'
import { api } from '@/api/client'

const navigation = [
  { to: '/', label: 'Visão geral', icon: BarChart3 },
  { to: '/execucoes', label: 'Execuções', icon: Activity },
  { to: '/pcs', label: 'PCs', icon: Computer },
  { to: '/ajustes', label: 'Ajustes', icon: SlidersHorizontal },
  { to: '/diagnostico', label: 'Diagnóstico', icon: AlertTriangle },
  { to: '/ganho', label: 'Ganho', icon: ChartNoAxesCombined },
  { to: '/erros', label: 'Erros', icon: Bug },
  { to: '/versoes', label: 'Versões', icon: GitCompareArrows },
  { to: '/auditoria', label: 'Auditoria', icon: ScrollText },
  { to: '/admin', label: 'Administração', icon: Settings2 },
] as const

export function DashboardShell({ children }: { children: ReactNode }) {
  const pathname = useRouterState({ select: (state) => state.location.pathname })
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [dark, setDark] = useState(() => document.documentElement.classList.contains('dark'))
  const [mobileOpen, setMobileOpen] = useState(false)
  const [logoutBusy, setLogoutBusy] = useState(false)
  const [logoutError, setLogoutError] = useState('')

  function toggleTheme() {
    const next = !dark
    setDark(next)
    document.documentElement.classList.toggle('dark', next)
    localStorage.setItem('novais-theme', next ? 'dark' : 'light')
    document.querySelector('meta[name="theme-color"]')?.setAttribute('content', next ? '#17121f' : '#f8f6fa')
  }

  async function logout() {
    setLogoutError('')
    setLogoutBusy(true)
    try {
      const result = await api.POST('/api/auth/logout')
      if (!result.response.ok) {
        setLogoutError('Não foi possível encerrar a sessão. Tente novamente.')
        return
      }
      sessionStorage.removeItem('novais-csrf')
      queryClient.clear()
      await navigate({ to: '/entrar' })
    } catch {
      setLogoutError('Não foi possível conectar ao servidor para encerrar a sessão.')
    } finally {
      setLogoutBusy(false)
    }
  }

  const pageTitle = pathname.startsWith('/execucoes') ? 'Execuções' : pathname.startsWith('/pcs') ? 'PCs'
    : pathname.startsWith('/ajustes') ? 'Ajustes' : pathname === '/diagnostico' ? 'Diagnóstico'
      : pathname === '/ganho' ? 'Ganho' : pathname === '/erros' ? 'Erros'
        : pathname === '/versoes' ? 'Versões' : pathname === '/auditoria' ? 'Auditoria'
          : pathname === '/admin' ? 'Administração' : 'Visão geral'

  return (
    <div className="app-shell">
      <a href="#main-content" className="skip-link">Pular para o conteúdo</a>
      <aside className="desktop-rail" aria-label="Navegação principal">
        <Brand />
        <Navigation currentPath={pathname} />
        <div className="rail-footer">
          <span className="rail-caption">AMBIENTE</span>
          <span className="environment-status"><i aria-hidden="true" /> Servidor de beta</span>
          <span className="rail-version">Painel · 0.1</span>
        </div>
      </aside>

      <div className="workspace">
        <header className="workspace-header">
          <div className="mobile-heading">
            <Sheet open={mobileOpen} onOpenChange={setMobileOpen}>
              <SheetTrigger render={<Button variant="ghost" size="icon" aria-label="Abrir navegação" />}>
                <Menu aria-hidden="true" />
              </SheetTrigger>
              <SheetContent side="left" className="mobile-rail">
                <SheetHeader>
                  <SheetTitle><Brand /></SheetTitle>
                  <SheetDescription>Navegação do painel de beta</SheetDescription>
                </SheetHeader>
                <Navigation currentPath={pathname} onNavigate={() => setMobileOpen(false)} />
              </SheetContent>
            </Sheet>
            <span className="mobile-page-title">{pageTitle}</span>
          </div>
          <div className="header-context">
            <div className="breadcrumb"><span>Servidor beta</span><ChevronRight size={14} aria-hidden="true" /><strong>{pageTitle}</strong></div>
            <div className="header-meta"><Waypoints size={15} aria-hidden="true" /><span>Relatórios com consentimento</span></div>
          </div>
          <div className="header-actions">
            <Button variant="ghost" size="icon" aria-label={dark ? 'Ativar tema claro' : 'Ativar tema escuro'} onClick={toggleTheme}>
              {dark ? <Sun aria-hidden="true" /> : <Moon aria-hidden="true" />}
            </Button>
            <div className="account-chip"><span className="account-mark">N</span><span>Administrador</span></div>
            <Button variant="ghost" size="sm" onClick={() => { void logout() }} disabled={logoutBusy} aria-label="Sair do painel"><LogOut aria-hidden="true" /><span className="logout-label">{logoutBusy ? 'Saindo…' : 'Sair'}</span></Button>
          </div>
        </header>

        {logoutError && <p className="logout-error" role="alert">{logoutError}</p>}

        <div className="filter-band"><GlobalFilters /></div>
        <main id="main-content" className="page-content" tabIndex={-1}>{children}</main>
        <footer className="workspace-footer">
          <span><i aria-hidden="true" /> Relatórios redigidos antes do armazenamento · sessão protegida</span>
          <a href="mailto:suporte@novais.invalid"><CircleHelp size={14} aria-hidden="true" /> Ajuda</a>
        </footer>
      </div>
    </div>
  )
}

function Brand() {
  return <div className="brand-lockup" aria-label="NOVAIS boost" translate="no"><span>NOVAIS</span><b>boost</b></div>
}

function Navigation({ currentPath, onNavigate }: { currentPath: string; onNavigate?: () => void }) {
  const search = useRouterState({ select: (state) => state.location.search })
  return (
    <nav className="primary-nav">
      <span className="rail-caption">OPERAÇÃO</span>
      {navigation.map(({ to, label, icon: Icon }) => {
        const active = to === '/' ? currentPath === '/' : currentPath === to || currentPath.startsWith(`${to}/`)
        return (
          <Link key={to} to={to} search={() => ({ ...search })} onClick={onNavigate} className={active ? 'nav-link active' : 'nav-link'} aria-current={active ? 'page' : undefined}>
            <Icon size={17} strokeWidth={1.8} aria-hidden="true" />
            <span>{label}</span>
            {active && <span className="active-marker" aria-hidden="true" />}
          </Link>
        )
      })}
    </nav>
  )
}
