import type { Meta, StoryObj } from '@storybook/react'
import { Designer } from '.'
import { useLayoutEffect, useState } from 'react'
import { RootContext, WorkspaceContext } from '@/contexts'
import { RootStore } from '@/stores/Root'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'
import { StepType, Workflow } from '@/stores/WorkflowDefinition'
import { createMemoryRouter } from 'react-router-dom'
import { StoryClient, loadStoryClient } from '@/stories/StoryClient'


const rootStore = new RootStore(StoryClient, createMemoryRouter([]))
rootStore.workspaceCtx.setMode(WorkspaceMode.Write)

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Designer',
    component: Designer,
    tags: ['autodocs'],
    loaders: [loadStoryClient],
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
type Story = StoryObj<typeof meta>

const wf = Workflow.FromDefinition('Foo', 0, {id: "abcd", revision: 0}, {
    startAt: 'Step1',
    steps: {
        "Start": {
            type: StepType.Input,
            key: 'Start',
            name: "Start",
            next: "Step2",
            comment: "First step",
            end: false
        },
        "Step2": {
            type: StepType.Input,
            key: 'Step2',
            name: 'Step2',
            comment: "Final step",
            end: true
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