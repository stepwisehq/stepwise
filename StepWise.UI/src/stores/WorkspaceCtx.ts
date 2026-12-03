import { RoutePath } from '@/routePaths'
import { action, computed, observable, reaction, runInAction } from "mobx"
import { Page, RunbookExecution, PageStore } from "./Page"
import { WorkflowStore } from "./Workflow"
import { ExecutionStatus, Workflow } from "./WorkflowDefinition"
import { OrgCtx } from "./OrgCtx"
import { DocRef, DocStore } from "./DocStore"
import { StepWiseEditor } from "./StepWiseEditor"
import { IAppRouter } from "./AppStore"


export enum WorkspaceMode {
    Read = "Read",
    Write = "Write",
    Execute = "Execute"
}

export enum PageView {
    Workflow = "Workflow",
    Page = "Page",
    Insights = "Insights",
    Summary = "Summary"
}

export enum WorkspaceEvent {
    ModeChanged = "ModeChanged"
}

export interface ModeChangedEvt extends CustomEvent<WorkspaceMode> {}

type ModeChangedEvtHandler = (this: any, e: ModeChangedEvt) => void


interface WorkspaceEventTarget extends EventTarget {
    addEventListener(type: WorkspaceEvent.ModeChanged, listener: ModeChangedEvtHandler, options?: AddEventListenerOptions | boolean): void
    removeEventListener(type: WorkspaceEvent.ModeChanged, listener: ModeChangedEvtHandler, options?: AddEventListenerOptions | boolean): void
    addEventListener(type: string, callback: EventListenerOrEventListenerObject | null, options?: AddEventListenerOptions | boolean): void
    removeEventListener(type: string, callback: EventListenerOrEventListenerObject | null, options?: AddEventListenerOptions | boolean): void
}

class WorkspaceEventTarget extends EventTarget {}

export class WorkspaceCtx {
    orgCtx: OrgCtx
    docs: DocStore
    pages: PageStore
    workflows: WorkflowStore
    router: IAppRouter

    @observable accessor mode: WorkspaceMode = WorkspaceMode.Read
    @observable accessor view: PageView = PageView.Page
    @observable accessor activeWorkspaceId: number | null = null
    @observable accessor activePage: Nullable<Page> = null
    @observable accessor activeDoc: Nullable<DocRef> = null
    @observable accessor activeRunbookExecution: Nullable<RunbookExecution> = null
    @observable accessor editor: Nullable<StepWiseEditor> = null
    @observable accessor collapsedPageIds: Set<string> = new Set()

    private eventTarget: WorkspaceEventTarget = new WorkspaceEventTarget

    constructor(orgCtx: OrgCtx, docs: DocStore, pages: PageStore, workflows: WorkflowStore, router: IAppRouter) {
        this.orgCtx = orgCtx
        this.docs = docs
        this.pages = pages
        this.workflows = workflows
        this.router = router
        reaction(() => orgCtx.orgId, () => {
            this.collapsedPageIds.clear()
            this.activeWorkspaceId = null
            this.setActivePage(null)
        })
        this.workflowRefresh()
        // @ts-ignore
        window.workspace = this
    }

    @computed get orgId() {
        const orgId = this.orgCtx.orgId
        if (!orgId) throw new Error("No orgId set")
        return orgId
    }

    @computed get activeWorkflow() {
        const ref = this.mode == WorkspaceMode.Execute
            ? this.activeRunbookExecution?.workflowRef
            : this.mode == WorkspaceMode.Read
                ? this.activePage?.currentPublication?.workflowRef ?? this.activePage?.workflowRef
                : this.activePage?.workflowRef
        return ref ? this.workflows.getByRef(ref) : null
    }

    @computed get expandedPageIds() {
        return this.pages.pages
            .filter(page => page.orgId === this.orgCtx.orgId && page.children.length > 0 && !this.collapsedPageIds.has(page.id))
            .map(page => page.id)
    }

    @action setExpandedPages(expandedIds: Set<string>) {
        for (const page of this.pages.pages) {
            if (page.orgId !== this.orgCtx.orgId || page.children.length === 0) continue
            if (expandedIds.has(page.id)) this.collapsedPageIds.delete(page.id)
            else this.collapsedPageIds.add(page.id)
        }
    }

    async createPage(isRunbook: boolean, parent?: Page, name?: string) {
        const workspaceId = parent?.workspaceId ?? this.activeWorkspaceId
        if (!workspaceId) throw new Error("No active workspace")
        const [page] = await this.pages.create(this.orgId, workspaceId, isRunbook, name, parent)
        this.setActivePage(page, WorkspaceMode.Write)
        this.router.navigate({to: RoutePath.EditPage, params: {org: String(page.orgId), workspace: String(page.workspaceId), page: page.id}})
    }

    @action setActiveWorkspace(workspaceId: number) {
        if (this.activeWorkspaceId === workspaceId) return
        this.activeWorkspaceId = workspaceId
        this.setActivePage(null)
    }

