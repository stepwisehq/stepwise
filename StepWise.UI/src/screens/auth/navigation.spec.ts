import { describe, expect, it } from 'vitest'

import { getAuthReturnPath } from './navigation'

describe('getAuthReturnPath', () => {
    it.each([
        ['/1/2/runbook?tab=history#step-2', '/1/2/runbook?tab=history#step-2'],
        ['/', '/'],
        [null, '/'],
        [undefined, '/'],
        ['', '/'],
        ['https://example.com/steal', '/'],
        ['//example.com/steal', '/'],
        ['\\\\example.com\\steal', '/'],
        ['/\\example.com/steal', '/'],
        ['https:\\example.com\\steal', '/'],
    ])('maps %s to %s', (value, expected) => {
        expect(getAuthReturnPath(value)).toBe(expected)
    })
})
