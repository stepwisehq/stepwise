import { FSWatcher, Plugin, defineConfig } from 'vite'
import react from '@vitejs/plugin-react-swc'
import { visualizer } from "rollup-plugin-visualizer"

// https://vitejs.dev/config/
export default defineConfig(({mode}) => {
  if (mode == 'test') return {
    plugins: [react({ tsDecorators: true, plugins: [["@swc/plugin-styled-components", {}]] }), visualizer()],
    build: {
      target: 'esnext',
      manifest: true,
      sourcemap: true
    },
    resolve: {
      alias: [{ find: '@', replacement: '/src' }],
    },
    test: {
      pool: 'forks'
    }
  }
  else return  {
    plugins: [react({ tsDecorators: true, plugins: [["@swc/plugin-styled-components", {}]] }), visualizer()],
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
      https: {
        cert: '../stepwise.local.crt',
        key: '../stepwise.local.key'
      },
      proxy: {
        '/_framework': {
          target: 'https://localhost:5000',
          xfwd: true,
        },
        '/admin': {
          target: 'https://localhost:5000',
          ws: true,
          xfwd: true,
        },
        '/api': {
          target: 'https://localhost:5000',
          xfwd: true,
        },
        '/f/': {
          target: 'https://localhost:5000',
          xfwd: true,
        },
        '/hub': {
          target: 'https://localhost:5000',
          ws: true,
          xfwd: true,
        }
      }
    }
  }
})
