import type { Meta, StoryObj } from '@storybook/react'

import {RunbookActivityList } from './RunbookActivityList'

import { RootStore } from '@/stores/Root'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'
import { OrgCtx } from '@/stores/OrgCtx'
import { createMemoryRouter } from 'react-router-dom'
import { RunbookExecution } from '@/stores/Page'
import { ExecutionStatus } from '@/stores/WorkflowDefinition'
import { StoryClient } from '@/stories/StoryClient'
import { WorkspaceContext } from '@/contexts'
import { MemoryRouter } from 'react-router-dom'


const rootStore = new RootStore(StoryClient, createMemoryRouter([{}]))
const orgCtx = new OrgCtx(rootStore.auth, rootStore.orgs)
orgCtx.orgId = 1
rootStore.workspaceCtx.setMode(WorkspaceMode.Write)

rootStore.pages.add(
    {orgId: 1, workspaceId: 1, id: '1', name: 'Foo', rank: '1', docId: "1", workflowRef: {id: 'foo', revision: 0}, isRunbook: true},
    {orgId: 1, workspaceId: 1, id: '2', name: 'Bar', rank: '2', docId: "2", workflowRef: {id: 'foo', revision: 0}, isRunbook: true},
)

const statuses = [ExecutionStatus.Running, ExecutionStatus.Succeeded, ExecutionStatus.Failed]
const executions = Array.from({length: 12}, (_, index) => new RunbookExecution({
    id: `execution-${String(index + 1).padStart(2, '0')}`,
    orgId: 1,
    author: {orgId: 1, userName: 'demo'},
    docId: `document-${String(index + 1).padStart(2, '0')}`,
    docVersion: 1,
    executionId: `workflow-${String(index + 1).padStart(2, '0')}`,
    pageId: 'a',
    publicationId: 'publication',
    workflowRef: {id: 'workflow', revision: 1},
    createdAt: new Date(`2026-09-22T${String(14 + Math.floor(index / 6)).padStart(2, '0')}:${String(index % 6 * 10).padStart(2, '0')}:00Z`),
    updatedAt: new Date('2026-09-22T16:00:00Z'),
    executionStatus: statuses[index % statuses.length],
} as any))

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/RunbookActivityList',
    component: RunbookActivityList,
    tags: ['autodocs'],
    decorators: [
        (Story) => <MemoryRouter><Story/></MemoryRouter>,
        (Story) => (
            <WorkspaceContext.Provider value={rootStore.workspaceCtx}>
                <Story/>
            </WorkspaceContext.Provider>
        ),
    ],
} satisfies Meta<typeof RunbookActivityList>

export default meta
type Story = StoryObj<typeof meta>

export const Default = {
    render: () => (<div style={{height: 300, overflow: 'hidden'}}>
        <RunbookActivityList executions={executions}/>
    </div>)
}
