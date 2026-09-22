import type { Meta, StoryObj } from '@storybook/react'

import {RunbookList, DragPreview} from './RunbookList'
import { OrgContext, RootContext, WorkspaceContext } from '@/contexts'
import { RootStore } from '@/stores/Root'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'
import { OrgCtx } from '@/stores/OrgCtx'
import { MemoryRouter, Route, Routes, createMemoryRouter } from 'react-router-dom'
import { StepWiseClient } from '@/client'
import { Runbook, RunbookMoveOp } from '@/stores/Runbook'

const formatRank = (rank: number) => rank.toFixed(6).padStart(16, '0')

const storyClient = new StepWiseClient(location.origin, 0, {allowInsecureConnection: true})
let rootStore: RootStore

storyClient.runbookMove = async (orgId, runbookId, move) => {
    const source = rootStore.runbooks.byId.get(runbookId)!
    const target = rootStore.runbooks.byId.get(move.targetId)!
    const targetSiblings = target.parent instanceof Runbook
        ? target.parent.children
        : rootStore.runbooks.runbookRoots
    const siblings = targetSiblings.filter(runbook => runbook !== source)
    const targetIndex = siblings.indexOf(target)

    let rank: number
    switch (move.operation) {
    case RunbookMoveOp.InsertInto: {
        const lastChild = target.children.filter(runbook => runbook !== source).at(-1)
        rank = lastChild ? Number(lastChild.rank) + 1000 : 1000
        break
    }
    case RunbookMoveOp.InsertBefore: {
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

    return {
        ...source.toSpec(),
        parentId: source.parent instanceof Runbook ? source.parent.id : '',
        name: source.name,
        orgId,
        rank: formatRank(rank),
    }
}

rootStore = new RootStore(storyClient, createMemoryRouter([{}]))
const orgCtx = new OrgCtx(rootStore.auth, rootStore.orgs)
orgCtx.orgId = 1
rootStore.workspaceCtx.setMode(WorkspaceMode.Write)
rootStore.runbooks.load = async () => {}
rootStore.docs.preLoad = async () => {}
rootStore.workflows.load = async () => undefined

rootStore.runbooks.add(
    {orgId: 1, parentId: null, workspaceId: 1, id: 'operations', name: 'Operations', rank: formatRank(1000), docId: '1', workflowRef: {id: 'operations', revision: 1}},
    {orgId: 1, parentId: 'operations', workspaceId: 1, id: 'deploy', name: 'Deploy service', rank: formatRank(1000), docId: '2', workflowRef: {id: 'deploy', revision: 1}},
    {orgId: 1, parentId: 'deploy', workspaceId: 1, id: 'verify-deployment', name: 'Verify deployment', rank: formatRank(1000), docId: '3', workflowRef: {id: 'verify-deployment', revision: 1}},
    {orgId: 1, parentId: 'operations', workspaceId: 1, id: 'rollback', name: 'Roll back service', rank: formatRank(2000), docId: '4', workflowRef: {id: 'rollback', revision: 1}},
    {orgId: 1, parentId: null, workspaceId: 1, id: 'incident', name: 'Incident response', rank: formatRank(2000), docId: '5', workflowRef: {id: 'incident', revision: 1}},
    {orgId: 1, parentId: 'incident', workspaceId: 1, id: 'triage', name: 'Triage incident', rank: formatRank(1000), docId: '6', workflowRef: {id: 'triage', revision: 1}},
    {orgId: 1, parentId: 'triage', workspaceId: 1, id: 'notify', name: 'Notify stakeholders', rank: formatRank(1000), docId: '7', workflowRef: {id: 'notify', revision: 1}},
    {orgId: 1, parentId: null, workspaceId: 1, id: 'maintenance', name: 'Maintenance', rank: formatRank(3000), docId: '8', workflowRef: {id: 'maintenance', revision: 1}},
    {orgId: 1, parentId: null, workspaceId: 1, id: 'release', name: 'Release checklist', rank: formatRank(4000), docId: '9', workflowRef: {id: 'release', revision: 1}},
    {orgId: 1, parentId: 'release', workspaceId: 1, id: 'validate-release', name: 'Validate release', rank: formatRank(1000), docId: '10', workflowRef: {id: 'validate-release', revision: 1}},
)

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/RunbookList',
    component: RunbookList,
    tags: ['autodocs'],
    decorators: [
        (Story) => (
        <MemoryRouter>
            <Routes>
                <Route path="/*" element={<Story/>}/>
            </Routes>
        </MemoryRouter>
        ),
        (Story) => (
      <RootContext.Provider value={rootStore}>
      <WorkspaceContext.Provider value={rootStore.workspaceCtx}>
        <OrgContext.Provider value={orgCtx}>
            <Story/>
        </OrgContext.Provider>
      </WorkspaceContext.Provider>
      </RootContext.Provider>
        ),
    ]
} satisfies Meta<typeof RunbookList>

export default meta
type Story = StoryObj<typeof meta>

export const Default = {
    render: () => (<RunbookList/>)
}

export const DragPreviewItem = {
    render: () => (<DragPreview items={[{"text/plain": "Hello World!"}]}/>)
}
