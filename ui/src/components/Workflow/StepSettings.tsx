
import {merge, cloneDeep } from 'lodash-es'

import {diff} from 'deep-diff'

import { RootContext } from "@/contexts"
import { observer } from "mobx-react-lite"
import { useContext, useEffect, useState } from "react"
import { LegacyTextField } from "../Input/TextField"
import { WorkspaceContext } from "@/contexts"
import validator from '@rjsf/validator-ajv8'
import { SchemaForm } from "@/components/SchemaForm/SchemaForm"
import { WorkspaceMode } from "@/stores/WorkspaceCtx"
import { RJSFSchema, UiSchema } from "@rjsf/utils"
import { Step, TaskStep, StepType, PromptStep, PromptType, StepStatus } from "@/stores/WorkflowDefinition"
import { SplitGroup } from "../SplitGroup/SplitGroup"
import { SwButton } from "../Button/Button"
import { runInAction, toJS } from 'mobx'
import { Item, Select } from '../Select/Select'
import { SwTextField } from '../TextField/TextField'
import { SwText } from '../Text/Text'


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
                    type: { type: "string", const: PromptType.Approval },
                    name: { type: "string" },
                },
            },
            {
                title: "Boolean",
                type: "object",
                properties: {
                    type: { type: "string", const: PromptType.Boolean },
                    name: { type: "string" },
                    default: { type: "boolean", title: "Default" },
                }
            }
        ]
    }
}

const uiSchema: UiSchema = {
    "ui:submitButtonOptions": {
        norender: true
    },
    prompts: {
        items: {
            type: { "ui:widget": "hidden" }
        }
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
    const [originalStep, setOriginalStep] = useState(step.toDefinition())
    const [vm, setVm] = useState(Step.FromSpec(step.name, originalStep, workflow))

    useEffect(() => {
        setOriginalStep(step.toDefinition())
        setVm(Step.FromSpec(step.name, step.toDefinition(), workflow))
        setIsDirty(false)
    }, [step])

    const reset = () => {
        setVm(Step.FromSpec(step.name, originalStep, workflow))
        setIsDirty(false)
    }

    return (
        <div className='h-full sw-scroller--slim p-2'>
            <div className="t text-2xl font-semibold">{vm.name}</div>
            <LegacyTextField
                label="Type"
                value={vm.type}
                isDisabled={true}
            />

            <Select
                label="Step Type"
                selectedKey={vm.type}
                onSelectionChange={(e) => {
                    const newStep = step.toType(e as StepType)
                    setVm(newStep)
                    setIsDirty(true)
                }}
            >
                <Item id={StepType.Task}>{StepType.Task}</Item>
                <Item id={StepType.Prompt}>{StepType.Prompt}</Item>
                <Item id={StepType.Pass}>{StepType.Pass}</Item>
            </Select>

            <ConcreteStepSettings
                step={vm}
                onSubmit={(newStep) => {
                    workflow.replaceStep(step, newStep)
                    workflows.save(workflow)
                }}
                isDirty={isDirty}
                setIsDirty={setIsDirty}
                reset={reset}
            />

            <div className="text-lg font-semibold">Prompts</div>
            {Array.from(step.prompts.entries()).map( ([key, prompt]) => (
                <div className="rounded border border-black p-2">
                    <SwTextField
                        label="Type"
                        value={prompt.type}
                        isDisabled={true}
                    />
                    <SwTextField
                        label="Name"
                        value={prompt.name}
                        onChange={e => prompt.name = e}
                        isDisabled={readOnly}
                    />
                    {workspaceCtx.mode == WorkspaceMode.Execute && step.status == StepStatus.Running &&
                    <SwButton variant="primary" onPress={() => workflows.response(workflow.executionId!, step.name, key, true)}>
                        <SwText>Reply</SwText>
                    </SwButton>}
                </div>
            ))}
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
                <div>{isDirty && <SwButton type="submit">Save</SwButton>}</div>
                <div>{isDirty && <SwButton onPress={() => reset()}>Reset</SwButton>}</div>
            </SplitGroup>
        </SchemaForm>

    </>
})


interface TaskStepSettingsProps extends Omit<ConcreteStepSettingsProps, 'step'> {
    step: TaskStep
}

export const TaskStepSettings = observer((props: TaskStepSettingsProps) => {
    const {step, onSubmit, isDirty, setIsDirty, reset} = props

    console.log("Task settings for", step)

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
        prompts: [...step.prompts.values()].map(p => toJS(p))
    }

    console.log("Form data", formData)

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
                <div>{isDirty && <SwButton type="submit">Save</SwButton>}</div>
                <div>{isDirty && <SwButton onPress={() => reset()}>Reset</SwButton>}</div>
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
            if (!data.prompts.some((p: any) => p.name == key))
                step.prompts.delete(key)
        }

        for (const dataPrompt of data.prompts) {
            console.log("Updating prompts", step, dataPrompt)
            dataPrompt.type ??= PromptType.Approval
            dataPrompt.name ??= `Prompt-${step.prompts.size}`
            step.addPrompt(dataPrompt.name, dataPrompt)
        }
    })
}
