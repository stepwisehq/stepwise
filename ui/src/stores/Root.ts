import { StepWise } from "../client/stepWise.js";
import { RunbookStore } from "./Runbook.js";
import { WorkflowStore } from "./Workflow.js";


export class RootStore {
    runbooks: RunbookStore
    workflows: WorkflowStore

    constructor(readonly sw: StepWise) {
        this.runbooks = new RunbookStore(this.sw)
        this.workflows = new WorkflowStore(this.sw)
    }
}