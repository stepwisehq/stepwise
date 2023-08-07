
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
import { Step, TaskStep, StepStatus, StepType, Workflow, PromptStep } from "@/stores/WorkflowDefinition"
import { createViewModel } from "mobx-utils"
import { Button } from "../Button"
import { SplitGroup } from "../SplitGroup/SplitGroup"
import { ActionButton } from "../ActionButton"
import { Text } from "../Text/Text"
import { AriaButton } from "../AriaButton/AriaButton"
import { action, runInAction, toJS } from 'mobx'
import { Item, Select } from '../Select/Select'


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


export const WorkflowStepSettings = observer(() => {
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
    const step = workflow?.selectedStep
    if (!step) return <></>


    return <StepSettings step={step} key={step as any} />
})


interface StepSettingProps extends React.PropsWithoutRef<{}> {
    step: Step
}


const StepSettings = observer(({step}: StepSettingProps) => {
    const rootStore = useContext(RootContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const readOnly = [WorkspaceMode.Execute, WorkspaceMode.Read].includes(workspaceCtx.mode)
    const {runbooks, workflows, tasks} = rootStore
    const workflow = step.workflow!

    const [isDirty, setIsDirty] = useState(false)
    const [originalStep] = useState(step.toDefinition())
    const [vm, setVm] = useState(Step.FromSpec(step.name, originalStep, workflow))

    useEffect(() => {
        setVm(Step.FromSpec(step.name, step.toDefinition(), workflow))
    }, [step])

    const reset = () => {
        setVm(Step.FromSpec(step.name, originalStep, workflow))
        setIsDirty(false)
    }

    return (
        <div>
            <div className="t text-2xl font-semibold">{vm.name}</div>
            <TextField
                label="Type"
                value={vm.type}
                isDisabled={true}
            />

            <Select
                selectedKey={vm.type}
                onSelectionChange={(e) => {
                    const newStep = workflow.updateStepType(vm, e as StepType)
                    setVm(Step.FromSpec(newStep.name, newStep.toDefinition(), workflow))
                    setIsDirty(true)
                }}
            >
                <Item id={StepType.Task}>{StepType.Task}</Item>
                <Item id={StepType.Prompt}>{StepType.Prompt}</Item>
                <Item id={StepType.Pass}>{StepType.Pass}</Item>
            </Select>

            <ConcreteStepSettings
                step={vm}
                key={vm as any}
                onSubmit={(newStep) => {
                    workflow.replaceStep(step, newStep)
                    workflows.save(workflow)
                }}
                isDirty={isDirty}
                setIsDirty={setIsDirty}
                reset={reset}
            />

            {/* <div className="text-lg font-semibold">Prompts</div>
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
            ))} */}
        </div>
    )
})

interface ConcreteStepSettingsProps extends React.PropsWithoutRef<{}> {
    step: Step
    onSubmit: (data: Step) => void
    isDirty: boolean
    setIsDirty: (isDirty: boolean) => void
    reset: () => void
}

export const ConcreteStepSettings = observer((props: ConcreteStepSettingsProps) => {
    const {step} = props
    console.log("Concrete step", step)
    if (step instanceof PromptStep) return <PromptStepSetting {...props} />
    else if (step instanceof TaskStep) return <TaskStepSettings {...props} step={step} />
    else throw new Error("Unknown step type")
})

export const PromptStepSetting = observer(({step, onSubmit, reset, isDirty, setIsDirty}: ConcreteStepSettingsProps) => {

    const stepSchema = merge(cloneDeep(schema),
        {
            properties: {
                prompts: cloneDeep(PromptSchema)
            }
        }
    )

    const formData = {
        name: step.name,
        comment: step.comment,
        prompts: [...step.prompts.values()]
    }

    return <>
        <SchemaForm
            schema={stepSchema}
            uiSchema={uiSchema}
            formData={formData}
            validator={validator}
            onChange={(e, id) => {
                console.log(id)
                console.time("Update")
                const diffs = diff(formData, e.formData)
                updateTaskStep(step, e.formData)
                if (diffs) setIsDirty(true)
                console.timeEnd("Update")
            }}
            onSubmit={({formData}) => {
                onSubmit(step)
                setIsDirty(false)
            }}
        >
            <SplitGroup>
                <div>{isDirty && <AriaButton type="submit">Save</AriaButton>}</div>
                <div>{isDirty && <AriaButton onPress={() => reset()}>Reset</AriaButton>}</div>
            </SplitGroup>
        </SchemaForm>

    </>
})


interface TaskStepSettingsProps extends Omit<ConcreteStepSettingsProps, 'step'> {
    step: TaskStep
}

export const TaskStepSettings = observer((props: TaskStepSettingsProps) => {
    const {step, onSubmit, isDirty, setIsDirty, reset} = props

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
        name: step.name,
        comment: step.comment,
        parameters: cloneDeep(toJS(step.parameters)),
        prompts: [...step.prompts.values()]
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
                updateTaskStep(step, e.formData)
                if (diffs) setIsDirty(true)
                console.timeEnd("Update")
            }}
            onSubmit={({formData}) => {
                onSubmit(step)
                setIsDirty(false)
            }}
        >
            <SplitGroup>
                <div>{isDirty && <Button type="submit">Save</Button>}</div>
                <div>{isDirty && <Button onPress={() => reset()}>Reset</Button>}</div>
            </SplitGroup>
        </SchemaForm>
    </>
})

function updateTaskStep(step: Step, data: any) {
    console.log("Update task")
    runInAction(() => {
        step.name = data.name
        step.comment = data.comment

        if (step instanceof TaskStep)
            step.parameters = data.parameters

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