import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react-swc'
import { visualizer } from "rollup-plugin-visualizer";

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [react(), visualizer()],
  build: {
    target: 'esnext',
    manifest: true,
    sourcemap: 'inline'
  },
  resolve: {
    alias: [{ find: '@', replacement: '/src' }],
  },
  server: {
    port: 5001,
    proxy: {
      '/api': {
        target: 'http://localhost:5000'
      },
      '/hub': {
        target: 'http://localhost:5000',
        ws: true
      }
    }
  }
})
