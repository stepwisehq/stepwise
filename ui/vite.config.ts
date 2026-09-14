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
        https: {
          cert: '../stepwise.local.crt',
          key: '../stepwise.local.key'
        },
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
