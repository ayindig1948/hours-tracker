import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// In development, calls to /api go to the C# API on port 5080.
// For a separate API host (e.g. Cloudflare Pages + API elsewhere), set VITE_API_URL at build time.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5080',
    },
  },
})
