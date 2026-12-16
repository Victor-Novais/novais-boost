import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { QueryClientProvider } from '@tanstack/react-query'
import { RouterProvider } from '@tanstack/react-router'
import { router } from './router'
import { queryClient } from './api/query-client'
import './index.css'
import './dashboard.css'

const storedTheme = localStorage.getItem('novais-theme')
document.documentElement.classList.toggle('dark', storedTheme === 'dark')
document.querySelector('meta[name="theme-color"]')?.setAttribute('content', storedTheme === 'dark' ? '#17121f' : '#f8f6fa')

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>
  </StrictMode>,
)
