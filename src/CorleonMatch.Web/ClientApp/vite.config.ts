import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { defineConfig } from 'vite'
import { fileURLToPath, URL } from 'node:url'
import { createHash } from 'node:crypto'
import { readFileSync } from 'node:fs'

const apiTarget = process.env.API_BASE_URL ?? 'http://localhost:5072'
// Vite fingerprints plugin names for its immutable dependency URLs. Include
// our installed parser patch, whose changes do not alter package-lock.json.
const gdrPatchHash = createHash('sha256').update(readFileSync(new URL('./scripts/patch-gdr.mjs', import.meta.url))).digest('hex').slice(0, 12)

export default defineConfig({
  plugins: [react(), tailwindcss(), { name: `gdr-parser-patch-${gdrPatchHash}`, apply: 'serve' }],
  optimizeDeps: { exclude: ['@gdrjs/css', '@gdrjs/source1'] },
  worker: { format: 'es' },
  resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
  server: {
    host: '0.0.0.0',
    port: Number(process.env.PORT ?? 5173),
    strictPort: true,
    proxy: {
      '/api': { target: apiTarget, changeOrigin: true },
      '/hubs': { target: apiTarget, ws: true },
      '/openapi': { target: apiTarget, changeOrigin: true },
    },
  },
})
