import { createStoryRouter } from '@/stories/StoryRouter'
import type { Meta, StoryObj } from '@storybook/react'
import { WorkflowStepEntry } from './WorkflowStep'
import { AbstractStep, StepType } from '@/stores/WorkflowDefinition'
import { WorkspaceContext } from '@/contexts'
import { RootStore } from '@/stores/Root'
import { StoryClient } from '@/stories/StoryClient'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Workflow/StepListItem',
    tags: ['autodocs'],
    decorators: [
        (Story) => {
            const rootStore = new RootStore(StoryClient, createStoryRouter())
            return <WorkspaceContext.Provider value={rootStore.workspaceCtx}>
                <Story/>
            </WorkspaceContext.Provider>
        },
    ],
} satisfies Meta

export default meta
type Story = StoryObj<typeof meta>

export const Default = {
    render: () => {
        return (
        <WorkflowStepEntry
            step={AbstractStep.FromSpec("Step One", {type: StepType.Input, key: "Step One", name: null, end: true, comment: "The first step"})}
            onInsertAfter={(step, next) => {}}>

        </WorkflowStepEntry>
        )},
}
