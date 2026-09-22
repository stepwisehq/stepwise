import { describe, expect, it } from 'vitest'

import { Runbook } from '@/stores/Runbook'
import { getRunbookDropOperation } from './RunbookList'

const runbook = (overrides: Partial<Runbook> = {}) => ({
    depth: 0,
    subTreeDepth: 0,
    ancestors: [],
    prevousSibling: null,
    nextSibling: null,
    parent: null,
    ...overrides,
}) as Runbook

describe('getRunbookDropOperation', () => {
    it('allows a move that stays within the maximum depth', () => {
        expect(getRunbookDropOperation(runbook(), runbook({depth: 1}), 'before')).toBe('move')
    })

    it('allows moving a root item into a sibling position under another parent', () => {
        const parent = runbook()
        const rootItem = runbook({parent: null, depth: 0})
        const nestedTarget = runbook({parent, depth: 1})

        expect(getRunbookDropOperation(rootItem, nestedTarget, 'before')).toBe('move')
    })

    it('allows moving a child back to a root sibling position', () => {
        const parent = runbook()
        const child = runbook({parent, depth: 1})
        const rootTarget = runbook({parent: null, depth: 0})

        expect(getRunbookDropOperation(child, rootTarget, 'before')).toBe('move')
    })

    it('rejects moving a subtree beyond the maximum depth', () => {
        expect(getRunbookDropOperation(runbook({subTreeDepth: 1}), runbook({depth: 2}), 'before')).toBe('cancel')
    })

    it('allows a one-level subtree at the root but rejects a two-level subtree below it', () => {
        expect(getRunbookDropOperation(runbook({subTreeDepth: 1}), runbook({depth: 0}), 'before')).toBe('move')
        expect(getRunbookDropOperation(runbook({subTreeDepth: 2}), runbook({depth: 0}), 'on')).toBe('cancel')
    })

    it('rejects cycles and existing parent relationships', () => {
        const source = runbook()
        const descendant = runbook({ancestors: [source]})
        const parent = runbook()
        const child = runbook({parent})

        expect(getRunbookDropOperation(source, descendant, 'on')).toBe('cancel')
        expect(getRunbookDropOperation(child, parent, 'on')).toBe('cancel')
    })

    it('rejects adjacent no-op moves', () => {
        const source = runbook()

        expect(getRunbookDropOperation(source, runbook({prevousSibling: source}), 'before')).toBe('cancel')
        expect(getRunbookDropOperation(source, runbook({nextSibling: source}), 'after')).toBe('cancel')
    })
})
