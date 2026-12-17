import type { Attrs } from "prosemirror-model"
import { EditorState, Transaction } from "prosemirror-state"
import * as SignalR from "@microsoft/signalr"

import { Commit, CommitJSON, collabKey, CollabState, receiveCommitTransaction, initCollabState, NodeJSON, chainCommitTransaction } from '@stepwisehq/prosemirror-collab-commit/collab-commit'
import { IDoc } from "@/stores/DocStore"
import { presenceKey, PresenceParticipant, PresenceRoster, PresenceSelection, PresenceUpdate } from "@/widgets/Editor/plugins/Presence"


const DocHubPath = '/hub/doc'

export interface IStateProvider {
    getState(): EditorState
    dispatch(tr: Transaction): void
}

export interface IDocMaterial {
    version: number
    baseDoc: NodeJSON & { attrs?: Attrs }
    commits: DocCommit[]
}

export interface DocCommit extends CommitJSON {
    readonly docId: string
}

export const enum DocMode {
    Read = "Read",
    Write = "Write"
}

type PresenceState =
    | {kind: 'offline'}
    | {kind: 'awaitingRoster', sessionId: string}
    | {kind: 'active', sessionId: string, roster: PresenceRoster,
        delivery: {kind: 'idle'} | {kind: 'sending', latest?: PresenceSelection}}

export class HubClient {
    commit?: Commit
    buffer = new CommitBuffer()
    hub: SignalR.HubConnection
    private disposed = false
    private presence: PresenceState = {kind: 'offline'}

    get editor() { return this.stateProvider.getState() }

    constructor(
        readonly doc: IDoc,
        readonly stateProvider: IStateProvider,
        readonly mode: DocMode = DocMode.Read,
        readonly onError: (error: Error) => void = console.error,
        readonly onParticipantsChange: (participants: PresenceParticipant[]) => void = () => {}
    ) {

        const modeStr = mode == DocMode.Read ? 'read' : 'write'

        this.hub = new SignalR.HubConnectionBuilder()
            .withUrl(`${DocHubPath}?docId=${doc.id}&version=${doc.version}&mode=${modeStr}`, {
                transport: SignalR.HttpTransportType.WebSockets,
                skipNegotiation: true
            })
            .withAutomaticReconnect()
            .build()

        this.hub.on('Commit', this.handleCommit)
        this.hub.on('Init', this.handleInit)
        this.hub.on('PresenceReady', this.handlePresenceReady)
        this.hub.on('PresenceRoster', this.handlePresenceRoster)
        this.hub.on('PresenceSelection', this.handlePresenceSelection)
        this.hub.onreconnecting(this.handleReconnecting)
        this.hub.onreconnected(() => this.onStart().catch(this.reportError))
        this.hub.onclose(this.handleClose)
    }

    async start() {
        try {
            await this.hub.start()
            if (!this.disposed) await this.onStart()
        } catch (error) {
            this.reportError(error)
        }
    }

    async close() {
        this.disposed = true
        this.resetPresence()
        return this.hub.stop()
    }

    update() {
        const collabState = collabKey.getState(this.editor)
        if (!collabState) throw new Error('Editor must be configured with collab-commit plugin!')

        const commit = collabState.getCommit()
        if (!commit) return
        if (commit !== this.commit) this.commit = commit

        // @ts-ignore
        if (!window.pause)
            this.sendCommit(commit).catch(() => undefined)
    }

    async sendCommit(commit: Commit) {

        const docCommit: DocCommit = {
            docId: this.doc.id,
            ...commit.toJSON()
        }

        try {
            await this.hub.invoke('Commit', docCommit)
        } catch (error) {
            this.reportError(error)
            throw error
        }
    }

    onStart = async () => {
        if (this.disposed) return
        if (this.mode == DocMode.Write) await this.sync()
        if (this.presence.kind === 'active') this.refreshPresence()
    }

    async sync() {
        const collabState = collabKey.getState(this.editor)
        const commits = await this.hub.invoke<DocCommit[]>('Sync', this.doc.id, collabState?.nextVersion)

        if (!this.disposed) this.doCommit(commits)
    }

    handleInit = (doc: IDocMaterial) => {
        if (this.disposed) return
        this.resetPresence()
        const tr = initCollabState(this.editor, doc.version, doc.baseDoc)
        // The collaboration initializer replaces content but keeps the previous root attributes.
        const {attrs} = tr.doc.type.create(doc.baseDoc.attrs)
        for (const [name, value] of Object.entries(attrs)) {
            if (tr.doc.attrs[name] !== value) tr.setDocAttribute(name, value)
        }

        const preparedCommits = this.prepareCommits(doc.commits)
        preparedCommits.forEach(c => c.steps.forEach(s => tr.maybeStep(s)))
        this.stateProvider.dispatch(tr)
    }

    handleCommit = (commits: DocCommit[]) => {
        if (this.disposed) return
        try {
            this.doCommit(commits)
            this.update()
        } catch(error) {
            this.reportError(error)
        }
    }

