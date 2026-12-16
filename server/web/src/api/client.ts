import createClient from 'openapi-fetch'
import type { paths } from './generated'

export const api = createClient<paths>({ baseUrl: '', credentials: 'include' })

api.use({
  onRequest({ request }) {
    if (!['GET', 'HEAD', 'OPTIONS'].includes(request.method.toUpperCase()) && typeof window !== 'undefined') {
      const csrfToken = window.sessionStorage.getItem('novais-csrf')
      if (csrfToken) {
        const headers = new Headers(request.headers)
        headers.set('X-CSRF-Token', csrfToken)
        return new Request(request, { headers })
      }
    }
    return request
  },
})

export type ApiError = { title?: string; detail?: string; status?: number }
