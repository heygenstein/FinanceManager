import path from 'node:path'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: { '@': path.resolve(import.meta.dirname, './src') },
  },
  server: {
    port: 5173,
    // Geliştirme sırasında /api isteklerini ASP.NET Core API'ye yönlendir.
    proxy: { '/api': 'http://localhost:5104' },
  },
  build: {
    // Derlenen uygulama doğrudan API'nin wwwroot klasörüne yazılır; API onu tek adresten sunar.
    outDir: '../FinanceManager.Api/wwwroot',
    emptyOutDir: true,
  },
})
