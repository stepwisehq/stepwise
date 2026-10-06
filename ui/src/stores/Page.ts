import { action, computed, observable, runInAction } from "mobx"

import { StepWiseClient } from "../client"
import { DocRef, DocStore } from "./DocStore"
import { PageDto, RunbookExecutionDto, PagePublicationDto, RunStatus, WorkflowRef } from "@/client"
import { WorkflowLoadedEvt, WorkflowStore } from "./Workflow"
import { Workflow } from "./WorkflowDefinition"
import { createUseStore } from "./util"
import { IUser } from "./AuthStore"
import { User } from "./UserStore"

export enum PageMoveOp {
    InsertInto = "InsertInto",
    InsertAfter = "InsertAfter",
    InsertBefore = "InsertBefore",
}

export class PageStore {
    @observable accessor pages: Page[] = []
    @observable accessor byId: Map<string, Page> = new Map

    @observable accessor selected: Nullable<Page> = null

    constructor(readonly sw: StepWiseClient, readonly workflows: WorkflowStore, readonly docs: DocStore) {
        this.workflows.onDidChangeMode(this.handleWorkflowLoaded.bind(this))
    }

    @computed get pageRoots() {
        return this.pages.filter(r => !r.parent)
    }

    workflowFor(page: IPage): Nullable<Workflow> {
        return page.workflowRef ? this.workflows.getByRef(page.workflowRef) : null
    }

    async create(org: number, workspace: number, isRunbook: boolean, name?: string, parent?: Page) {
        const page = (await this.sw.pageCreate({ orgId: org, workspaceId: workspace, pageCreateDto: {
            name: name ?? (isRunbook ? "Untitled Runbook" : "Untitled Document"),
            parentId: parent?.id,
            isRunbook,
        } })).data
        return this.add(page)
    }

    @action add(...pages: IPage[]) {
        const newPages: Page[] = []

        pages.forEach(r => {
            const oldPage = this.byId.get(r.id)
            oldPage?.fromSpec(r)
            const page = oldPage ?? new Page(this, r)

            this.byId.set(r.id, page)
            if (!oldPage) this.pages.push(page)
            newPages.push(page)

            // Find parent
            if (r.parentId && this.byId.has(r.parentId)) {
                const parent = this.byId.get(r.parentId)!
                parent.addChild(page)
                page.parent = parent
            }

            // Find children
            this.pages.filter(r => r.parent && r.parent === page.id).forEach(r => {
                page.addChild(r)
            })
        })

        this.sort()

        return newPages
    }

    @action remove(page: Page) {
        if (page.parent instanceof Page) page.parent.removeChild(page)
        this.byId.delete(page.id)
        this.pages.splice(this.pages.indexOf(page), 1)
    }

    @action setSelected(page: Page) {
        this.selected = page
    }

    async search(org: number, query: string, abortSignal?: AbortSignal) {
        return (await this.sw.pageSearch({ orgId: org, search: query }, { signal: abortSignal })).data
    }

    async load(org: number) {
        const pages = (await this.sw.pageListByOrg({ orgId: org })).data
        runInAction(() => {
            this.pages.forEach(oldRB => {
                if (!pages.find(newRB => oldRB.id == newRB.id)) this.remove(oldRB)
            })
            this.add(...pages)
        })
    }

    @action clear() {
        this.pages = []
        this.byId.clear()
    }

    async loadRunbookExecutions(page: Page) {
        const executions = (await this.sw.runbookExecutionList({ orgId: page.orgId, pageId: page.id })).data
        page.executions = executions.map(e => new RunbookExecution(e))
    }

    async loadRunbookExecution(org: number, id: string) {
        const resp = (await this.sw.runbookExecutionGet({ orgId: org, executionId: id })).data
        return new RunbookExecution(resp)
    }

    async save(page: Page) {
        await this.sw.pageUpdate({ orgId: page.orgId, pageId: page.id, pageUpdateDto: {name: page.name} })
    }

    async delete(page: Page) {
        await this.sw.pageDelete({ orgId: page.orgId, pageId: page.id })
        this.remove(page)
    }

    async publish(page: Page) {
        const publication = (await this.sw.pagePublish({ orgId: page.orgId, pageId: page.id })).data
        runInAction(() => page.currentPublication = publication)
        return publication
    }

    async executeRunbook(page: Page) {
        const ex = (await this.sw.pageExecute({ orgId: page.orgId, pageId: page.id })).data
        return new RunbookExecution(ex)
    }

    async loadById(orgId: number, id: string) {
        const pageDto = (await this.sw.pageGet({ orgId, pageId: id })).data
        this.add(pageDto)
        return this.byId.get(pageDto.id)!
    }

    async movePage(page: Page, target: Page, operation: PageMoveOp) {
        const dto = {
            targetId: target.id,
            operation
        }
        const updated = (await this.sw.pageMove({ orgId: page.orgId, pageId: page.id, pageMoveDto: dto })).data

        runInAction(() => {
            page.update({rank: updated.rank})
            switch (operation) {
            case PageMoveOp.InsertInto:
                target.addChild(page)
                break
            case PageMoveOp.InsertBefore:
            case PageMoveOp.InsertAfter:
                if (page.parent instanceof Page) page.parent.removeChild(page)
                if (target.parent instanceof Page) target.parent.addChild(page)
                break
            }
            this.sort()
        })
    }

    handleWorkflowLoaded({detail: workflow}: WorkflowLoadedEvt) {
        const page = this.pages.find(r => r.workflowRef?.id === workflow.ref!.id)
        if (!page) return
        // page.workflow = workflow
    }

