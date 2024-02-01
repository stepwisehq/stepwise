import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from '@storybook/client-api'

import {RunbookList, DragPreview} from './RunbookList'

import { IconDots, IconEdit } from '@tabler/icons-react'
import { DialogTrigger } from 'react-aria-components'
import { OrgContext, RootContext, WorkspaceContext } from '@/contexts'
import { RootStore } from '@/stores/Root'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'
import { StepWise } from '@/client'
import { OrgCtx } from '@/stores/OrgCtx'
import { MemoryRouter, Route, RouterProvider, Routes, createBrowserRouter, createMemoryRouter } from 'react-router-dom'


const rootStore = new RootStore(new StepWise('http://localhost:5001', 0, {allowInsecureConnection: true}), createMemoryRouter([]))
const orgCtx = new OrgCtx(rootStore.auth, rootStore.orgs)
orgCtx.orgId = 1
rootStore.workspaceCtx.setMode(WorkspaceMode.Write)

rootStore.runbooks.add(
    {orgId: 1, parentId: null, workspaceId: 1, id: '1', name: 'Foo', docId: "1", workflowRef: {id: 'foo', revision: 1}},
    {orgId: 1, parentId: null, workspaceId: 1, id: '2', name: 'Bar', docId: "2", workflowRef: {id: 'bar', revision: 1}},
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