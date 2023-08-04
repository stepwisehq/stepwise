
import {merge, cloneDeep} from 'lodash-es'

import { RootContext } from "@/contexts"
import { observer } from "mobx-react-lite"
import { memo, useContext, useEffect, useState } from "react"
import { TextField } from "../Input/TextField"
import { WorkspaceContext } from "@/contexts"
import validator from '@rjsf/validator-ajv8'
import { SchemaForm } from "@/components/SchemaForm/SchemaForm"
import { WorkspaceMode } from "@/stores/WorkspaceCtx"
import { RJSFSchema, UiSchema } from "@rjsf/utils"
import { Step, TaskStep, StepStatus, StepType } from "@/stores/WorkflowDefinition"
import { createViewModel } from "mobx-utils"
import { Button } from "../Button"
import { SplitGroup } from "../SplitGroup/SplitGroup"
import { ActionButton } from "../ActionButton"
import { Text } from "../Text/Text"
import { AriaButton } from "../AriaButton/AriaButton"
import { toJS } from 'mobx'


const schema: RJSFSchema = {
    type: 'object',
    required: [
        "name",
        "comment"
    ],
    properties: {
        name: {
            type: "string",
            title: "Name"
        },
        comment: {
            type: "string",
            title: "Description"
        },
    }
}

const uiSchema: UiSchema = {
    "ui:submitButtonOptions": {
        norender: true
    }
}


export const StepSettings = observer(() => {
    const rootStore = useContext(RootContext)!
    const {runbooks, workflows, tasks} = rootStore

    const workspaceCtx = useContext(WorkspaceContext)!

    const readOnly = [WorkspaceMode.Execute, WorkspaceMode.Read].includes(workspaceCtx.mode)
    console.log(workspaceCtx.mode, readOnly)

    useEffect(() => {
        tasks.load(1)
    }, [])

    const runbook = workspaceCtx.activeRunbook
    if (!runbook) return <></>
    const workflow = workflows.workflowsByRef.get(workflows.refToKey(runbook.workflowRef))
    const step = workflow?.selectedState
    if (!step) return <></>


    return (
        <div>
            <div className="t text-xl font-semibold">{step.name}</div>
            <TextField
                label="Type"
                value={step.type}
                isDisabled={true}
            />

            <StepSetting step={step} key={step.name} onSubmit={(data) => {
                workflow.updateState(step, data)
                workflows.save(workflow)
            }}/>

            <div className="text-lg font-semibold">Prompts</div>
            {Array.from(step.prompts.entries()).map( ([key, prompt]) => (
                <div className="rounded border border-black p-2">
                    <TextField
                        label="Type"
                        value={prompt.type}
                        isDisabled={true}
                    />
                    <TextField
                        label="Name"
                        value={prompt.name}
                        onChange={e => prompt.name = e}
                        isDisabled={readOnly}
                    />
                    {workspaceCtx.mode == WorkspaceMode.Execute && step.status == StepStatus.Running &&
                    <AriaButton variant="primary" onPress={() => workflows.response(workflow.executionId!, step.name, key, true)}>
                        <Text>Reply</Text>
                    </AriaButton>}
                </div>
            ))}
        </div>
    )
})

interface StepSettingProps extends React.PropsWithoutRef<{}> {
    step: Step
    onSubmit: (data: Partial<Step>) => void
}

export const StepSetting = observer(({step, onSubmit}: StepSettingProps) => {
    if (step.type == StepType.Prompt) return <PromptStepSetting step={step} onSubmit={onSubmit} />
    else if (step.type == StepType.Task) return <TaskStepSettings step={step as TaskStep} onSubmit={onSubmit} />
    else throw new Error("Unknown step type")
})

export const PromptStepSetting = observer(({step, onSubmit}: StepSettingProps) => {
    const [vm] = useState(createViewModel(step))

    const formData = { name: vm.name, comment: vm.comment }
    console.log(formData)

    return <>
        <SchemaForm
            schema={schema}
            uiSchema={uiSchema}
            formData={formData}
            validator={validator}
            onChange={(e, id) => Object.assign(vm, e.formData)}
            onSubmit={({formData}) => {onSubmit(formData)}}>
        </SchemaForm>
        {step.type == "Task" &&
        <StepParameters step={step as TaskStep} />}
        <SplitGroup>
                <div>{vm.isDirty && <Button type="submit">Save</Button>}</div>
                <div>{vm.isDirty && <Button onPress={() => vm.reset()}>Reset</Button>}</div>
        </SplitGroup>
    </>
})

interface TaskStepSettingsProps extends React.PropsWithoutRef<{}> {
    step: TaskStep
    onSubmit: (data: Partial<Step>) => void
}

export const TaskStepSettings = observer(({step, onSubmit}: TaskStepSettingsProps) => {
    const [vm] = useState(createViewModel(step))
    const rootStore = useContext(RootContext)!
    const {runbooks, workflows, tasks} = rootStore

    const task = tasks.tasks.find(t => t.name == step.task)

    if (!task) return <></>

    const stepSchema = merge(cloneDeep(schema), {properties: {parameters: task.inputSchema}})

    const formData = {
        name: vm.name,
        comment: vm.comment,
        parameters: cloneDeep(toJS(vm.parameters))
    }

    return <>
        <SchemaForm
            schema={stepSchema}
            uiSchema={uiSchema}
            formData={formData}
            validator={validator}
            liveOmit={true}
            omitExtraData={true}
            onChange={(e, id) => {
                console.log(e)
                Object.assign(vm, e.formData)
            }}
            onSubmit={({formData}) => {onSubmit(formData)}}
        >
            <SplitGroup>
                <div>{vm.isDirty && <Button type="submit">Save</Button>}</div>
                <div>{vm.isDirty && <Button onPress={() => vm.reset()}>Reset</Button>}</div>
            </SplitGroup>
        </SchemaForm>
    </>
})


interface StepParametersProps extends React.PropsWithoutRef<{}> {
    step: TaskStep
}

export const StepParameters = observer(({step}: StepParametersProps) => {
    const rootStore = useContext(RootContext)!
    const {runbooks, workflows, tasks} = rootStore

    return <>
        {step.task && tasks.tasks.length > 0 && <>
                <div className="text-lg font-semibold">Parameters</div>
                <SchemaForm
                    schema={tasks.tasks[0].inputSchema!}
                    formData={step.parameters}
                    uiSchema={{"ui:submitButtonOptions": {norender: true}}}
                    onChange={(e, id) => Object.assign(step.parameters, e.formData)}
                    validator={validator}
                />
            </>}
    </>
})