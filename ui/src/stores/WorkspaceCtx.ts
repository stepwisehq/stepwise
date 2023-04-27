import { makeAutoObservable } from "mobx";
import { Runbook, RunbookStore } from "./Runbook";
import { WorkflowStore } from "./Workflow";


export class WorkspaceCtx {
    runbooks: RunbookStore
    workflows: WorkflowStore

    activeRunbook?: Runbook

    constructor(runbooks: RunbookStore, workflows: WorkflowStore) {
        makeAutoObservable(this)

        this.runbooks = runbooks
        this.workflows = workflows
    }

    setActiveRunbook(runbook: Runbook) {
        this.activeRunbook = runbook
    }

    async loadActiveRunbook(id: number) {
        const runbook = await this.runbooks.loadById(id)
        this.activeRunbook = runbook
        await this.workflows.load(runbook.orgId, runbook.workflow.id)
    }
}