    @action setActiveEditor(editor: Nullable<StepWiseEditor>) {
        this.editor = editor
    }

    @action setActiveDoc(doc: Nullable<DocRef>) {
        this.activeDoc = doc
    }

    @action setActivePage(page: Nullable<Page>, mode = WorkspaceMode.Read) {
        this.activePage = page
        if (page) {
            this.activeWorkspaceId = page.workspaceId
            if (!page.isRunbook) this.view = PageView.Page
        }
        if (mode != WorkspaceMode.Execute) this.activeRunbookExecution = null
        const doc = !page ? null
            : mode == WorkspaceMode.Write ? page.workingDoc
            : mode == WorkspaceMode.Execute ? this.activeRunbookExecution?.doc ?? page.publishedDoc ?? page.workingDoc
            : page.publishedDoc ?? page.workingDoc
        if (doc) this.docs.preLoad(doc)
        this.setActiveDoc(doc)

        const workflowRef = !page ? null
            : mode == WorkspaceMode.Execute ? this.activeRunbookExecution?.workflowRef
            : mode == WorkspaceMode.Read ? page.currentPublication?.workflowRef ?? page.workflowRef
            : page.workflowRef
        if (workflowRef) this.workflows.load(page!.orgId, workflowRef.id, workflowRef.revision)
        this.setMode(mode)
    }

    @action setActiveRunbookExecution(execution: RunbookExecution) {
        this.activeRunbookExecution = execution
        this.docs.preLoad(execution.doc)
        this.setActiveDoc(execution.doc)
        this.workflows.load(execution.orgId, execution.workflowRef.id, execution.workflowRef.revision).then(() => {
            this.workflows.loadExecution(execution.orgId, execution.executionId)
        })
        this.setMode(WorkspaceMode.Execute)
    }

    openRunbookExecution(execution: RunbookExecution) {
        this.setActiveRunbookExecution(execution)
        this.router.navigate({to: RoutePath.Execution, params: {org: String(this.orgId), workspace: String(this.activePage?.workspaceId), execution: execution.id}})
    }

    async deletePage(page: Page) {
        await this.pages.delete(page)
        runInAction(() => {
            if (this.activePage != page) return
            console.log('Setting active page null')
            this.setActivePage(null)
        })
    }

    @action setMode(mode: WorkspaceMode) {
        this.mode = mode
        this.eventTarget.dispatchEvent(new CustomEvent(WorkspaceEvent.ModeChanged, {detail: mode}))
    }

    @action setPageView(view: PageView) {
        this.view = view
    }

    async publishActivePage() {
        if (!this.activePage) return

        await this.pages.publish(this.activePage)
        this.setActivePage(this.activePage, WorkspaceMode.Read)
    }

    @action async loadActiveRunbookExecution(executionId: string) {
        if (this.orgId == null) throw new Error(`Unable to load runbook execution for null org`)

        const orgId = this.orgId
        const workspaceId = this.activeWorkspaceId
        const runbookExecution = await this.pages.loadRunbookExecution(orgId, executionId)
        if (this.orgCtx.orgId != orgId || this.activeWorkspaceId != workspaceId) return

        const page = await this.pages.loadById(orgId, runbookExecution.pageId)
        if (this.orgCtx.orgId != orgId || this.activeWorkspaceId != workspaceId) return

        runInAction(() => {
            this.setActivePage(page, WorkspaceMode.Execute)
            this.setActiveRunbookExecution(runbookExecution)
        })
    }

    async loadActivePage(id: string, mode = WorkspaceMode.Read) {
        if (this.orgId == null) throw new Error(`Unable to load Page for null org`)

        const orgId = this.orgId
        const workspaceId = this.activeWorkspaceId
        const page = await this.pages.loadById(orgId, id)
        if (this.orgCtx.orgId != orgId || this.activeWorkspaceId != workspaceId) return

        this.setActivePage(page, mode)
    }

    async executeRunbook(page: Page) {
        if (!page.isRunbook) return
        const execution = await this.pages.executeRunbook(page)
        this.openRunbookExecution(execution)
    }

    async executeWorkflow(workflow: Workflow) {
        await this.workflows.execute(workflow)
        this.setMode(WorkspaceMode.Execute)
    }

    onDidChangeMode(fn: ModeChangedEvtHandler): () => void {
        this.eventTarget.addEventListener(WorkspaceEvent.ModeChanged, fn)
        return () => this.eventTarget.removeEventListener(WorkspaceEvent.ModeChanged, fn)
    }

    async workflowRefresh() {
        while (true) {
            await new Promise((res, _) => setTimeout(res, 1000))
            if (this.mode != WorkspaceMode.Execute) continue
            const wf = this.activeWorkflow
            if (!wf || wf?.state?.status != ExecutionStatus.Running) continue
            await this.workflows.refreshWorkflow(wf)
        }
    }
}
