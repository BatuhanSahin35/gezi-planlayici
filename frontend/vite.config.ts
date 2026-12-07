import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    proxy: {
      // Forwards /api/* to the ASP.NET Core backend during `npm run dev`,
      // so the frontend can call same-origin paths and avoid CORS entirely in dev.
      '/api': {
        target: 'http://localhost:5094',
        changeOrigin: true,
      },
    },
  },
})
