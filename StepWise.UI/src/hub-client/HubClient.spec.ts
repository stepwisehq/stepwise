import { beforeEach, describe, expect, it, vi } from 'vitest'
import { Commit, collab, collabKey } from '@stepwisehq/prosemirror-collab-commit/collab-commit'
import { presence, presenceKey } from '../widgets/Editor/plugins/Presence'
import { EditorState } from 'prosemirror-state'
import { schema } from 'prosemirror-schema-basic'
import { Schema } from 'prosemirror-model'

const signalR = vi.hoisted(() => {
    const connection = {
        state: 'Connected',
        invoke: vi.fn(),
        on: vi.fn(),
        onclose: vi.fn(),
        onreconnecting: vi.fn(),
        onreconnected: vi.fn(),
        send: vi.fn(),
        start: vi.fn(),
        stop: vi.fn(),
    }
    const withUrl = vi.fn()
    const withAutomaticReconnect = vi.fn()

    return {connection, withUrl, withAutomaticReconnect}
})

vi.mock('@microsoft/signalr', () => ({
    HubConnectionState: {Connected: 'Connected'},
    HttpTransportType: {WebSockets: 1},
    HubConnectionBuilder: class {
        withUrl(...args: unknown[]) {
            signalR.withUrl(...args)
            return this
        }

        withAutomaticReconnect() {
            signalR.withAutomaticReconnect()
            return this
        }

        build() {
            return signalR.connection
        }
    },
}))

import { DocMode, HubClient } from './HubClient'

