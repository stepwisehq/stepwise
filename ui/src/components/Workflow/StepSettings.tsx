
import {merge, cloneDeep, isEqual} from 'lodash-es'

import {diff} from 'deep-diff'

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
import { action, runInAction, toJS } from 'mobx'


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

const PromptSchema: RJSFSchema = {
    title: "Prompts",
    type: "array",
    items: {
        type: 'object',
        anyOf: [
            {
                title: "Approval",
                type: "object",
                properties: {
                    name: { type: "string" },
                },
            },
            {
                title: "Boolean",
                type: "object",
                properties: {
                    name: { type: "string" },
                    default: { type: "boolean" },
                }
            }
        ]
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
            <div className="t text-2xl font-semibold">{step.name}</div>
            <TextField
                label="Type"
                value={step.type}
                isDisabled={true}
            />

            <StepSetting step={step} key={step.name} onSubmit={(newStep) => {
                workflow.updateStep(step, newStep)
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
    onSubmit: (data: Step) => void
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
            onChange={(e, id) => {
                console.log("change", e.formData)
                Object.assign(vm, e.formData)
            }}
            onSubmit={({formData}) => {
                onSubmit(vm)
            }}>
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
    onSubmit: (data: Step) => void
}

export const TaskStepSettings = observer(({step, onSubmit}: TaskStepSettingsProps) => {
    const [isDirty, setIsDirty] = useState(false)
    const [originalStep] = useState(step.toDefinition())
    const [vm, setVm] = useState(new TaskStep(step.name, originalStep))

    const rootStore = useContext(RootContext)!
    const {runbooks, workflows, tasks} = rootStore

    const task = tasks.tasks.find(t => t.name == step.task)

    if (!task) return <></>

    const stepSchema = merge(cloneDeep(schema),
        {
            properties: {
                parameters: task.inputSchema,
                prompts: cloneDeep(PromptSchema)
            }
    })

    console.log("Step schema", stepSchema)

    const formData = {
        name: vm.name,
        comment: vm.comment,
        parameters: cloneDeep(toJS(vm.parameters)),
        prompts: [...vm.prompts.values()]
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
                console.log(id)
                console.time("Update")
                const diffs = diff(formData, e.formData)
                updateTaskStep(vm, e.formData)
                if (diffs) setIsDirty(true)
                console.timeEnd("Update")
            }}
            onSubmit={({formData}) => {
                onSubmit(vm)
                setIsDirty(false)
            }}
        >
            <SplitGroup>
                <div>{isDirty && <Button type="submit">Save</Button>}</div>
                <div>{isDirty && <Button onPress={() => {
                    setVm(new TaskStep(step.name, originalStep))
                    setIsDirty(false)
                }}>Reset</Button>}</div>
            </SplitGroup>
        </SchemaForm>
    </>
})

function updateTaskStep(step: TaskStep, data: any) {
    console.log("Update task")
    runInAction(() => {
        step.name = data.name
        step.comment = data.comment
        merge(step.parameters, data.parameters)

        for (const [key, prompt] of step.prompts.entries()) {
            if (data.prompts.some((p: any) => p.name == key))
                step.prompts.delete(key)
        }

        for (const dataPrompt of data.prompts) {
            const prompt = step.prompts.get(dataPrompt.name)
            if (prompt) prompt.updateFromSpec(dataPrompt)
            else step.addPrompt(dataPrompt.name, dataPrompt)
        }
    })
}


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