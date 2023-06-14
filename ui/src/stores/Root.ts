import { StepWise } from "../client/stepWise.js"
import { AuthStore } from "./AuthStore.js"
import { OrgStore } from "./OrgStore.js"
import { RunbookStore } from "./Runbook.js"
import { UploadStore } from "./Upload.js"
import { WorkflowStore } from "./Workflow.js"
import { WorkspaceCtx } from "./WorkspaceCtx.js"


export class RootStore {
    runbooks: RunbookStore
    workflows: WorkflowStore
    uploads: UploadStore
    workspaceCtx: WorkspaceCtx
    auth: AuthStore
    orgs: OrgStore

    constructor(readonly sw: StepWise) {
        this.auth = new AuthStore(this.sw)
        this.workflows = new WorkflowStore(this.sw)
        this.runbooks = new RunbookStore(this.sw, this.workflows)
        this.uploads = new UploadStore(this.sw)
        this.workspaceCtx = new WorkspaceCtx(this.runbooks, this.workflows)
        this.orgs = new OrgStore(this.sw)
    }

    init() {
        this.auth.init()
    }
}