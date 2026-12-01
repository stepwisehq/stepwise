import { describe, expect, it } from 'vitest'

import { reconcileTagItems } from './TagField'

describe('reconcileTagItems', () => {
    it('keeps selected items when asynchronous results replace them', () => {
        const selected = [{id: 'selected', name: 'Selected'}]
        const results = [{id: 'result', name: 'Result'}]

        expect(reconcileTagItems(selected, results)).toEqual([...selected, ...results])
    })

    it('uses the selected item when results contain the same key', () => {
        const selected = [{id: 'same', name: 'Selected label'}]
        const results = [{id: 'same', name: 'Result label'}]

        expect(reconcileTagItems(selected, results)).toEqual(selected)
    })
})
