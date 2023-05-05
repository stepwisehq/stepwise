import { StepWise } from "../client/stepWise.js";
import { AuthStore } from "./AuthStore.js";
import { RunbookStore } from "./Runbook.js";
import { WorkflowStore } from "./Workflow.js";
import { WorkspaceCtx } from "./WorkspaceCtx.js";


export class RootStore {
    runbooks: RunbookStore
    workflows: WorkflowStore
    workspaceCtx: WorkspaceCtx
    auth: AuthStore

    constructor(readonly sw: StepWise) {
        this.workflows = new WorkflowStore(this.sw)
        this.runbooks = new RunbookStore(this.sw, this.workflows)
        this.workspaceCtx = new WorkspaceCtx(this.runbooks, this.workflows)
        this.auth = new AuthStore(this.sw)
    }
}