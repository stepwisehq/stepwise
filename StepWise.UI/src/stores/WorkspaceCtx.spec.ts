import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { runInAction } from 'mobx'
import { RoutePath } from '@/routePaths'
import { PageDto, RunbookExecutionDto, StepWiseClient } from '@/client'
import { AuthStore } from './AuthStore'
import { DocStore } from './DocStore'
import { OrgCtx } from './OrgCtx'
import { OrgStore } from './OrgStore'
import { PageMoveOp, PageStore, RunbookExecution } from './Page'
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
    const pageGet = vi.fn().mockResolvedValue({data: pageDto})
    const runbookExecutionGet = vi.fn().mockResolvedValue({data: executionDto})
    const pageMove = vi.fn().mockResolvedValue({data: { ...pageDto, rank: '2' }})
    const client = { pageGet, runbookExecutionGet, pageMove } as unknown as StepWiseClient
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
    return { workspace, pages, pageGet, runbookExecutionGet, router, switchOrganization }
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

    it('clears the page, document, and execution when switching workspaces', async () => {
        const { workspace } = createWorkspace()
        await workspace.loadActiveRunbookExecution(executionDto.id)

        workspace.setActiveWorkspace(11)

        expect(activeState(workspace)).toEqual({ ...switchedState, orgId: 1, workspaceId: 11 })
    })

    it('preserves current content when setting the same workspace', async () => {
        const { workspace } = createWorkspace()
        await workspace.loadActiveRunbookExecution(executionDto.id)
        const previous = activeState(workspace)

        workspace.setActiveWorkspace(10)

        expect(activeState(workspace)).toEqual(previous)
    })

    it('clears the selected page when setting it to null', async () => {
        const { workspace } = createWorkspace()
        await workspace.loadActivePage(pageDto.id, WorkspaceMode.Write)

        workspace.setActivePage(null)

        expect(activeState(workspace)).toEqual({ ...switchedState, orgId: 1, workspaceId: 10 })
    })

    it('ignores a page response after switching workspaces', async () => {
        const { workspace, pageGet } = createWorkspace()
        const response = Promise.withResolvers<{data: PageDto}>()
        pageGet.mockReturnValue(response.promise)
        const loading = workspace.loadActivePage(pageDto.id)

        workspace.setActiveWorkspace(11)
        response.resolve({data: pageDto})
        await loading

        expect(activeState(workspace)).toEqual({ ...switchedState, orgId: 1, workspaceId: 11 })
    })

    it.each(['execution', 'page'])('ignores a late execution %s response after switching workspaces', async stage => {
        const { workspace, pageGet, runbookExecutionGet, router } = createWorkspace()
        const response = Promise.withResolvers<{data: PageDto | RunbookExecutionDto}>()
        const requested = Promise.withResolvers<void>()
        const request = stage === 'execution' ? runbookExecutionGet : pageGet
        request.mockImplementation(() => {
            requested.resolve()
            return response.promise
        })
        const loading = workspace.loadActiveRunbookExecution(executionDto.id)
        await requested.promise

        workspace.setActiveWorkspace(11)
        response.resolve({data: stage === 'execution' ? executionDto : pageDto})
        await loading

        expect(activeState(workspace)).toEqual({ ...switchedState, orgId: 1, workspaceId: 11 })
        expect(router.navigate).not.toHaveBeenCalled()
    })

    it('ignores a page response after switching organizations', async () => {
        const { workspace, pageGet, router, switchOrganization } = createWorkspace()
        const response = Promise.withResolvers<{data: PageDto}>()
        pageGet.mockReturnValue(response.promise)
        const loading = workspace.loadActivePage(pageDto.id)

        switchOrganization()
        response.resolve({data: pageDto})
        await loading

        expect(activeState(workspace)).toEqual(switchedState)
        expect(router.navigate).not.toHaveBeenCalled()
    })

    it('restores an execution without navigating while the organization is current', async () => {
        const { workspace, router } = createWorkspace()
        await workspace.loadActiveRunbookExecution(executionDto.id)

        expect(activeState(workspace)).toMatchObject({
            orgId: 1, workspaceId: 10, page: { id: pageDto.id, orgId: 1 },
            doc: { id: pageDto.docId, orgId: 1, version: 1 },
            execution: { id: executionDto.id, orgId: 1 }, mode: WorkspaceMode.Execute,
        })
        expect(router.navigate).not.toHaveBeenCalled()
    })

    it('opens a selected execution and navigates to its workspace route', async () => {
        const { workspace, pages, router } = createWorkspace()
        const [page] = pages.add(pageDto)
        workspace.setActivePage(page)

        workspace.openRunbookExecution(new RunbookExecution(executionDto))

        expect(activeState(workspace)).toMatchObject({
            page: { id: pageDto.id }, execution: { id: executionDto.id }, mode: WorkspaceMode.Execute,
        })
        expect(router.navigate).toHaveBeenCalledExactlyOnceWith({
            to: RoutePath.Execution,
            params: { org: '1', workspace: '10', execution: 'execution-a' },
        })
    })

    it('ignores an execution response before requesting its page after switching organizations', async () => {
        const { workspace, runbookExecutionGet, pageGet, router, switchOrganization } = createWorkspace()
        const response = Promise.withResolvers<{data: RunbookExecutionDto}>()
        runbookExecutionGet.mockReturnValue(response.promise)
        const loading = workspace.loadActiveRunbookExecution(executionDto.id)

        switchOrganization()
        response.resolve({data: executionDto})
        await loading

        expect(activeState(workspace)).toEqual(switchedState)
        expect(pageGet).not.toHaveBeenCalled()
        expect(router.navigate).not.toHaveBeenCalled()
    })

    it('ignores an execution page response after switching organizations', async () => {
        const { workspace, pageGet, router, switchOrganization } = createWorkspace()
        const response = Promise.withResolvers<{data: PageDto}>()
        const requested = Promise.withResolvers<void>()
        pageGet.mockImplementation(() => {
            requested.resolve()
            return response.promise
        })
        const loading = workspace.loadActiveRunbookExecution(executionDto.id)
        await requested.promise

        switchOrganization()
        response.resolve({data: pageDto})
        await loading

        expect(pageGet).toHaveBeenCalledWith({orgId: 1, pageId: pageDto.id})
        expect(activeState(workspace)).toEqual(switchedState)
        expect(router.navigate).not.toHaveBeenCalled()
    })

    const hierarchy: PageDto[] = [
        pageDto,
        { ...pageDto, id: 'child', parentId: pageDto.id },
        { ...pageDto, id: 'grandchild', parentId: 'child' },
        { ...pageDto, id: 'leaf' },
    ]

    it('expands branches for both preloaded and delayed hierarchies after a deep link', async () => {
        const preloaded = createWorkspace()
        preloaded.pages.add(...hierarchy)
        expect(new Set(preloaded.workspace.expandedPageIds)).toEqual(new Set(['child', pageDto.id]))

        const { workspace, pages, pageGet } = createWorkspace()
        expect(workspace.expandedPageIds).toEqual([])
        pageGet.mockResolvedValue({data: hierarchy[2]})
        await workspace.loadActivePage('grandchild')
        expect(workspace.expandedPageIds).toEqual([])

        pages.add(...hierarchy)
        expect(new Set(workspace.expandedPageIds)).toEqual(new Set(preloaded.workspace.expandedPageIds))
        expect(workspace.activePage?.id).toBe('grandchild')
    })

    it('expands a leaf when its first child arrives without reopening a manually collapsed branch', () => {
        const { workspace, pages } = createWorkspace()
        pages.add(...hierarchy)
        workspace.setExpandedPages(new Set(['child']))
        pages.add(
            { ...pageDto, id: 'new-child', parentId: 'leaf' },
            { ...pageDto, id: 'new-descendant', parentId: pageDto.id },
        )

        expect(new Set(workspace.expandedPageIds)).toEqual(new Set(['child', 'leaf']))
    })

    it('preserves a hidden descendant collapse through ancestor toggles and read/edit transitions', () => {
        const { workspace, pages } = createWorkspace()
        pages.add(...hierarchy)
        workspace.setExpandedPages(new Set([pageDto.id]))
        workspace.setExpandedPages(new Set())
        workspace.setMode(WorkspaceMode.Write)
        workspace.setMode(WorkspaceMode.Read)
        workspace.setExpandedPages(new Set([pageDto.id]))

        expect(workspace.expandedPageIds).toEqual([pageDto.id])
        workspace.setExpandedPages(new Set([pageDto.id, 'child']))
        expect(new Set(workspace.expandedPageIds)).toEqual(new Set([pageDto.id, 'child']))
    })

    it('keeps a manual collapse when other pages move and when a branch temporarily becomes a leaf', async () => {
        const { workspace, pages } = createWorkspace()
        pages.add(...hierarchy)
        workspace.setExpandedPages(new Set())
        await pages.movePage(pages.byId.get('leaf')!, pages.byId.get(pageDto.id)!, PageMoveOp.InsertInto)
        expect(workspace.expandedPageIds).not.toContain(pageDto.id)

        const grandchild = pages.byId.get('grandchild')!
        await pages.movePage(grandchild, pages.byId.get('leaf')!, PageMoveOp.InsertInto)
        expect(workspace.expandedPageIds).not.toContain('child')
        expect(workspace.expandedPageIds).toContain('leaf')
        await pages.movePage(grandchild, pages.byId.get('child')!, PageMoveOp.InsertInto)
        expect(workspace.expandedPageIds).not.toContain('child')
        expect(workspace.expandedPageIds).not.toContain(pageDto.id)
    })

    it('resets preferences on organization changes and new sessions and excludes other organizations', () => {
        const { workspace, pages, switchOrganization } = createWorkspace()
        pages.add(...hierarchy,
            { ...pageDto, id: 'other-root', orgId: 2 },
            { ...pageDto, id: 'other-child', orgId: 2, parentId: 'other-root' },
        )
        workspace.setExpandedPages(new Set())
        expect(workspace.expandedPageIds).toEqual([])
        switchOrganization()
        expect(workspace.expandedPageIds).toEqual(['other-root'])
        runInAction(() => { workspace.orgCtx.orgId = 1 })
        expect(new Set(workspace.expandedPageIds)).toEqual(new Set([pageDto.id, 'child']))

        const reloaded = createWorkspace()
        reloaded.pages.add(...hierarchy)
        expect(new Set(reloaded.workspace.expandedPageIds)).toEqual(new Set([pageDto.id, 'child']))
    })
})
