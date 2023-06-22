import { EditorState, Transaction } from "prosemirror-state"
import { Step } from 'prosemirror-transform'
import * as SignalR from "@microsoft/signalr"

import { Commit, CommitJSON, collabKey, receiveCommitTransaction, initCollabState, NodeJSON } from '@stepwisehq/prosemirror-collab-commit/collab-commit'


const DocHubPath = '/hub/doc'

export interface IStateProvider {
    getState(): EditorState
    dispatch(tr: Transaction): void
}

interface DocMaterial {
    version: number
    baseDoc: NodeJSON
    commits: DocCommit[]
}

interface Doc {
    docId: string
    version: number
    doc: NodeJSON
}

interface DocCommit extends CommitJSON {
    readonly docId: string
}

export const enum DocMode {
    Read = "Read",
    Write = "Write"
}

export class HubClient {
    commit?: Commit
    hub: SignalR.HubConnection

    get editor() { return this.stateProvider.getState() }

    constructor(
        readonly docId: string,
        readonly stateProvider: IStateProvider,
        readonly mode: DocMode = DocMode.Read
    ) {

        const modeStr = mode == DocMode.Read ? 'read' : 'write'

        this.hub = new SignalR.HubConnectionBuilder()
            .withUrl(`${DocHubPath}?docId=${docId}&sync=0&mode=${modeStr}`)
            .withAutomaticReconnect()
            .build()

        this.hub.on('Commit', this.handleCommit)
        this.hub.on('Init', this.handleInit)
        this.hub.start().then(this.onStart)
    }

    async close() {
        return this.hub.stop()
    }

    update() {
        const collabState = collabKey.getState(this.editor)

        if (!collabState) throw new Error('Editor must be configured with collab-commit plugin!')

        const commit = collabState.getCommit()

        if (!commit) return

        console.log(commit?.ref)
        console.time(commit.ref)
        console.log('Sending commit', commit)
        this.sendCommit(commit).catch(e => {console.error(e)})
    }

    async sendCommit(commit: Commit) {

        const runbookCommit: DocCommit = {
            docId: this.docId,
            ...commit.toJSON()
        }

        return this.hub.send('Commit', runbookCommit)
    }

    onStart = async () => {
        // await this.hub.send('Subscribe', this.docId)
        // await this.sync()
    }

    async sync() {
        console.log('Sync')
        const collabState = collabKey.getState(this.editor)
        const commits = await this.hub.invoke<DocCommit[]>('Sync', this.docId, collabState?.nextVersion)

        this.doCommit(commits)
    }

    handleInit = (doc: DocMaterial) => {
        console.log('Init', doc)
        const tr = initCollabState(this.editor, doc.version, doc.baseDoc)
        this.stateProvider.dispatch(tr)
        this.doCommit(doc.commits)
    }

    handleCommit = (commits: DocCommit[]) => {
        const collabState = collabKey.getState(this.editor)
        if (commits[0].version != collabState?.nextVersion) return

        console.log('Applying commit')
        try {
            this.doCommit(commits)
        } catch(e) {console.error(e)}

    }

    private doCommit(commits: DocCommit[]) {
        const preparedCommits = this.prepareCommits(commits)

        preparedCommits.forEach(c => {
            const tr = receiveCommitTransaction(this.editor, c, {mapSelectionBackward: true})
            this.stateProvider.dispatch(tr)
        })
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
}