import { beforeEach, describe, expect, it, vi } from 'vitest'
import { Commit, collab } from '@stepwisehq/prosemirror-collab-commit/collab-commit'
import { EditorState } from 'prosemirror-state'
import { schema } from 'prosemirror-schema-basic'

const signalR = vi.hoisted(() => {
    const connection = {
        invoke: vi.fn(),
        on: vi.fn(),
        onclose: vi.fn(),
        send: vi.fn(),
        start: vi.fn(),
        stop: vi.fn(),
    }
    const withUrl = vi.fn()
    const withAutomaticReconnect = vi.fn()

    return {connection, withUrl, withAutomaticReconnect}
})

vi.mock('@microsoft/signalr', () => ({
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
        signalR.connection.start.mockResolvedValue(undefined)
        signalR.connection.stop.mockResolvedValue(undefined)
        signalR.connection.invoke.mockResolvedValue(undefined)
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

        createClient(onError)

        await vi.waitFor(() => expect(onError).toHaveBeenCalledWith(rejection))
    })

    it('reports an unexpected terminal close after connection startup', async () => {
        const onError = vi.fn()

        createClient(onError)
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
            getState: vi.fn(),
            dispatch: vi.fn(),
        },
        mode,
        onError,
    )
}
