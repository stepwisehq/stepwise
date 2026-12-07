import { readFileSync, writeFileSync } from 'node:fs'
import { describe, expect, it, vi } from 'vitest'
import { getSchema } from '@tiptap/core'
import { schemaToJson } from '@stepwisehq/prosemirror-collab-commit/apply-commit'
import { documentExtensions } from './documentExtensions'

// Node views are rendering concerns; schema generation uses the real extension composition.
vi.mock('../nodes/image/Component', () => ({ Component: () => null }))
vi.mock('../nodes/embed/Component', () => ({ Component: () => null }))
vi.mock('../nodes/alert/Component', () => ({ Component: () => null }))
vi.mock('../nodes/step/Component', () => ({ Component: () => null }))
vi.mock('../nodes/step-block/Component', () => ({ Component: () => null }))
vi.mock('../nodes/code-block/Component', () => ({ Component: () => null }))

const schemaFile = new URL('../../../../StepWise.Server/lib/schemas/v0.json', import.meta.url)
const schema = getSchema(documentExtensions({runbook: true}))

describe('document schema', () => {
    it('matches the complete persisted server schema', () => {
        const actual = JSON.parse(JSON.stringify(schemaToJson(schema)))
        if (process.env.UPDATE_EDITOR_SCHEMA) writeFileSync(schemaFile, JSON.stringify(actual, null, 4) + '\n')
        expect(actual).toEqual(JSON.parse(readFileSync(schemaFile, 'utf8')))
        expect(schema.nodes.swStep).toBeDefined()
        expect(schema.nodes.workflowStep).toBeDefined()
        expect(getSchema(documentExtensions()).nodes.swStep).toBeUndefined()
    })
})