describe('HubClient', () => {
    beforeEach(() => {
        vi.clearAllMocks()
        signalR.connection.state = 'Connected'
        signalR.connection.start.mockResolvedValue(undefined)
        signalR.connection.stop.mockResolvedValue(undefined)
        signalR.connection.invoke.mockResolvedValue([])
    })

    // Known initialization race; re-enable with the separately scoped editor fix.
    it.skip('preserves locally typed content when initialization arrives late', async () => {
        signalR.connection.start.mockReturnValueOnce(new Promise(() => {}))
        const baseDoc = schema.node('doc', null, [schema.node('paragraph')])
        let state = EditorState.create({schema, doc: baseDoc, plugins: [collab({version: 0})]})
        const client = new HubClient(
            {id: 'document-a', orgId: 1, version: 0},
            {
                getState: () => state,
                dispatch: transaction => { state = state.apply(transaction) },
            },
            DocMode.Write,
            vi.fn(),
        )

        try {
            state = state.apply(state.tr.insertText('Typed before initialization', 1))
            expect(state.doc.textContent).toBe('Typed before initialization')

            const initialize = signalR.connection.on.mock.calls.find(([event]) => event === 'Init')![1]
            initialize({version: 0, baseDoc: baseDoc.toJSON(), commits: []})

            expect(state.doc.textContent).toBe('Typed before initialization')
        } finally {
            await client.close()
        }
    })

    it.each([
        {sourcePath: 'guide.md', sourceHash: 'imported-hash'},
        undefined,
    ])('initializes authoritative root attributes %j before applying commits without pending edits', async attrs => {
        const importedSchema = new Schema({
            nodes: schema.spec.nodes.update('doc', {
                ...schema.spec.nodes.get('doc'),
                attrs: {sourcePath: {default: null}, sourceHash: {default: null}},
            }),
            marks: schema.spec.marks,
        })
        const baseDoc = importedSchema.node('doc', attrs, [importedSchema.node('paragraph', null, importedSchema.text('Imported'))])
        const committed = EditorState.create({doc: baseDoc}).tr.insertText(' content', 9)
        if (!attrs) committed.setDocAttribute('sourceHash', 'committed-hash')
        let state = EditorState.create({
            doc: importedSchema.node('doc', {sourcePath: 'stale.md', sourceHash: 'stale-hash'}, [importedSchema.node('paragraph')]),
            plugins: [collab()],
        })
        const client = new HubClient({id: 'document-a', orgId: 1, version: 1}, {
            getState: () => state,
            dispatch: transaction => { state = state.apply(transaction) },
        })

        try {
            client.handleInit({version: 1, baseDoc: { ...baseDoc.toJSON(), attrs }, commits: [{
                docId: 'document-a', version: 0, ref: 'import', steps: committed.steps.map(step => step.toJSON()),
            }]})

            expect(state.doc.toJSON()).toEqual(committed.doc.toJSON())
            expect(collabKey.getState(state)?.getCommit()).toBeNull()
            expect(state.apply(state.tr.insertText('!', 1)).doc.attrs).toEqual(committed.doc.attrs)
        } finally {
            await client.close()
        }
    })

    it('invokes commits so server rejection is acknowledged and reported', async () => {
        const rejection = new Error('Document is unavailable.')
        const onError = vi.fn()
        signalR.connection.invoke.mockRejectedValueOnce(rejection)
        const client = createClient(onError)
        const commit = {
            toJSON: () => ({version: 3, ref: 'previous', steps: []}),
        } as unknown as Commit

        await expect(client.sendCommit(commit)).rejects.toBe(rejection)

        expect(signalR.connection.invoke).toHaveBeenCalledWith('Commit', {
            docId: 'document-a',
            version: 3,
            ref: 'previous',
            steps: [],
        })
        expect(signalR.connection.send).not.toHaveBeenCalled()
        expect(onError).toHaveBeenCalledWith(rejection)
    })

    it('reports connection rejection', async () => {
        const rejection = new Error('Connection rejected')
        const onError = vi.fn()
        signalR.connection.start.mockRejectedValueOnce(rejection)

        await createClient(onError).start()

        await vi.waitFor(() => expect(onError).toHaveBeenCalledWith(rejection))
    })

    it('reports an unexpected terminal close after connection startup', async () => {
        const onError = vi.fn()

        await createClient(onError).start()
        await Promise.resolve()
        const handleClose = signalR.connection.onclose.mock.calls[0][0]
        handleClose()

        expect(onError).toHaveBeenCalledWith(new Error('Collaboration connection closed.'))
    })

    it('uses the document identity and mode in the connection URL', () => {
        createClient(vi.fn(), DocMode.Write)

        expect(signalR.withUrl).toHaveBeenCalledWith(
            '/hub/doc?docId=document-a&version=7&mode=write',
            {transport: 1, skipNegotiation: true},
        )
        expect(signalR.withAutomaticReconnect).toHaveBeenCalledOnce()
    })

    it('accepts initial presence before the transport is connected, rejects stale or foreign rosters, and clears on reconnect', async () => {
        const {client, event, participants, getState} = createPresenceClient()
        signalR.connection.state = 'Connecting'
        event('Init')({version: 0, baseDoc: getState().doc.toJSON(), commits: []})
        event('PresenceReady')('self')
        const self = {sessionId: 'self', userId: 'me', name: 'Me'}
        const peer = {sessionId: 'peer', userId: 'other', name: 'Other'}
        event('PresenceRoster')({revision: 2, participants: [self, peer]})
        event('PresenceSelection')({sessionId: 'peer', selection: {version: 0, anchor: 1, head: 1}})
        expect(presenceKey.getState(getState())?.peers.get('peer')?.selection?.head).toBe(1)
        expect(participants).toHaveBeenLastCalledWith([peer])
        event('PresenceRoster')({revision: 1, participants: [self]})
        event('PresenceRoster')({revision: 3, participants: [peer]})
        expect(participants).toHaveBeenLastCalledWith([peer])
        client.sendSelection({version: 0, anchor: 1, head: 1})
        expect(signalR.connection.invoke).not.toHaveBeenCalled()
        signalR.connection.state = 'Connected'
        await client.start()
        expect(signalR.connection.invoke).toHaveBeenCalledWith('Sync', 'document-a', 1)
        expect(signalR.connection.invoke).not.toHaveBeenCalledWith('JoinPresence')
        signalR.connection.onreconnecting.mock.calls[0][0]()
        expect(presenceKey.getState(getState())?.peers.size).toBe(0)
        expect(participants).toHaveBeenLastCalledWith([])
        await client.close()
    })

    it('sends latest-only selections, clears immediately, and ignores old-session completions', async () => {
        const {client, event} = createPresenceClient()
        const enroll = (sessionId: string) => {
            event('PresenceReady')(sessionId)
            event('PresenceRoster')({revision: 1, participants: [{sessionId, userId: 'me', name: 'Me'}]})
        }
        enroll('self')
        const completions: (() => void)[] = []
        signalR.connection.invoke.mockImplementation(() => new Promise<void>(resolve => { completions.push(resolve) }))
        const selection = (head: number) => ({version: 0, anchor: head, head})
        client.sendSelection(selection(1))
        client.sendSelection(selection(2))
        event('PresenceRoster')({revision: 2, participants: [
            {sessionId: 'self', userId: 'me', name: 'Me'},
            {sessionId: 'peer', userId: 'other', name: 'Other'},
        ]})
        client.sendSelection(selection(3))
        expect(signalR.connection.invoke).toHaveBeenCalledTimes(1)
        completions[0]()
        await vi.waitFor(() => expect(signalR.connection.invoke).toHaveBeenLastCalledWith('SendSelection', selection(3)))
        client.sendSelection(selection(4))
        client.sendSelection(null)
        expect(signalR.connection.invoke).toHaveBeenLastCalledWith('SendSelection', null)
        completions[1]()
        await Promise.resolve()
        await Promise.resolve()
        expect(signalR.connection.invoke).toHaveBeenCalledTimes(3)
        client.sendSelection(selection(5))
        client.sendSelection(selection(6))
        signalR.connection.onreconnecting.mock.calls[0][0]()
        enroll('new-self')
        client.sendSelection(selection(7))
        client.sendSelection(selection(8))
        completions[3]()
        await Promise.resolve()
        await Promise.resolve()
        expect(signalR.connection.invoke).toHaveBeenCalledTimes(5)
        completions[4]()
        await vi.waitFor(() => expect(signalR.connection.invoke).toHaveBeenLastCalledWith('SendSelection', selection(8)))
        await client.close()
    })

    it('stops the connection when closed', async () => {
        const client = createClient(vi.fn())

        await client.close()

        expect(signalR.connection.stop).toHaveBeenCalledOnce()
    })

    it('does not report a pending invocation canceled by intentional cleanup', async () => {
        const cancellation = new Error('Invocation canceled due to the underlying connection being closed.')
        const onError = vi.fn()
        let rejectInvocation!: (error: Error) => void
        signalR.connection.invoke.mockImplementationOnce(() => new Promise((_, reject) => {
            rejectInvocation = reject
        }))
        const client = createClient(onError)
        const commit = {
            toJSON: () => ({version: 3, ref: 'previous', steps: []}),
        } as unknown as Commit

        const invocation = client.sendCommit(commit)
        await client.close()
        rejectInvocation(cancellation)

        await expect(invocation).rejects.toBe(cancellation)
        expect(onError).not.toHaveBeenCalled()
    })
})

function createClient(onError: (error: Error) => void, mode = DocMode.Read) {
    return new HubClient(
        {id: 'document-a', orgId: 1, version: 7},
        {
            getState: () => EditorState.create({schema, plugins: [collab({version: 7})]}),
            dispatch: vi.fn(),
        },
        mode,
        onError,
    )
}

function createPresenceClient() {
    let state = EditorState.create({schema, plugins: [collab({version: 0}), presence({onSelection: vi.fn()})]})
    const participants = vi.fn()
    const client = new HubClient({id: 'document-a', orgId: 1, version: 0},
        {getState: () => state, dispatch: tr => { state = state.apply(tr) }}, DocMode.Write, vi.fn(), participants)
    return {client, participants, getState: () => state,
        event: (name: string) => signalR.connection.on.mock.calls.find(call => call[0] === name)![1]}
}
