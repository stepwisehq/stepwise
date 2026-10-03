import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { runInAction } from 'mobx'
import { PageDto, RunbookExecutionDto, StepWiseClient } from '@/client'
import { AuthStore } from './AuthStore'
import { DocStore } from './DocStore'
import { OrgCtx } from './OrgCtx'
import { OrgStore } from './OrgStore'
import { PageStore } from './Page'
import { WorkflowStore } from './Workflow'
import { WorkspaceCtx, WorkspaceMode } from './WorkspaceCtx'

const pageDto: PageDto = {
    id: 'page-a', name: 'Page A', orgId: 1, workspaceId: 10,
    docId: 'doc-a', rank: '1', isRunbook: false,
}
const executionDto: RunbookExecutionDto = {
    id: 'execution-a', orgId: 1, pageId: pageDto.id, publicationId: 'publication-a',
    author: { id: 'user-a', orgId: 1, userName: 'user@example.com' },
    docId: pageDto.docId, docVersion: 1, executionId: 'workflow-execution-a',
    executionStatus: 'Running', workflowRef: { id: 'workflow-a', revision: 1 },
    createdAt: new Date('2026-10-02T00:00:00Z'),
}

function createWorkspace() {
    const pageGet = vi.fn().mockResolvedValue(pageDto)
    const runbookExecutionGet = vi.fn().mockResolvedValue(executionDto)
    const client = { pageGet, runbookExecutionGet } as unknown as StepWiseClient
    const org = new OrgCtx(new AuthStore(client), new OrgStore(client))
    runInAction(() => { org.orgId = 1 })
    const docs = new DocStore(client)
    vi.spyOn(docs, 'preLoad').mockResolvedValue(undefined)
    const workflows = {
        onDidChangeMode: vi.fn(), load: vi.fn().mockResolvedValue(null), loadExecution: vi.fn(),
    } as unknown as WorkflowStore
    const pages = new PageStore(client, workflows, docs)
    const router = { navigate: vi.fn() }
    const workspace = new WorkspaceCtx(org, docs, pages, workflows, router)
    workspace.setActiveWorkspace(10)

    const switchOrganization = () => {
        runInAction(() => { org.orgId = 2 })
        workspace.setActiveWorkspace(20)
    }
    return { workspace, pageGet, runbookExecutionGet, router, switchOrganization }
}

const activeState = (workspace: WorkspaceCtx) => ({
    orgId: workspace.orgId,
    workspaceId: workspace.activeWorkspaceId,
    page: workspace.activePage,
    doc: workspace.activeDoc,
    execution: workspace.activeRunbookExecution,
    mode: workspace.mode,
})

const switchedState = {
    orgId: 2, workspaceId: 20, page: null, doc: null, execution: null, mode: WorkspaceMode.Read,
}

describe('WorkspaceCtx active loading', () => {
    beforeEach(() => {
        vi.stubGlobal('window', {})
        vi.spyOn(WorkspaceCtx.prototype, 'workflowRefresh').mockResolvedValue(undefined)
    })

    afterEach(() => {
        vi.restoreAllMocks()
        vi.unstubAllGlobals()
    })

    it('loads a page in the requested mode while the organization is current', async () => {
        const { workspace } = createWorkspace()
        await workspace.loadActivePage(pageDto.id, WorkspaceMode.Write)

        expect(activeState(workspace)).toMatchObject({
            orgId: 1, workspaceId: 10, page: { id: pageDto.id, orgId: 1 },
            doc: { id: pageDto.docId, orgId: 1 }, execution: null, mode: WorkspaceMode.Write,
        })
    })

    it('ignores a page response after switching organizations', async () => {
        const { workspace, pageGet, router, switchOrganization } = createWorkspace()
        const response = Promise.withResolvers<PageDto>()
        pageGet.mockReturnValue(response.promise)
        const loading = workspace.loadActivePage(pageDto.id)

        switchOrganization()
        response.resolve(pageDto)
        await loading

        expect(activeState(workspace)).toEqual(switchedState)
        expect(router.navigate).not.toHaveBeenCalled()
    })

    it('loads an execution while the organization is current', async () => {
        const { workspace, router } = createWorkspace()
        await workspace.loadActiveRunbookExecution(executionDto.id)

        expect(activeState(workspace)).toMatchObject({
            orgId: 1, workspaceId: 10, page: { id: pageDto.id, orgId: 1 },
            doc: { id: pageDto.docId, orgId: 1, version: 1 },
            execution: { id: executionDto.id, orgId: 1 }, mode: WorkspaceMode.Execute,
        })
        expect(router.navigate).toHaveBeenCalledWith('/1/10/runbook-execution/execution-a')
    })

    it('ignores an execution response before requesting its page after switching organizations', async () => {
        const { workspace, runbookExecutionGet, pageGet, router, switchOrganization } = createWorkspace()
        const response = Promise.withResolvers<RunbookExecutionDto>()
        runbookExecutionGet.mockReturnValue(response.promise)
        const loading = workspace.loadActiveRunbookExecution(executionDto.id)

        switchOrganization()
        response.resolve(executionDto)
        await loading

        expect(activeState(workspace)).toEqual(switchedState)
        expect(pageGet).not.toHaveBeenCalled()
        expect(router.navigate).not.toHaveBeenCalled()
    })

    it('ignores an execution page response after switching organizations', async () => {
        const { workspace, pageGet, router, switchOrganization } = createWorkspace()
        const response = Promise.withResolvers<PageDto>()
        const requested = Promise.withResolvers<void>()
        pageGet.mockImplementation(() => {
            requested.resolve()
            return response.promise
        })
        const loading = workspace.loadActiveRunbookExecution(executionDto.id)
        await requested.promise

        switchOrganization()
        response.resolve(pageDto)
        await loading

        expect(pageGet).toHaveBeenCalledWith(1, pageDto.id)
        expect(activeState(workspace)).toEqual(switchedState)
        expect(router.navigate).not.toHaveBeenCalled()
    })
})
