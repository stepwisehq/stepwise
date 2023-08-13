import type { Meta, StoryObj } from '@storybook/react'
import { Designer } from '.'
import { useLayoutEffect, useState } from 'react'
import { RootContext, WorkspaceContext } from '@/contexts'
import { RootStore } from '@/stores/Root'
import { StepWise } from '@/client'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'
import { StepType, Workflow } from '@/stores/WorkflowDefinition'


const rootStore = new RootStore(new StepWise('localhost'))
rootStore.workspaceCtx.setMode(WorkspaceMode.Write)

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Designer',
    component: Designer,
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
    ],
    argTypes: {
        workflow: {
            table: {
                disable: true
            }
        }
    }
} satisfies Meta<typeof Designer>

export default meta
type Story = StoryObj<typeof meta>;

const wf = Workflow.FromDefinition('Foo', 0, {id: "abcd", revision: 0}, {
    StartAt: 'Step1',
    States: {
        "Start": {
            Type: StepType.Prompt,
            Next: "Step2",
            Comment: "First step",
            End: false
        },
        "Step2": {
            Type: StepType.Prompt,
            Comment: "Final step",
            End: true
        }
    }
})

export const Default: Story = {
    args: {
        workflow: wf
    },
    decorators: [
        (Story) => (
        <div style={{height: '100vh', minHeight: '100px', overflow: 'hidden'}} >
            <Story/>
        </div>)
    ]
}