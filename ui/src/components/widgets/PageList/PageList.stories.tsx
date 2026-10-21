import type { Meta, StoryObj } from '@storybook/react'
import { expect, spyOn, userEvent, waitFor, within } from 'storybook/test'
import { useState } from 'react'
import { runInAction } from 'mobx'
import { MemoryRouter, createMemoryRouter } from 'react-router-dom'

import { PageList, DragPreview } from './PageList'
import { OrgContext, RootContext, WorkspaceContext } from '@/contexts'
import { RootStore } from '@/stores/Root'
import { WorkspaceCtx, WorkspaceMode } from '@/stores/WorkspaceCtx'
import { StepWiseClient } from '@/client'
import { Page, PageMoveOp } from '@/stores/Page'
import { SwButton } from '@/components/Button'

const formatRank = (rank: number) => rank.toFixed(6).padStart(16, '0')
const hierarchy = [
    {orgId: 1, workspaceId: 1, id: 'operations', name: 'Operations', rank: formatRank(1000), docId: '1', isRunbook: false},
    {orgId: 1, parentId: 'operations', workspaceId: 1, id: 'deploy', name: 'Deploy service', rank: formatRank(1000), docId: '2', workflowRef: {id: 'deploy', revision: 1}, isRunbook: true},
    {orgId: 1, parentId: 'deploy', workspaceId: 1, id: 'verify-deployment', name: 'Verify deployment', rank: formatRank(1000), docId: '3', workflowRef: {id: 'verify-deployment', revision: 1}, isRunbook: true},
    {orgId: 1, parentId: 'operations', workspaceId: 1, id: 'rollback', name: 'Roll back service', rank: formatRank(2000), docId: '4', workflowRef: {id: 'rollback', revision: 1}, isRunbook: true},
    {orgId: 1, workspaceId: 1, id: 'incident', name: 'Incident response', rank: formatRank(2000), docId: '5', workflowRef: {id: 'incident', revision: 1}, isRunbook: true},
    {orgId: 1, parentId: 'incident', workspaceId: 1, id: 'triage', name: 'Triage incident', rank: formatRank(1000), docId: '6', workflowRef: {id: 'triage', revision: 1}, isRunbook: true},
    {orgId: 1, parentId: 'triage', workspaceId: 1, id: 'notify', name: 'Notify stakeholders', rank: formatRank(1000), docId: '7', isRunbook: false},
    {orgId: 1, workspaceId: 1, id: 'maintenance', name: 'Maintenance', rank: formatRank(3000), docId: '8', isRunbook: false},
    {orgId: 1, workspaceId: 1, id: 'release', name: 'Release checklist', rank: formatRank(4000), docId: '9', workflowRef: {id: 'release', revision: 1}, isRunbook: true},
    {orgId: 1, parentId: 'release', workspaceId: 1, id: 'validate-release', name: 'Validate release', rank: formatRank(1000), docId: '10', isRunbook: false},
]

type InitialHierarchy = 'preloaded' | 'empty' | 'deep-link'

function createFixture(initial: InitialHierarchy) {
    const client = new StepWiseClient(location.origin, {fetch: movePage})
    const root = new RootStore(client, createMemoryRouter([{path: '*', element: null}]))
    runInAction(() => { root.orgCtx.orgId = 1 })
    root.workspaceCtx.setActiveWorkspace(1)
    root.workspaceCtx.setMode(WorkspaceMode.Write)
    root.pages.load = async () => {}
    root.docs.preLoad = async () => {}
    root.workflows.load = async () => undefined

    async function movePage(input: RequestInfo | URL): Promise<Response> {
        const request = input as Request
        const path = new URL(request.url).pathname.split('/')
        const orgId = Number(path[4])
        const pageId = path[6]
        const move = await request.json()
        const source = root.pages.byId.get(pageId)!
        const target = root.pages.byId.get(move.targetId)!
        const targetSiblings = target.parent instanceof Page ? target.parent.children : root.pages.pageRoots
        const siblings = targetSiblings.filter(page => page !== source)
        const targetIndex = siblings.indexOf(target)

        let rank: number
        switch (move.operation) {
        case PageMoveOp.InsertInto: {
            const lastChild = target.children.filter(page => page !== source).at(-1)
            rank = lastChild ? Number(lastChild.rank) + 1000 : 1000
            break
        }
        case PageMoveOp.InsertBefore: {
            const previous = siblings[targetIndex - 1]
            rank = previous ? (Number(previous.rank) + Number(target.rank)) / 2 : Number(target.rank) / 2
            break
        }
        default: {
            const next = siblings[targetIndex + 1]
            rank = next ? (Number(target.rank) + Number(next.rank)) / 2 : Number(target.rank) + 1000
            break
        }
        }

        return new Response(JSON.stringify({...source.toSpec(), orgId, rank: formatRank(rank)}), {
            headers: {'Content-Type': 'application/json'},
        })
    }

    if (initial === 'preloaded') root.pages.add(...hierarchy)
    if (initial === 'deep-link') {
        const [page] = root.pages.add(hierarchy[2])
        root.workspaceCtx.setActivePage(page)
    }
    return root
}

