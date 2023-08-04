import { StepWise } from "../client/stepWise.js"
import { AuthStore } from "./AuthStore.js"
import { DocStore } from "./DocStore.js"
import { OrgStore } from "./OrgStore.js"
import { RunbookStore } from "./Runbook.js"
import { TaskStore } from "./Tasks.js"
import { UploadStore } from "./Upload.js"
import { WorkflowStore } from "./Workflow.js"
import { WorkspaceCtx } from "./WorkspaceCtx.js"


export class RootStore {
    docs: DocStore
    runbooks: RunbookStore
    workflows: WorkflowStore
    tasks: TaskStore
    uploads: UploadStore
    workspaceCtx: WorkspaceCtx
    auth: AuthStore
    orgs: OrgStore

    constructor(readonly sw: StepWise) {
        this.docs = new DocStore(this.sw)
        this.auth = new AuthStore(this.sw)
        this.workflows = new WorkflowStore(this.sw)
        this.tasks = new TaskStore(this.sw)
        this.runbooks = new RunbookStore(this.sw, this.workflows, this.docs)
        this.uploads = new UploadStore(this.sw)
        this.workspaceCtx = new WorkspaceCtx(this.runbooks, this.workflows)
        this.orgs = new OrgStore(this.sw)
    }

    init() {
        this.auth.init()
    }
}