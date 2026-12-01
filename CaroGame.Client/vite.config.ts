import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

const API = 'http://localhost:5218'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // Forward API + SignalR calls to the ASP.NET Core backend (no CORS setup needed)
    proxy: {
      '/auth': API,
      '/me': API,
      '/games': API,
      '/gamehub': { target: API, ws: true },
    },
  },
})