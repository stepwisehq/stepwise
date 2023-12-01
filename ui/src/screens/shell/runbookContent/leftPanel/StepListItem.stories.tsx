import type { Meta, StoryObj } from '@storybook/react'
import { LegacyTextField } from '../../../../components/Input/TextField'
import { useState } from 'react'
import { WorkflowStepEntry } from './WorkflowStep'
import { AbstractStep, StepType } from '@/stores/WorkflowDefinition'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Workflow/StepListItem',
    component: LegacyTextField,
    tags: ['autodocs'],
} satisfies Meta<typeof LegacyTextField>

export default meta
type Story = StoryObj<typeof meta>

export const Default = {
    render: () => {
        const [value, setValue] = useState('')

        return (
        <WorkflowStepEntry
            step={AbstractStep.FromSpec("Step One", {type: StepType.Prompt, key: "Step One", name: null, end: true, comment: "The first step"})}
            onInsertAfter={(step, next) => {}}>

        </WorkflowStepEntry>
        )},
}
