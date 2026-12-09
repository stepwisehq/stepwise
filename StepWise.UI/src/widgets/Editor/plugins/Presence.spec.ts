import { describe, expect, it, vi, afterEach } from 'vitest'
import { collab, Commit, receiveCommitTransaction, sendableCommit } from '@stepwisehq/prosemirror-collab-commit/collab-commit'
import { schema } from 'prosemirror-schema-basic'
import { EditorState, TextSelection } from 'prosemirror-state'
import { Transform } from 'prosemirror-transform'
import { EditorView } from 'prosemirror-view'
import { presence, presenceKey, PresenceMeta } from './Presence'

const participant = { sessionId: 'peer', userId: 'user', name: 'Peer' }
function createState() {
    return EditorState.create({ doc: schema.node('doc', null, [schema.node('paragraph', null, schema.text('hello'))]), plugins: [collab(), presence({ onSelection: () => {} })] })
}
function meta(state: EditorState, value: PresenceMeta) { return state.apply(state.tr.setMeta(presenceKey, value)) }
function roster(state: EditorState) { return meta(state, { type: 'roster', participants: [participant], selfSessionId: 'self' }) }
function receive(state: EditorState, version: number, anchor = 2) { return meta(state, { type: 'selection', sessionId: 'peer', selection: { version, anchor, head: anchor } }) }
function peer(state: EditorState) { return presenceKey.getState(state)!.peers.get('peer')! }
function remoteInsert(state: EditorState, version: number) {
    const step = new Transform(state.doc).insert(1, schema.text('x')).steps[0]
    return state.apply(receiveCommitTransaction(state, new Commit(version, `remote-${version}`, [step])))
}

afterEach(() => vi.useRealTimers())

describe('presence coordinates', () => {
    it('maps confirmed coordinates through local edits, rebase, and own acknowledgement', () => {
        let state = roster(createState())
        state = state.apply(state.tr.insertText('a', 1))
        state = receive(state, 0)
        expect(peer(state).selection?.anchor).toBe(3)
        state = remoteInsert(state, 1)
        expect(peer(state).selection?.anchor).toBe(4)
        const ownCommit = sendableCommit(state)!
        state = state.apply(receiveCommitTransaction(state, new Commit(ownCommit.version + 1, ownCommit.ref, ownCommit.steps)))
        expect(peer(state).selection?.anchor).toBe(4)
        state = receive(state, 0, 1)
        expect(peer(state).selection?.anchor).toBe(4)
    })

    it('keeps only the newest future selection until its document version arrives', () => {
        let state = receive(roster(createState()), 2, 4)
        state = receive(state, 3, 5)
        state = receive(state, 2, 3)
        state = remoteInsert(state, 1)
        expect(peer(state).selection).toBeNull()
        state = receive(state, 1, 2)
        expect(peer(state).pending?.version).toBe(3)
        state = remoteInsert(state, 2)
        expect(peer(state).selection?.anchor).toBe(3)
        state = remoteInsert(state, 3)
        expect(peer(state).selection).toEqual({ version: 3, anchor: 5, head: 5 })
    })

    it('clears visible and future selections immediately, and forgets removed peers', () => {
        let state = receive(receive(roster(createState()), 0), 2)
        state = meta(state, { type: 'selection', sessionId: 'peer', selection: null })
        expect(peer(state)).toMatchObject({ selection: null, pending: null })
        state = remoteInsert(remoteInsert(state, 1), 2)
        expect(peer(state).selection).toBeNull()
        state = meta(state, { type: 'roster', participants: [], selfSessionId: 'self' })
        state = receive(state, 2)
        expect(presenceKey.getState(state)!.peers.size).toBe(0)
    })
})

describe('local publication', () => {
    it('waits for acknowledgement, sends latest selection once, and clears immediately on blur', () => {
        vi.useFakeTimers()
        const onSelection = vi.fn()
        const plugin = presence({ onSelection })
        let state = EditorState.create({ doc: createState().doc, plugins: [collab(), plugin] })
        const dom = new EventTarget()
        const ownerDocument = Object.assign(new EventTarget(), { visibilityState: 'visible' })
        Object.assign(dom, { ownerDocument })
        let focused = true
        const view = { dom, get state() { return state }, hasFocus: () => focused } as unknown as EditorView
        const pluginView = plugin.spec.view!(view)
        const update = () => pluginView.update!(view, state)
        state = state.apply(state.tr.insertText('x', 1))
        update()
        vi.advanceTimersByTime(100)
        expect(onSelection).not.toHaveBeenCalled()
        const commit = sendableCommit(state)!
        state = state.apply(receiveCommitTransaction(state, new Commit(commit.version + 1, commit.ref, commit.steps)))
        update()
        state = state.apply(state.tr.setSelection(TextSelection.create(state.doc, 3)))
        update()
        vi.advanceTimersByTime(50)
        expect(onSelection.mock.calls).toEqual([[{ version: 1, anchor: 3, head: 3 }]])
        state = meta(state, { type: 'refresh' })
        update()
        focused = false
        dom.dispatchEvent(new Event('blur'))
        expect(onSelection).toHaveBeenLastCalledWith(null)
        vi.advanceTimersByTime(100)
        expect(onSelection).toHaveBeenCalledTimes(2)
        pluginView.destroy!()
    })
})
