import type { Meta, StoryObj } from '@storybook/react'
import { useState } from 'react'
import { InputStep, StepType } from '@/stores/WorkflowDefinition'
import { PromptStepSetting } from './PromptStepSettings'
import { ApprovalStepSetting } from './ApprovalStepSettings'

function Editor({approval = false}: {approval?: boolean}) {
    const [step] = useState(() => new InputStep('input', {key: 'input', end: true, type: StepType.Input, name: 'Confirm'}))
    const [isDirty, setIsDirty] = useState(false)
    const [saved, setSaved] = useState('')
    const Settings = approval ? ApprovalStepSetting : PromptStepSetting
    return <>
        <Settings step={step} readonly={false} isDirty={isDirty} setIsDirty={setIsDirty}
            reset={() => setIsDirty(false)} onSubmit={value => setSaved(value.name ?? '')} />
        <output aria-label="Saved name">{saved}</output>
    </>
}

const meta = {title: 'Workflow/Input Settings', component: Editor} satisfies Meta<typeof Editor>
export default meta
type Story = StoryObj<typeof meta>
export const Prompt: Story = {}
export const Approval: Story = {args: {approval: true}}
