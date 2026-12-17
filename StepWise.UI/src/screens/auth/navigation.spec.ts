import { describe, expect, it } from 'vitest'

import { getAuthReturnPath, isSpaReturnPath } from './navigation'

describe('getAuthReturnPath', () => {
    it.each([
        ['/1/2/runbook?tab=history#step-2', '/1/2/runbook?tab=history#step-2'],
        ['/', '/'],
        [null, '/'],
        [undefined, '/'],
        ['', '/'],
        ['https://example.com/steal', '/'],
        ['//example.com/steal', '/'],
        ['/a/..//example.com/steal', '/'],
        ['/\t/[', '/'],
        ['\\\\example.com\\steal', '/'],
        ['/\\example.com/steal', '/'],
        ['https:\\example.com\\steal', '/'],
    ])('maps %s to %s', (value, expected) => {
        expect(getAuthReturnPath(value)).toBe(expected)
    })
})

describe('isSpaReturnPath', () => {
    it.each([
        ['/?view=recent', true],
        ['/1/2/runbook?tab=history#step-2', true],
        ['/auth/reset-password', true],
        ['/admin', false],
        ['/api/v1/auth', false],
        ['/connect/authorize?request_id=a%2Bb', false],
    ])('classifies %s for client navigation: %s', (path, expected) => {
        expect(isSpaReturnPath(path)).toBe(expected)
    })
})
