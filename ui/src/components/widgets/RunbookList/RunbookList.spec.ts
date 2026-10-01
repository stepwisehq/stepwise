import { describe, expect, it } from 'vitest'

import { Page } from '@/stores/Runbook'
import { getPageDropOperation } from './RunbookList'

const page = (overrides: Partial<Page> = {}) => ({
    depth: 0,
    subTreeDepth: 0,
    ancestors: [],
    prevousSibling: null,
    nextSibling: null,
    parent: null,
    ...overrides,
}) as Page

describe('getPageDropOperation', () => {
    it('allows a move that stays within the maximum depth', () => {
        expect(getPageDropOperation(page(), page({depth: 1}), 'before')).toBe('move')
    })

    it('allows moving a root item into a sibling position under another parent', () => {
        const parent = page()
        const rootItem = page({parent: null, depth: 0})
        const nestedTarget = page({parent, depth: 1})

        expect(getPageDropOperation(rootItem, nestedTarget, 'before')).toBe('move')
    })

    it('allows moving a child back to a root sibling position', () => {
        const parent = page()
        const child = page({parent, depth: 1})
        const rootTarget = page({parent: null, depth: 0})

        expect(getPageDropOperation(child, rootTarget, 'before')).toBe('move')
    })

    it('rejects moving a subtree beyond the maximum depth', () => {
        expect(getPageDropOperation(page({subTreeDepth: 1}), page({depth: 2}), 'before')).toBe('cancel')
    })

    it('allows a one-level subtree at the root but rejects a two-level subtree below it', () => {
        expect(getPageDropOperation(page({subTreeDepth: 1}), page({depth: 0}), 'before')).toBe('move')
        expect(getPageDropOperation(page({subTreeDepth: 2}), page({depth: 0}), 'on')).toBe('cancel')
    })

    it('rejects cycles and existing parent relationships', () => {
        const source = page()
        const descendant = page({ancestors: [source]})
        const parent = page()
        const child = page({parent})

        expect(getPageDropOperation(source, descendant, 'on')).toBe('cancel')
        expect(getPageDropOperation(child, parent, 'on')).toBe('cancel')
    })

    it('rejects adjacent no-op moves', () => {
        const source = page()

        expect(getPageDropOperation(source, page({prevousSibling: source}), 'before')).toBe('cancel')
        expect(getPageDropOperation(source, page({nextSibling: source}), 'after')).toBe('cancel')
    })
})