    private doCommit(commits: DocCommit[]) {
        const preparedCommits = this.prepareCommits(commits)

        const firstCommit = preparedCommits.shift()

        if (!firstCommit) return

        try {
            // Buffer the rest of the commits as they will get applied when apppropriate later.
            // Not the most efficient way but it's plenty fast on 100+ commits.
            preparedCommits.forEach(c => {
                this.buffer.bufferCommit(this.editor, c)
            })
            let tr = this.buffer.receiveCommit(this.editor, firstCommit, {mapSelectionBackward: true})
            if (tr) this.stateProvider.dispatch(tr)
            if (this.buffer.commits.size > 0) this.sync().catch(this.reportError)
            // let tr = receiveCommitTransaction(this.editor, firstCommit, {mapSelectionBackward: true})
            // console.log('Chaining commits')
            // preparedCommits.forEach(c => {
            //     console.log('Chaining commits')
            //     tr = chainCommitTransaction(this.editor, tr, c, {mapSelectionBackward: true})
            // })
            // console.log(`Dispatching ${preparedCommits.length} chained commits`)
            // this.stateProvider.dispatch(tr)
        } catch(error) {
            throw error
        }

    }

    private prepareCommits(commits: DocCommit[]): Commit[] {
        return commits.map(c => {
            return Commit.FromJSON(this.editor.schema, {
                version: c.version,
                ref: c.ref,
                steps: c.steps
            })
        })
    }

    sendSelection = (selection: PresenceSelection | null) => {
        const active = this.presence
        if (this.disposed || this.hub.state !== SignalR.HubConnectionState.Connected || active.kind !== 'active') return
        if (active.delivery.kind === 'sending') {
            active.delivery.latest = selection ?? undefined
            if (selection) return
        } else if (selection) {
            active.delivery = {kind: 'sending'}
        }
        // Keep obsolete pointer updates out of the queue shared with document saves.
        void this.hub.invoke('SendSelection', selection).catch(() => undefined).finally(() => {
            if (!selection || this.presence !== active || active.delivery.kind !== 'sending') return
            const latest = active.delivery.latest
            active.delivery = {kind: 'idle'}
            if (latest) this.sendSelection(latest)
        })
    }

    private handlePresenceReady = (sessionId: string) => {
        if (this.disposed) return
        this.presence = {kind: 'awaitingRoster', sessionId}
    }

    private handlePresenceRoster = (roster: PresenceRoster) => {
        const current = this.presence
        if (this.disposed || current.kind === 'offline' ||
            !roster.participants.some(peer => peer.sessionId === current.sessionId) ||
            (current.kind === 'active' && roster.revision <= current.roster.revision)) return
        const previous = current.kind === 'active' ? current.roster : undefined
        const active = current.kind === 'active' ? current :
            {kind: 'active' as const, sessionId: current.sessionId, roster, delivery: {kind: 'idle' as const}}
        active.roster = roster
        this.presence = active
        this.stateProvider.dispatch(this.editor.tr.setMeta(presenceKey, {
            type: 'roster', participants: roster.participants, selfSessionId: active.sessionId,
        }))
        const self = roster.participants.find(participant => participant.sessionId === active.sessionId)!
        const others = roster.participants.filter(participant => participant.userId !== self.userId)
        this.onParticipantsChange([...new Map(others.map(participant => [participant.userId, participant])).values()])
        if (!previous || roster.participants.some(participant => participant.sessionId !== active.sessionId &&
            !previous.participants.some(old => old.sessionId === participant.sessionId))) this.refreshPresence()
    }

    private refreshPresence() {
        this.stateProvider.dispatch(this.editor.tr.setMeta(presenceKey, {type: 'refresh'}))
    }

    private handlePresenceSelection = (update: PresenceUpdate) => {
        if (this.disposed || this.presence.kind !== 'active') return
        this.stateProvider.dispatch(this.editor.tr.setMeta(presenceKey, {type: 'selection', ...update}))
    }

    private resetPresence() {
        this.presence = {kind: 'offline'}
        this.onParticipantsChange([])
        if (presenceKey.getState(this.editor)) {
            this.stateProvider.dispatch(this.editor.tr.setMeta(presenceKey, {type: 'reset'}))
        }
    }

    private handleReconnecting = () => {
        if (!this.disposed) this.resetPresence()
    }

    private reportError = (error: unknown) => {
        if (this.disposed) return
        this.onError(error instanceof Error ? error : new Error(String(error)))
    }

    private handleClose = (error?: Error) => {
        this.handleReconnecting()
        this.reportError(error ?? new Error('Collaboration connection closed.'))
    }
}


class CommitBuffer {
    commits = new Map<number, Commit>()

    constructor() {}

    receiveCommit(
        state: EditorState,
        commit: Commit,
        options?: { mapSelectionBackward?: boolean }
    ) {
        // const collabState = collabKey.getState(state) as CollabState
        const shouldProcess = this.bufferCommit(state, commit)
        if (shouldProcess) {
            let tr = receiveCommitTransaction(state, commit, options)
            tr = this.drainCommits(state, tr, options)
            return tr
        }
    }

    /** Drain commit buffer into the provided transaction */
    private drainCommits(state: EditorState, tr: Transaction, options?: {mapSelectionBackward?: boolean}) {
        let collabState = tr.getMeta(collabKey)
        let nextCommit: Commit | undefined
        while (nextCommit = this.commits.get(collabState.nextVersion)) {
            this.commits.delete(collabState.nextVersion)
            tr = chainCommitTransaction(state, tr, nextCommit, options)
            collabState = tr.getMeta(collabKey)
        }
        return tr
    }

    bufferCommit(state: EditorState, commit: Commit) {
        const collabState = collabKey.getState(state) as CollabState
        if (commit.version == collabState.nextVersion) return true
        if (commit.version < collabState.nextVersion) return false
        if (commit.version > collabState.nextVersion) {
            this.commits.set(commit.version, commit)
            return false
        }
    }
}
