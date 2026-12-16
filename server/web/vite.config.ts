import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import path from 'node:path'
import { defineConfig } from 'vitest/config'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: { alias: { '@': path.resolve(import.meta.dirname, './src') } },
  server: {
    proxy: {
      '/api': { target: process.env.VITE_API_PROXY_TARGET ?? 'http://127.0.0.1:8080', changeOrigin: true },
    },
  },
  test: {
    environment: 'jsdom',
    include: ['src/**/*.{test,spec}.{ts,tsx}'],
    setupFiles: ['./src/test/setup.ts'],
    coverage: {
      provider: 'v8',
      include: ['src/lib/filters.ts', 'src/lib/dashboard.ts', 'src/lib/format.ts'],
      reporter: ['text', 'lcov'],
      thresholds: { lines: 80, branches: 75, functions: 80, statements: 80 },
    },
  },
  build: {
    rolldownOptions: {
      output: {
        strictExecutionOrder: true,
        codeSplitting: {
          groups: [
            { name: 'react-vendor', test: /node_modules[\\/](react|react-dom|scheduler)[\\/]/, priority: 30 },
            { name: 'ui-vendor', test: /node_modules[\\/](@base-ui[\\/]|lucide-react[\\/]|class-variance-authority[\\/]|cn[\\/])/, priority: 20 },
            { name: 'tanstack-vendor', test: /node_modules[\\/]@tanstack[\\/]/, priority: 15 },
            { name: 'vendor', test: /node_modules[\\/]/, minSize: 20_000, maxSize: 350_000, priority: 1 },
          ],
        },
      },
    },
  },
})
