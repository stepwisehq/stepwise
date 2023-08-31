import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from '@storybook/client-api'

import {RunbookActivityList } from './RunbookActivityList'

import { IconDots, IconEdit } from '@tabler/icons-react'
import { DialogTrigger } from 'react-aria-components'
import { OrgContext, RootContext, WorkspaceContext } from '@/contexts'
import { RootStore } from '@/stores/Root'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'
import { StepWise } from '@/client'
import { OrgCtx } from '@/stores/OrgCtx'
import { MemoryRouter, Route, RouterProvider, Routes, createBrowserRouter } from 'react-router-dom'
import { RunbookExecution } from '@/stores/Runbook'
import { Execution } from '@/stores/Execution'
import { ExecutionStatus } from '@/stores/WorkflowDefinition'
import { v4 } from 'uuid'


const rootStore = new RootStore(new StepWise('http://localhost:5001', {allowInsecureConnection: true}))
const orgCtx = new OrgCtx(rootStore.auth, rootStore.orgs)
orgCtx.orgId = 1
rootStore.workspaceCtx.setMode(WorkspaceMode.Write)

rootStore.runbooks.add(
    {orgId: 1, workspaceId: 1, id: '1', name: 'Foo', docId: "1", workflow: {id: 'foo', revision: 1}},
    {orgId: 1, workspaceId: 1, id: '2', name: 'Bar', docId: "2", workflow: {id: 'bar', revision: 1}},
)

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/RunbookActivityList',
    component: RunbookActivityList,
    tags: ['autodocs'],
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
            new RunbookExecution({id: v4(), orgId: 1, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Running}),
            new RunbookExecution({id: v4(), orgId: 1, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Succeeded}),
            new RunbookExecution({id: v4(), orgId: 1, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Failed}),
            new RunbookExecution({id: v4(), orgId: 1, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Running}),
            new RunbookExecution({id: v4(), orgId: 1, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Succeeded}),
            new RunbookExecution({id: v4(), orgId: 1, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Failed}),
            new RunbookExecution({id: v4(), orgId: 1, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Running}),
            new RunbookExecution({id: v4(), orgId: 1, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Succeeded}),
            new RunbookExecution({id: v4(), orgId: 1, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Failed}),
            new RunbookExecution({id: v4(), orgId: 1, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Running}),
            new RunbookExecution({id: v4(), orgId: 1, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Succeeded}),
            new RunbookExecution({id: v4(), orgId: 1, docId: v4(), docVersion: 1, executionId: 'abcd', runbookId: 'a', createdAt: new Date(), updatedAt: new Date(), executionStatus: ExecutionStatus.Failed}),
        ]}/>
    </div>)
}