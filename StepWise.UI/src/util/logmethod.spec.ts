import { describe, it } from 'vitest'
import { loggedMethod } from './logmethod'

class Foo {
    @loggedMethod("Hey!") bar() {
        console.log('bar')
    }
}

describe('Client', () => {
    it('Does something', () => {
        const foo = new Foo()
        foo.bar()
    })
})