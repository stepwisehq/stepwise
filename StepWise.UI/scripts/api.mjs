import { readFile, writeFile, readdir, mkdtemp, rm } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { join, relative, resolve } from 'node:path'
import { spawnSync } from 'node:child_process'
import { apiVersion, generatedDirectory } from './api-config.mjs'

const ui = resolve(import.meta.dirname, '..')
const mode = process.argv[2]
const generate = (output) => {
  const result = spawnSync('pnpm', ['exec', 'openapi-ts'], {
    cwd: ui, stdio: 'inherit', env: { ...process.env, ...(output && { STEPWISE_API_OUTPUT: output }) },
  })
  if (result.status !== 0) throw new Error('API generation failed')
}
const tree = async (directory) => {
  const files = await readdir(directory, { recursive: true, withFileTypes: true })
  return new Map(await Promise.all(files.filter(file => file.isFile()).map(async file => {
    const path = join(file.parentPath, file.name)
    return [relative(directory, path), await readFile(path, 'utf8')]
  })))
}
if (mode === 'capture') {
  const origin = process.argv[3]
  if (!origin || new URL(origin).origin !== origin.replace(/\/$/, '')) {
    throw new Error('Usage: pnpm api:capture <server-origin>')
  }
  const response = await fetch(new URL(`/swagger/${apiVersion}/swagger.json`, origin))
  if (!response.ok) throw new Error(`OpenAPI capture failed: ${response.status}`)
  const document = await response.json()
  if (document.info?.version !== apiVersion || !Object.keys(document.paths ?? {}).length) {
    throw new Error(`Expected the real version ${apiVersion} OpenAPI document`)
  }
  // Sorting object keys stabilizes captures without changing schema or array semantics.
  const sorted = (value) => Array.isArray(value) ? value.map(sorted)
    : value && typeof value === 'object'
      ? Object.fromEntries(Object.keys(value).sort().map(key => [key, sorted(value[key])])) : value
  await writeFile(join(ui, 'openapi.json'), JSON.stringify(sorted(document), null, 2) + '\n')
} else if (mode === 'generate') {
  generate()
} else if (mode === 'check') {
  const temporary = await mkdtemp(join(tmpdir(), 'stepwise-api-'))
  try {
    generate(temporary)
    const actual = await tree(join(ui, generatedDirectory))
    const expected = await tree(temporary)
    const differences = [...new Set([...actual.keys(), ...expected.keys()])]
      .filter(path => actual.get(path) !== expected.get(path))
    if (differences.length) throw new Error(`Generated API drift:\n${differences.join('\n')}`)
    console.log(`API output matches (${actual.size} files).`)
  } finally {
    await rm(temporary, { recursive: true, force: true })
  }
} else {
  throw new Error(`Unknown API command: ${mode}`)
}
