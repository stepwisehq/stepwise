import { defineConfig } from 'vitest/config'
import react from '@vitejs/plugin-react-swc'
import tailwindcss from '@tailwindcss/vite'
import { visualizer } from "rollup-plugin-visualizer"

export default defineConfig(({mode}) => ({
  plugins: [tailwindcss(), react({
    tsDecorators: true,
    useAtYourOwnRisk_mutateSwcOptions(options) {
      // MobX accessors use standard decorators, not TypeScript's legacy decorators.
      options.jsc!.transform!.decoratorVersion = '2022-03'
    },
  }), visualizer()],
  build: {
    target: 'esnext',
    manifest: 'manifest.json',
    sourcemap: true
  },
  resolve: {
    alias: [{ find: '@', replacement: '/src' }],
  },
  test: {
    pool: 'forks'
  },
  server: mode === 'test' ? undefined : {
    port: 5001,
    headers: {
      'Content-Security-Policy': "frame-ancestors 'none'; base-uri 'none'",
      'Referrer-Policy': 'no-referrer',
      'Cache-Control': 'no-store',
    },
    proxy: createServerProxy(),
  }
}))


export function createServerProxy() {
  const serverUrl = process.env.services__server__https__0 ?? 'https://localhost:5000'
  const serverProxy = {
    target: serverUrl,
    xfwd: true,
    // Aspire terminates this internal development hop with an ephemeral certificate.
    secure: false,
  }

  return {
    '/_framework': {...serverProxy},
    '/admin': {
      ...serverProxy,
      ws: true,
    },
    '/api': {...serverProxy},
    '/connect/': {...serverProxy},
    '/mcp': {...serverProxy},
    '/.well-known/': {...serverProxy},
    '/f/': {...serverProxy},
    '/hub': {
      ...serverProxy,
      ws: true,
    }
  }
}
