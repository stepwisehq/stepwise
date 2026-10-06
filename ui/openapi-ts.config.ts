import { defineConfig } from '@hey-api/openapi-ts'
import { readFileSync } from 'node:fs'

import { apiVersion, generatedDirectory } from './scripts/api-config.mjs'

export function projectDocument(document: any) {
  const projected = structuredClone(document)
  const resolve = (parameter: any) => parameter.$ref
    ? parameter.$ref.slice(2).split('/').reduce((node: any, key: string) => node[key], projected)
    : parameter
  const keep = (parameter: any) => {
    const { name, in: location } = resolve(parameter)
    return !(location === 'path' && name === 'apiVersion')
      && !(location === 'header' && ['x-sw-org-id', 'content-length'].includes(name.toLowerCase()))
  }
  projected.paths = Object.fromEntries(Object.entries(projected.paths).map(([path, value]) => {
    const item = value as any
    if (item.parameters) item.parameters = item.parameters.filter(keep)
    for (const operation of Object.values(item) as any[]) {
      if (operation?.parameters) operation.parameters = operation.parameters.filter(keep)
      const content = operation?.requestBody?.content
      // The generator chooses the first media type; use the concrete JSON type rather than a wildcard.
      if (content?.['application/json']) {
        operation.requestBody.content = { 'application/json': content['application/json'], ...content }
      }
    }
    return [path.replace('{apiVersion}', apiVersion), item]
  }))
  return projected
}

export default defineConfig({
  input: projectDocument(JSON.parse(readFileSync(new URL('./openapi.json', import.meta.url), 'utf8'))),
  output: process.env.STEPWISE_API_OUTPUT ?? generatedDirectory,
  plugins: [
    '@hey-api/typescript',
    { name: '@hey-api/client-fetch', throwOnError: true },
    {
      name: '@hey-api/transformers', dates: true, bigInt: false,
      transformers: [({ $, schema, dataExpression }) => {
        if (schema.type !== 'string' || !['date', 'date-time'].includes(schema.format ?? '') || !dataExpression) return
        // Required date fields also preserve absent/null values instead of producing Invalid Date or the epoch.
        const date = $.ternary($(dataExpression).looseEq($.literal(null)))
          .do(dataExpression).otherwise($.new('Date').arg(dataExpression))
        return typeof dataExpression === 'string' ? [$.return(date)] : [$(dataExpression).assign(date)]
      }],
    },
    {
      name: '@hey-api/sdk',
      operations: {
        strategy: 'single', containerName: 'StepWise', methods: 'instance',
        nesting: 'operationId', nestingDelimiters: /(?!)/, methodName: { casing: 'camelCase' },
      },
      paramsStructure: 'flat', responseStyle: 'fields', transformer: true,
    },
  ],
})
