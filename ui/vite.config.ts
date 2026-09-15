import { FSWatcher, Plugin, defineConfig } from 'vite'
import react from '@vitejs/plugin-react-swc'
import { visualizer } from "rollup-plugin-visualizer"
import { readFileSync } from 'node:fs'

// https://vitejs.dev/config/
export default defineConfig(({mode, command}) => {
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
  else {
    const serverUrl = process.env.services__server__https__0 ?? 'https://localhost:5000'
    const serverProxy = {
      target: serverUrl,
      xfwd: true,
      // Aspire terminates this internal development hop with an ephemeral certificate.
      secure: false,
    }

    return {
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
        https: command === 'serve' ? {
          cert: readFileSync(new URL('../stepwise.local.crt', import.meta.url)),
          key: readFileSync(new URL('../stepwise.local.key', import.meta.url))
        } : undefined,
        proxy: {
          '/_framework': {...serverProxy},
          '/admin': {
            ...serverProxy,
            ws: true,
          },
          '/api': {...serverProxy},
          '/f/': {...serverProxy},
          '/hub': {
            ...serverProxy,
            ws: true,
          }
        }
      }
    }
  }
})
