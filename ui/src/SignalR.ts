import * as SignalR from "@microsoft/signalr"

import { Commit } from '@stepwisehq/prosemirror-collab-commit/collab-commit'

export class RunbookR {
    signalR: SignalR.HubConnection

    constructor(readonly url: string) {
        this.signalR = new SignalR.HubConnectionBuilder()
            .withUrl("/hub/runbook")
            .build()
    }

    async start() {
        return this.signalR.start()
    }
    
    async invoke(methodName: string, ...args: any[]) {
        return await this.signalR.invoke(methodName, ...args)
    }

    async sendCommit(commit: Commit) {

    }
}