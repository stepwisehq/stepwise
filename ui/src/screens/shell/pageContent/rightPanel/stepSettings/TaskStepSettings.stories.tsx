import type { Meta, StoryObj } from '@storybook/react'
import { useState } from 'react'
import { observer } from 'mobx-react-lite'
import { StepWiseClient } from '@/client'
import { TaskContext, TaskStore } from '@/stores/Tasks'
import { TaskStep, StepType, ITaskStep } from '@/stores/WorkflowDefinition'
import httpRequestSchema from '@/components/SchemaForm/fixtures/http-request.json'
import { TaskStepSettings } from './TaskStepSettings'

const initialStep: ITaskStep = {
    key: 'request',
    end: true,
    type: StepType.Task,
    name: 'Request',
    task: 'HttpReq',
    parameters: {method: 'GET', url: 'https://example.com', headers: {Accept: ['application/json']}},
}

const Editor = observer(({readonly = false, parameters = initialStep.parameters}: {readonly?: boolean, parameters?: object}) => {
    const [tasks] = useState(() => {
        const store = new TaskStore(new StepWiseClient('http://localhost', 1))
        store.add({name: 'HttpReq', propSchema: JSON.stringify(httpRequestSchema)})
        return store
    })
    const [step, setStep] = useState(() => new TaskStep('request', structuredClone({...initialStep, parameters})))
    const [isDirty, setIsDirty] = useState(false)
    const [saved, setSaved] = useState<ITaskStep>()
    return <TaskContext.Provider value={tasks}>
        <TaskStepSettings step={step} readonly={readonly} isDirty={isDirty} setIsDirty={setIsDirty}
            reset={() => {setStep(new TaskStep('request', structuredClone({...initialStep, parameters}))); setIsDirty(false)}}
            onSubmit={value => setSaved(value.toDefinition() as ITaskStep)} />
        {saved && <button onClick={() => {setStep(new TaskStep('request', structuredClone(saved))); setIsDirty(false)}}>Reopen saved</button>}
        <output aria-label="Current parameters">{JSON.stringify(step.parameters)}</output>
        <output aria-label="Saved step">{JSON.stringify(saved)}</output>
    </TaskContext.Provider>
})

const meta = {title: 'Workflow/Task Settings', component: Editor} satisfies Meta<typeof Editor>
export default meta
type Story = StoryObj<typeof meta>
export const HttpRequest: Story = {}
export const ReadonlyHttpRequest: Story = {args: {readonly: true}}

export const DefaultsAndExpressions: Story = {args: {parameters: {url: "$.Target"}}}
