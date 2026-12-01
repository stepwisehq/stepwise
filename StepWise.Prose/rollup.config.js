import { nodeResolve } from '@rollup/plugin-node-resolve';

export default {
    input: 'build/index.js',
    output: {
      file: 'dist/bundle.js',
      format: 'umd',
      name: 'prose',
      sourcemap: 'inline'
    },
    plugins: [nodeResolve()]
}