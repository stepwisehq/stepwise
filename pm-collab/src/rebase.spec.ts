import { describe, it, expect } from '@jest/globals'
import './test.js'

import {EditorState, Selection, Plugin, Transaction} from "prosemirror-state"
import {history, undo, redo, closeHistory} from "prosemirror-history"
import {Node} from "prosemirror-model"
import {Step, Transform} from "prosemirror-transform"
import {schema, eq, doc, p} from "prosemirror-test-builder"
import { neutralizeSteps, randomRef, unconfirmedFrom } from './collab-commit.js'


function type(s: EditorState, text: string, pos?: number) {
    return s.apply(s.tr.insertText(text, pos == null ? s.selection.head : pos))
}

function withTr(s: EditorState, f: (tr: Transaction) => Transaction) {
    return f(s.tr)
}

function typeTr(tr: Transaction, text: string, pos?: number) {
    return tr.insertText(text, pos == null ? tr.selection.head : pos)
}

describe('Rebase', () => {
    it('Neutralizes Steps', () => {
        let s = EditorState.create({schema})
        const tr = s.tr
        typeTr(tr, 'a')
        typeTr(tr, 'bc')
        typeTr(tr, 'd')

        console.log(tr.steps.map(s => s.toJSON()))

        const rebasable = unconfirmedFrom(tr)

        console.log(rebasable.map(r => ({f: r.step.getMap().toString(), b: r.inverted.getMap().toString()})))

        console.log(tr.mapping.maps.map(s => s.toString()))
        console.log(tr.mapping.invert().maps.map(s => s.toString()))

        const neutral = neutralizeSteps(rebasable.map(r => r.step))

        console.log(neutral.map(s => s.toJSON()))
        console.log(neutral.map(r => ({f: r.getMap().toString(), })))
    })
})

describe('randomRef', () => {
    it('Makes random refs', () => {
        console.log(randomRef())
    })
})