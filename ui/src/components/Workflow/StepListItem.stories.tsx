import type { Meta, StoryObj } from '@storybook/react'
import { TextField } from '../Input/TextField'
import { FormEvent, useState } from 'react'
import { Button } from '../Button';
import { WorkflowStepEntry } from './WorkflowStep';
import { State, StateType, Workflow } from '@/stores/WorkflowDefinition';


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
  title: 'Workflow/StepListItem',
  component: TextField,
  tags: ['autodocs'],
} satisfies Meta<typeof TextField>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default = {
    render: () => {
    const [value, setValue] = useState('')

    return (
        <WorkflowStepEntry
          step={State.FromDefinitionSpec(new Workflow(), "Step One", {Type: StateType.Prompt, End: true, Comment: "The first step"})}
          onInsertAfter={(step, next) => {}}>

        </WorkflowStepEntry>
    )},
}
