import type { Meta, StoryObj } from '@storybook/react'
import { LegacyTextField } from '../Input/TextField'
import { useState } from 'react'
import { WorkflowStepEntry } from './WorkflowStep'
import { Step, StepType } from '@/stores/WorkflowDefinition'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Workflow/StepListItem',
    component: LegacyTextField,
    tags: ['autodocs'],
} satisfies Meta<typeof LegacyTextField>

export default meta
type Story = StoryObj<typeof meta>;

export const Default = {
    render: () => {
        const [value, setValue] = useState('')

        return (
        <WorkflowStepEntry
            step={Step.FromSpec("Step One", {type: StepType.Prompt, end: true, comment: "The first step"})}
            onInsertAfter={(step, next) => {}}>

        </WorkflowStepEntry>
        )},
}
