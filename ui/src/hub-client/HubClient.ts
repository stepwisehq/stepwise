import { EditorState, Transaction } from "prosemirror-state"
import { Step } from 'prosemirror-transform'
import * as SignalR from "@microsoft/signalr"

import { getVersion, sendableCommit, Commit, collabKey, receiveCommitTransaction } from '@stepwisehq/prosemirror-collab-commit/collab-commit'

export interface IStateProvider {
    getState(): EditorState
    dispatch(tr: Transaction): void
}

interface RunbookCommit extends Commit {
    readonly runbookId: number
}

export class HubClient {
    commit?: Commit
    hub: SignalR.HubConnection

    get editor() { return this.stateProvider.getState() }

    constructor(
        readonly stateProvider: IStateProvider,
    ) {
        this.hub = new SignalR.HubConnectionBuilder()
            .withUrl("/hub/runbook")
            .withAutomaticReconnect()
            .build()

        this.hub.on('Commit', this.handleCommit)
        this.hub.start().then(() => this.sync())
    }

    update() {
        const collabState = collabKey.getState(this.editor)

        if (!collabState) throw new Error('Editor must be configured with collab-commit plugin!')

        const commit = collabState.getCommit()

        if (!commit) return

        console.log(commit?.ref)
        console.time(commit.ref)
        
        this.sendCommit(commit).catch(e => {console.error(e)})
    }

    async sendCommit(commit: Commit) {

        const runbookCommit: RunbookCommit = {
            runbookId: 1,
            ...commit
        }

        return this.hub.send('Commit', runbookCommit)
    }

    async sync() {
        console.log('Sync')
        const collabState = collabKey.getState(this.editor)
        const commits = await this.hub.invoke<RunbookCommit[]>('Sync', collabState?.nextVersion)
        console.log(commits)

        const preparedCommits = this.prepareCommits(commits)

        preparedCommits.forEach(c => {
            console.log(c)
            const tr = receiveCommitTransaction(this.editor, c, {mapSelectionBackward: true})
            console.log(tr)
            this.stateProvider.dispatch(tr)
        })
    }

    handleCommit = (commit: RunbookCommit) => {
        console.timeEnd(commit.ref)
        console.log(`Received commit:`, commit)

        const collabState = collabKey.getState(this.editor)
        console.log(commit.version, collabState?.nextVersion)
        if (commit.version != collabState?.nextVersion) return

        const preparedCommits = this.prepareCommits([commit])

        console.log('Applying commit')
        try {
            preparedCommits.forEach(c => {
                console.log(c)
                const tr = receiveCommitTransaction(this.editor, c, {mapSelectionBackward: true})
                console.log(tr)
                this.stateProvider.dispatch(tr)
            })
        } catch(e) {console.error(e)}

    }

    private prepareCommits(commits: RunbookCommit[]): Commit[] {
        return commits.map(c => {
            return {
                version: c.version,
                ref: c.ref,
                steps: c.steps.map(s => Step.fromJSON(this.editor.schema, s))
            }
        })
    }
}