import { useEffect, useRef, useState, type FormEvent } from 'react'
import { useNavigate } from '@tanstack/react-router'
import { ArrowLeft, ArrowRight, LockKeyhole, ShieldCheck } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'

type ChallengeResponse = { challengeToken?: string; error?: string; detail?: string }

export function LoginPage() {
  const navigate = useNavigate()
  const [step, setStep] = useState<'password' | 'totp'>('password')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [code, setCode] = useState('')
  const [challengeToken, setChallengeToken] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const errorRef = useRef<HTMLParagraphElement>(null)

  useEffect(() => {
    errorRef.current?.focus()
  }, [error])

  async function submitPassword(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    setBusy(true)
    try {
      const response = await fetch('/api/auth/login', {
        method: 'POST',
        credentials: 'include',
        headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
        body: JSON.stringify({ email: email.trim(), password }),
      })
      const payload = await response.json() as ChallengeResponse
      if (!response.ok || !payload.challengeToken) {
        setError(loginError(response.status, payload))
        return
      }
      setChallengeToken(payload.challengeToken)
      setStep('totp')
    } catch {
      setError('Não foi possível conectar ao servidor. Tente novamente quando a sessão de beta estiver ativa.')
    } finally {
      setBusy(false)
    }
  }

  async function submitTotp(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    setBusy(true)
    try {
      const response = await fetch('/api/auth/totp', {
        method: 'POST',
        credentials: 'include',
        headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
        body: JSON.stringify({ challengeToken, code: code.replace(/\s/g, '') }),
      })
      const payload = await response.json() as { csrfToken?: string; detail?: string }
      if (!response.ok || !payload.csrfToken) {
        setError(loginError(response.status, payload))
        return
      }
      sessionStorage.setItem('novais-csrf', payload.csrfToken)
      await navigate({ to: '/' })
    } catch {
      setError('Não foi possível validar o código. Tente novamente quando a sessão de beta estiver ativa.')
    } finally {
      setBusy(false)
    }
  }

  function returnToPassword() {
    setStep('password')
    setCode('')
    setError('')
  }

  return (
    <main className="login-page">
      <section className="login-intro">
        <div className="login-brand" translate="no"><span>NOVAIS</span><b>boost</b></div>
        <div className="login-message"><span className="login-kicker">OPERAÇÃO BETA</span><h1>Relatórios em contexto.</h1><p>Execuções, PCs e recebimentos organizados para acompanhar a qualidade do beta.</p></div>
        <div className="login-trust"><ShieldCheck size={17} aria-hidden="true" /><span>Acesso administrativo com senha e autenticação em duas etapas.</span></div>
        <span className="login-decoration" aria-hidden="true">N</span>
      </section>

      <section className="login-panel" aria-labelledby="login-title">
        <div className="login-form-wrap">
          <div className="login-lock"><LockKeyhole size={18} aria-hidden="true" /></div>
          <p className="eyebrow">PAINEL PRIVADO</p>
          <h2 id="login-title" aria-live="polite">{step === 'password' ? 'Entrar' : 'Confirmar identidade'}</h2>
          <p className="login-help">{step === 'password' ? 'Use as credenciais de administrador para continuar.' : `Informe o código atual do aplicativo autenticador de ${email}.`}</p>

          {step === 'password' ? (
            <form className="login-form" onSubmit={submitPassword}>
              <div className="form-field"><Label htmlFor="email">E-mail</Label><Input id="email" name="email" type="email" autoComplete="username" spellCheck={false} aria-invalid={Boolean(error)} aria-describedby={error ? 'login-error' : undefined} required value={email} onChange={(event) => setEmail(event.target.value)} /></div>
              <div className="form-field"><Label htmlFor="password">Senha</Label><Input id="password" name="password" type="password" autoComplete="current-password" aria-invalid={Boolean(error)} aria-describedby={error ? 'login-error' : undefined} required value={password} onChange={(event) => setPassword(event.target.value)} /></div>
              {error && <p id="login-error" ref={errorRef} className="form-error" role="alert" tabIndex={-1}>{error}</p>}
              <Button className="login-submit" type="submit" disabled={busy}>{busy ? 'Verificando…' : 'Verificar senha'} <ArrowRight size={16} aria-hidden="true" /></Button>
            </form>
          ) : (
            <form className="login-form" onSubmit={submitTotp}>
              <div className="form-field"><Label htmlFor="totp">Código de 6 dígitos</Label><Input id="totp" name="totp" type="text" inputMode="numeric" autoComplete="one-time-code" spellCheck={false} aria-invalid={Boolean(error)} aria-describedby={error ? 'login-error' : undefined} pattern="[0-9]{6}" maxLength={6} required value={code} onChange={(event) => setCode(event.target.value.replace(/\D/g, '').slice(0, 6))} /></div>
              <p className="totp-note">O código muda a cada 30 segundos e só pode ser usado uma vez.</p>
              {error && <p id="login-error" ref={errorRef} className="form-error" role="alert" tabIndex={-1}>{error}</p>}
              <Button className="login-submit" type="submit" disabled={busy}>{busy ? 'Validando…' : 'Confirmar código'} <ArrowRight size={16} aria-hidden="true" /></Button>
              <Button className="back-to-password" type="button" variant="ghost" onClick={returnToPassword}><ArrowLeft size={15} aria-hidden="true" /> Voltar para a senha</Button>
            </form>
          )}
          <p className="sr-only" role="status" aria-live="polite">{busy ? (step === 'password' ? 'Verificando senha…' : 'Validando código…') : ''}</p>
          <p className="login-footer">Acesso protegido · NOVAIS boost</p>
        </div>
      </section>
    </main>
  )
}

function loginError(status: number, payload: ChallengeResponse) {
  if (status === 423) return 'Conta temporariamente bloqueada após várias tentativas. Tente novamente em 15 minutos.'
  if (status === 429) return 'Muitas tentativas. Aguarde alguns minutos antes de tentar novamente.'
  if (status === 401 || status === 400) return 'Credenciais ou código inválido. Confira os dados e tente novamente.'
  return payload.detail || 'Não foi possível validar o acesso. Tente novamente.'
}
