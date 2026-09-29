import type { Meta, StoryObj } from '@storybook/react'
import { Editor } from '.'
import { useLayoutEffect } from 'react'
import { RootContext, WorkspaceContext } from '@/contexts'
import { RootStore } from '@/stores/Root'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'
import { createMemoryRouter } from 'react-router-dom'
import { StoryClient } from '@/stories/StoryClient'


const router = createMemoryRouter([{}])

const rootStore = new RootStore(StoryClient, router)
rootStore.orgCtx.orgId = 1
StoryClient.xSwOrgId = 1
rootStore.workspaceCtx.setMode(WorkspaceMode.Write)

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Editor',
    component: Editor,
    tags: ['autodocs'],
    parameters: {
        layout: 'fullscreen'
    },
    decorators: [
        (Story) => (
      <RootContext.Provider value={rootStore}>
      <WorkspaceContext.Provider value={rootStore.workspaceCtx}>
        <Story/>
      </WorkspaceContext.Provider>
      </RootContext.Provider>
        ),
        (Story) => {

            useLayoutEffect(() => {
                const style = document.body.style
                style.overflow = 'hidden'
                style.height = '100vh'
                style.width = '100vw'
            }, [])

            return <div className="h-screen w-screen overflow-hidden"><Story/></div>
        }
    ]
} satisfies Meta<typeof Editor>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    args: {
        doc: {id: "00000000-0000-0000-0000-000000000001", version: 0, orgId: 1, content: '<b>Foo</b>'},
        collaborative: false,
    },

    decorators: [
        (Story) => (
        <div style={{height: '100vh', minHeight: '100px', overflow: 'hidden'}} >
            <Story/>
        </div>)
    ],
}
