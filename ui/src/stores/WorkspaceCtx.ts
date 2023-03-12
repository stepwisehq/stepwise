import { makeAutoObservable } from "mobx";
import { Runbook, RunbookStore } from "./Runbook";


export class WorkspaceCtx {
    runbooks: RunbookStore

    activeRunbook?: Runbook

    constructor(runbooks: RunbookStore) {
        makeAutoObservable(this)

        this.runbooks = runbooks
    }

    setActiveRunbook(runbook: Runbook) {
        this.activeRunbook = runbook
    }

    async loadActiveRunbook(id: number) {
        this.activeRunbook = await this.runbooks.loadById(id)
    }
}