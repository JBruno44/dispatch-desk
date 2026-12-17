import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // During development, send any request starting with /api to the C# server.
    // This way the React code can just call fetch('/api/products').
    proxy: {
      '/api': 'http://localhost:5078',
    },
  },
})
