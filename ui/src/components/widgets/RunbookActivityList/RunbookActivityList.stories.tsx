import type { Meta, StoryObj } from '@storybook/react'

import {RunbookActivityList } from './RunbookActivityList'

import { RootStore } from '@/stores/Root'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'
import { OrgCtx } from '@/stores/OrgCtx'
import { createMemoryRouter } from 'react-router-dom'
import { RunbookExecution } from '@/stores/Runbook'
import { ExecutionStatus } from '@/stores/WorkflowDefinition'
import { v4 } from 'uuid'
import { StoryClient, loadStoryClient } from '@/stories/StoryClient'


const rootStore = new RootStore(StoryClient, createMemoryRouter([]))
const orgCtx = new OrgCtx(rootStore.auth, rootStore.orgs)
orgCtx.orgId = 1
rootStore.workspaceCtx.setMode(WorkspaceMode.Write)

rootStore.runbooks.add(
    {orgId: 1, parentId: null, workspaceId: 1, id: '1', name: 'Foo', docId: "1", workflowRef: {id: 'foo', revision: 0}},
    {orgId: 1, parentId: null, workspaceId: 1, id: '2', name: 'Bar', docId: "2", workflowRef: {id: 'foo', revision: 0}},
)

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/RunbookActivityList',
    component: RunbookActivityList,
    tags: ['autodocs'],
    loaders: [loadStoryClient],
    // decorators: [
    //     (Story) => (
    //     <MemoryRouter>
    //         <Routes>
    //             <Route path="/*" element={<Story/>}/>
    //         </Routes>
    //     </MemoryRouter>
    //     ),
    //     (Story) => (
    //   <RootContext.Provider value={rootStore}>
    //   <WorkspaceContext.Provider value={rootStore.workspaceCtx}>
    //     <OrgContext.Provider value={orgCtx}>
    //         <Story/>
    //     </OrgContext.Provider>
    //   </WorkspaceContext.Provider>
    //   </RootContext.Provider>
    //     ),
    // ]
} satisfies Meta<typeof RunbookActivityList>

export default meta
type Story = StoryObj<typeof meta>

export const Default = {
    render: () => (<div style={{height: 300, overflow: 'hidden'}}>
        <RunbookActivityList executions={[
            new RunbookExecution({id: v4(), orgId: 1, author: {orgId: 1, userName: 'foo'}, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Running}),
            new RunbookExecution({id: v4(), orgId: 1, author: {orgId: 1, userName: 'foo'}, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Succeeded}),
            new RunbookExecution({id: v4(), orgId: 1, author: {orgId: 1, userName: 'foo'}, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Failed}),
            new RunbookExecution({id: v4(), orgId: 1, author: {orgId: 1, userName: 'foo'}, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Running}),
            new RunbookExecution({id: v4(), orgId: 1, author: {orgId: 1, userName: 'foo'}, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Succeeded}),
            new RunbookExecution({id: v4(), orgId: 1, author: {orgId: 1, userName: 'foo'}, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Failed}),
            new RunbookExecution({id: v4(), orgId: 1, author: {orgId: 1, userName: 'foo'}, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Running}),
            new RunbookExecution({id: v4(), orgId: 1, author: {orgId: 1, userName: 'foo'}, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Succeeded}),
            new RunbookExecution({id: v4(), orgId: 1, author: {orgId: 1, userName: 'foo'}, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Failed}),
            new RunbookExecution({id: v4(), orgId: 1, author: {orgId: 1, userName: 'foo'}, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Running}),
            new RunbookExecution({id: v4(), orgId: 1, author: {orgId: 1, userName: 'foo'}, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Succeeded}),
            new RunbookExecution({id: v4(), orgId: 1, author: {orgId: 1, userName: 'foo'}, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Failed}),
        ]}/>
    </div>)
}