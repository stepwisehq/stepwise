import { StepWise } from "../client/stepWise.js";
import { RunbookStore } from "./Runbook.js";
import { WorkflowStore } from "./Workflow.js";
import { WorkspaceCtx } from "./WorkspaceCtx.js";


export class RootStore {
    runbooks: RunbookStore
    workflows: WorkflowStore
    workspaceCtx: WorkspaceCtx

    constructor(readonly sw: StepWise) {
        this.runbooks = new RunbookStore(this.sw)
        this.workflows = new WorkflowStore(this.sw)
        this.workspaceCtx = new WorkspaceCtx(this.runbooks)
    }
}