    @action private sort() {
        this.pages.sort((a, b) => {
            return a.rankKey.localeCompare(b.rankKey)
        })
    }
}
export const [PageCtx, usePageCtx] = createUseStore(PageStore)

export type IPage = PageDto

export class Page {
    @observable accessor id!: string
    @observable accessor orgId!: number
    @observable accessor workspaceId!: number
    @observable accessor name!: string
    @observable accessor docId!: string
    @observable accessor doc!: DocRef
    @observable accessor workflowRef: WorkflowRef | undefined
    @observable accessor currentPublication: PagePublicationDto | undefined
    @observable accessor isRunbook = false
    @observable accessor rank!: string
    @observable accessor executions: RunbookExecution[] = []

    @observable accessor parent: Nullable<Page | string> = null
    @observable private accessor _children: Page[] = []

    static MimeType = 'sw/page'

    @computed get children() {
        return this._children.slice().sort((a, b) => a.rankKey.localeCompare(b.rankKey))
    }

    @computed get depth() {
        return this.ancestors.length
    }

    @computed get subTreeDepth() {
        let maxDepth = 0
        this.children.forEach(c => {
            const cDepth = c.subTreeDepth + 1
            if (cDepth > maxDepth) maxDepth = cDepth
        })
        return maxDepth
    }

    @computed get ancestors() {
        const ancestors: Page[] = []
        let parent: Page | string | null = this
        while (parent = parent.parent) {
            if (parent instanceof Page) ancestors.push(parent)
            else break
        }
        return ancestors
    }

    constructor(readonly store: PageStore, spec: IPage) {
        this.fromSpec(spec)
    }

    @computed get rankKey() {
        const parentPart = this.parent instanceof Page ? `${this.parent.id}` : ""
        return `${parentPart}${this.rank}`
    }

    @computed get workingDoc(): DocRef {
        return {id: this.docId, orgId: this.orgId}
    }

    @computed get publishedDoc(): DocRef | null {
        const doc = this.currentPublication?.doc
        return doc ? {id: doc.id, version: doc.version, orgId: this.orgId} : null
    }

    @computed get prevousSibling(): Page | null {
        const siblings = this.parent instanceof Page ? this.parent.children : this.store.pageRoots
        const myIndex = siblings.indexOf(this)
        return myIndex > 0 ? siblings[myIndex - 1] : null
    }

    @computed get nextSibling(): Page | null {
        const siblings = this.parent instanceof Page ? this.parent.children : this.store.pageRoots
        const myIndex = siblings.indexOf(this)
        return myIndex >= 0 ? siblings[myIndex + 1] ?? null : null
    }

    @action addChild(child: Page) {
        if (child.parent instanceof Page) child.parent.removeChild(child)
        if (!this._children.includes(child)) this._children.push(child)
        child.parent = this
    }

    @action removeChild(child: Page) {
        const childIndex = this._children.indexOf(child)
        if (childIndex >= 0)
            this._children.splice(childIndex, 1)
        child.parent = null
    }

    @action fromSpec(spec: IPage) {
        this.id = spec.id
        this.parent = spec.parentId ?? null
        this.orgId = spec.orgId
        this.workspaceId = spec.workspaceId
        this.name = spec.name!
        this.docId = spec.docId
        this.doc = this.workingDoc
        this.workflowRef = spec.workflowRef
        this.currentPublication = spec.currentPublication
        this.isRunbook = spec.isRunbook
        this.rank = spec.rank!
    }

    toSpec(): IPage {
        return {
            id: this.id,
            parentId: this.parent instanceof Page ? this.parent.id : this.parent ?? undefined,
            orgId: this.orgId,
            workspaceId: this.workspaceId,
            name: this.name,
            docId: this.docId,
            workflowRef: this.workflowRef,
            currentPublication: this.currentPublication,
            isRunbook: this.isRunbook,
            rank: this.rank,
        }
    }

    @action update(data: Partial<Page>) {
        data.name && (this.name = data.name!)
        data.rank && (this.rank = data.rank!)
    }
}

export type IRunbookExecution = RunbookExecutionDto

export class RunbookExecution {
    @observable accessor id!: string
    @observable accessor orgId!: number
    @observable accessor author!: User
    @observable accessor pageId!: string
    @observable accessor publicationId!: string
    @observable accessor executionStatus!: RunStatus
    @observable accessor workflowRef!: WorkflowRef
    @observable accessor doc!: DocRef
    @observable accessor docId!: string
    @observable accessor docVersion!: number
    @observable accessor executionId!: string
    @observable accessor createdAt!: Date
    @observable accessor updatedAt: Date | undefined

    constructor(spec: IRunbookExecution) {
        this.fromSpec(spec)
        this.author = new User(spec.author)
    }

    @action fromSpec(spec: IRunbookExecution) {
        Object.assign(this, spec)
        this.doc = { id: this.docId, version: this.docVersion, orgId: this.orgId}
    }

    toSpec(): IRunbookExecution {
        return Object.assign({}, this)
    }
}

export interface IStep {
    label: string
    description: string
    symbol: string
    selected: boolean
}

export class Step {
    @observable accessor label!: string
    @observable accessor description: Nullable<string> = null
    @observable accessor symbol!: string

    selected: boolean = false

    constructor(spec: IStep) {
        this.fromSpec(spec)
    }

    @action fromSpec(spec: IStep) {
        Object.assign(this, spec)
    }
}