function PageListFixture({initial = 'preloaded'}: {initial?: InitialHierarchy}) {
    const [root] = useState(() => createFixture(initial))
    const [sidebarKey, setSidebarKey] = useState(0)
    const remount = () => setSidebarKey(key => key + 1)
    const changeMode = (mode: WorkspaceMode) => {
        root.workspaceCtx.setMode(mode)
        remount()
    }

    return <MemoryRouter>
        <RootContext.Provider value={root}>
            <WorkspaceContext.Provider value={root.workspaceCtx}>
                <OrgContext.Provider value={root.orgCtx}>
                    <div className="flex max-w-96 flex-col gap-4">
                        <div className="flex flex-wrap gap-2" aria-label="Fixture controls">
                            <SwButton size="sm" onPress={() => root.pages.add(...hierarchy)}>Load hierarchy</SwButton>
                            <SwButton size="sm" onPress={() => root.pages.add({
                                orgId: 1, workspaceId: 1, id: 'schedule', parentId: 'maintenance',
                                name: 'Schedule routine maintenance and verify all service dependencies',
                                rank: formatRank(1000), docId: '11', isRunbook: false,
                            })}>Add maintenance child</SwButton>
                            <SwButton size="sm" onPress={() => root.pages.add({
                                orgId: 1, workspaceId: 1, id: 'new-operation', parentId: 'operations',
                                name: 'New operation', rank: formatRank(3000), docId: '12', isRunbook: false,
                            })}>Add operation</SwButton>
                            <SwButton size="sm" onPress={remount}>Remount sidebar</SwButton>
                            <SwButton size="sm" onPress={() => changeMode(WorkspaceMode.Read)}>Read mode</SwButton>
                            <SwButton size="sm" onPress={() => changeMode(WorkspaceMode.Write)}>Edit mode</SwButton>
                        </div>
                        <PageList key={sidebarKey}/>
                    </div>
                </OrgContext.Provider>
            </WorkspaceContext.Provider>
        </RootContext.Provider>
    </MemoryRouter>
}

const meta = {
    title: 'Widgets/PageList',
    component: PageList,
    tags: ['autodocs'],
    beforeEach: () => {
        // Fresh fixtures need workspace state without the application's background polling.
        const refresh = spyOn(WorkspaceCtx.prototype, 'workflowRefresh').mockResolvedValue(undefined)
        return () => refresh.mockRestore()
    },
} satisfies Meta<typeof PageList>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    render: () => <PageListFixture/>,
    play: async ({canvasElement}) => {
        const canvas = within(canvasElement)
        await expect(await canvas.findByRole('button', {name: /^Collapse Deploy service/})).toBeVisible()
        await expect(canvas.getByText('Verify deployment')).toBeVisible()
        await expect(canvas.getByText('Notify stakeholders')).toBeVisible()

        await userEvent.click(canvas.getByRole('button', {name: /^Collapse Deploy service/}))
        await waitFor(() => expect(canvas.queryByText('Verify deployment')).not.toBeInTheDocument())
        await userEvent.click(canvas.getByRole('button', {name: /^Collapse Operations/}))
        await waitFor(() => expect(canvas.queryByText('Deploy service')).not.toBeInTheDocument())
        await userEvent.click(canvas.getByRole('button', {name: /^Expand Operations/}))
        await expect(await canvas.findByRole('button', {name: /^Expand Deploy service/})).toBeVisible()
        await expect(canvas.queryByText('Verify deployment')).not.toBeInTheDocument()

        for (const name of ['Remount sidebar', 'Read mode', 'Edit mode', 'Read mode']) {
            await userEvent.click(canvas.getByRole('button', {name}))
            await expect(await canvas.findByRole('button', {name: /^Expand Deploy service/})).toBeVisible()
            await expect(canvas.queryByText('Verify deployment')).not.toBeInTheDocument()
        }
        await userEvent.click(canvas.getByRole('button', {name: /^Expand Deploy service/}))
        await expect(await canvas.findByText('Verify deployment')).toBeVisible()
    },
}

const delayedHierarchyPlay: Story['play'] = async ({canvasElement}) => {
    const canvas = within(canvasElement)
    await expect(canvas.queryByText('Verify deployment')).not.toBeInTheDocument()
    await userEvent.click(canvas.getByRole('button', {name: 'Load hierarchy'}))
    await expect(await canvas.findByText('Verify deployment')).toBeVisible()
    await expect(canvas.getByText('Notify stakeholders')).toBeVisible()
    await expect(canvas.getByRole('button', {name: /^Collapse Operations/})).toBeVisible()
    await userEvent.click(canvas.getByRole('button', {name: 'Remount sidebar'}))
    await expect(await canvas.findByText('Verify deployment')).toBeVisible()
}

export const DelayedHierarchy: Story = {
    render: () => <PageListFixture initial="empty"/>,
    play: delayedHierarchyPlay,
}

export const DeepLinkedPage: Story = {
    render: () => <PageListFixture initial="deep-link"/>,
    play: delayedHierarchyPlay,
}

export const NewBranch: Story = {
    render: () => <PageListFixture/>,
    play: async ({canvasElement}) => {
        const canvas = within(canvasElement)
        await userEvent.click(await canvas.findByRole('button', {name: /^Collapse Operations/}))
        await userEvent.click(canvas.getByRole('button', {name: 'Add operation'}))
        await expect(canvas.queryByText('New operation')).not.toBeInTheDocument()
        await userEvent.click(canvas.getByRole('button', {name: 'Add maintenance child'}))
        await expect(await canvas.findByText('Schedule routine maintenance and verify all service dependencies')).toBeVisible()
        await expect(canvas.getByRole('button', {name: /^Collapse Maintenance/})).toBeVisible()
        await userEvent.click(canvas.getByRole('button', {name: 'Remount sidebar'}))
        await expect(await canvas.findByRole('button', {name: /^Expand Operations/})).toBeVisible()
        await expect(canvas.queryByText('New operation')).not.toBeInTheDocument()
        await userEvent.click(canvas.getByRole('button', {name: /^Expand Operations/}))
        await expect(await canvas.findByText('New operation')).toBeVisible()
    },
}

export const DragPreviewItem: Story = {
    render: () => <DragPreview items={[{'text/plain': 'Hello World!'}]}/>,
}
