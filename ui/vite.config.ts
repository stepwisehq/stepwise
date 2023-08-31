import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react-swc'
import { visualizer } from "rollup-plugin-visualizer";

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [react({ tsDecorators: true,plugins: [["@swc/plugin-styled-components", {}]] }), visualizer()],
  build: {
    target: 'esnext',
    manifest: true,
    sourcemap: true
  },
  resolve: {
    alias: [{ find: '@', replacement: '/src' }],
  },
  server: {
    port: 5001,
    host: "0.0.0.0",
    proxy: {
      '/api': {
        target: 'http://localhost:5000',
        xfwd: true,
      },
      '/f/': {
        target: 'http://localhost:5000',
        xfwd: true,
      },
      '/hub': {
        target: 'http://localhost:5000',
        ws: true,
        xfwd: true,
      }
    }
  }
})
