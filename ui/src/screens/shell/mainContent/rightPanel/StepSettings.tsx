import {diff} from 'deep-diff'
import {merge, cloneDeep } from 'lodash-es'
import { runInAction, toJS } from 'mobx'
import { observer } from "mobx-react-lite"
import { useContext, useEffect, useState } from "react"
import validator from '@rjsf/validator-ajv8'
import { ArrayFieldTemplateItemType, ArrayFieldTitleProps, ObjectFieldTemplateProps, RJSFSchema, UiSchema, titleId } from "@rjsf/utils"

import { WorkspaceContext } from "@/contexts"
import { SchemaForm } from "@/components/SchemaForm/SchemaForm"
import { WorkspaceMode } from "@/stores/WorkspaceCtx"
import { useTaskStore } from '@/stores/Tasks'
import { useWorkflowStore } from '@/stores/Workflow'
import { AbstractStep, TaskStep, StepType, PromptStep, PromptType, StepStatus } from "@/stores/WorkflowDefinition"
import { SplitGroup } from "../../../../components/SplitGroup/SplitGroup"
import { SwButton } from "../../../../components/Button/Button"
import { LegacyTextField } from "../../../../components/Input/TextField"
import { Item, Select } from '../../../../components/Select/Select'
import { SwTextField } from '../../../../components/TextField/TextField'
import { SwText } from '../../../../components/Text/Text'
import { FileUploader, ImageTypes, MediaType } from '../../../../components/FileUploader/FileUploader'
import { StepWiseUpload, UploadStore } from '@/stores/Upload'
import { useRootStore } from '@/hooks/useStores'
import { useExecutionAttachmentStore } from '@/stores/AttachmentStore'



const schema: RJSFSchema = {
    type: 'object',
    required: [
        "name",
    ],
    properties: {
        name: {
            type: "string",
            title: "Name",

        },
        comment: {
            type:  ["string", "null"],
            title: "Description"
        },
    }
}

const PromptSchema: RJSFSchema = {
    title: "Prompts",
    type: "array",
    items: {
        // title: 'Prompt Type',
        type: 'object',
        anyOf: [
            {
                title: "Approval",
                type: "object",
                properties: {
                    type: { type: "string", const: PromptType.Approval },
                    name: { type: "string", title: "Name" },
                },
            },
            {
                title: "Acknowledgement",
                type: "object",
                properties: {
                    type: { type: "string", const: PromptType.Ack },
                    name: { type: "string", title: "Name" },
                }
            }
        ]
    }
}

function ArrayFieldItemTemplate(props: ObjectFieldTemplateProps) {
    const { properties, title, formData } = props
    return <>
        <fieldset><legend>{formData.name || title}</legend></fieldset>
        {properties.map((element, index) =>
            // Remove the <Grid> if the inner element is hidden as the <Grid>
            // itself would otherwise still take up space.
            element.hidden ? (
            element.content
            ) : (
            element.content
            )
        )}
    </>
}

function ArrayFieldTitleTemplate(props: ArrayFieldTitleProps) {
    const { title, idSchema } = props
    const id = titleId(idSchema)
    return <h1 id={id}>Foo</h1>
}

const uiSchema: UiSchema = {
    "ui:submitButtonOptions": {
        norender: true
    },
    prompts: {
        items: {
            // "ui:ObjectFieldTemplate": ArrayFieldItemTemplate,
            type: { "ui:widget": "hidden" },
            "ui:options": { label: false }
        }
    }
}

export const WorkflowStepSettings = observer(() => {
    const workspaceCtx = useContext(WorkspaceContext)!
    const tasks = useTaskStore()
    const readOnly = [WorkspaceMode.Execute, WorkspaceMode.Read].includes(workspaceCtx.mode)
    console.log(workspaceCtx.mode, readOnly)

    useEffect(() => {
        tasks.load(1)
    }, [])

    const runbook = workspaceCtx.activeRunbook
    if (!runbook) return <></>
    // const workflow = workflows.workflowsByRef.get(workflows.refToKey(runbook.workflowRef))
    const workflow = workspaceCtx.activeWorkflow
    const step = workflow?.selectedStep
    if (!step) return <></>

    return <StepSettings step={step} key={step as any} />
})


interface StepSettingProps extends React.PropsWithoutRef<{}> {
    step: AbstractStep
}


const StepSettings = observer(({step}: StepSettingProps) => {
    const rootStore = useRootStore()
    const workflows = useWorkflowStore()
    const workspaceCtx = useContext(WorkspaceContext)!
    const readOnly = [WorkspaceMode.Execute, WorkspaceMode.Read].includes(workspaceCtx.mode)

    const workflow = step.workflow!
    const execution = workspaceCtx.activeRunbookExecution

    console.log("foo")

    const [isDirty, setIsDirty] = useState(false)
    const [originalStep, setOriginalStep] = useState(step.toDefinition())
    const [vm, setVm] = useState(AbstractStep.FromSpec(step.key, originalStep, workflow))

    const [uploads] = useState(() => new UploadStore() )

    useEffect(() => {
        setOriginalStep(step.toDefinition())
        setVm(AbstractStep.FromSpec(step.key, step.toDefinition(), workflow))
        setIsDirty(false)
    }, [step])

    const reset = () => {
        setVm(AbstractStep.FromSpec(step.key, originalStep, workflow))
        setIsDirty(false)
    }

    return (
        <div className='h-full sw-scroller--slim p-2'>
            <div className="t text-2xl font-semibold">{vm.displayName}</div>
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
                {/* <Item id={StepType.Task}>{StepType.Task}</Item> */}
                <Item id={StepType.Prompt}>{StepType.Prompt}</Item>
            </Select>

            <ConcreteStepSettings
                readonly={workspaceCtx.mode != WorkspaceMode.Write}
                step={vm}
                onSubmit={(newStep) => {
                    workflow.replaceStep(step, newStep)
                    workflows.save(workflow)
                }}
                isDirty={isDirty}
                setIsDirty={setIsDirty}
                reset={reset}
            />

            {execution && <div className="w-full h-96">
                <StepAttachments step={step} />
                <FileUploader
                    mediaTypes={[...ImageTypes, MediaType.Gzip]}
                    uploader={uploads}
                    onDrop={async (e) => {
                        console.log(e)
                        for (const item of e.items) {
                            if (item.kind === 'directory') {
                                for await (const entry of item.getEntries()) {
                                    console.log(entry)
                                }
                            } else if (item.kind === 'file') {
                                console.log("Drop", item)
                                await uploads.upload(new StepWiseUpload(await item.getFile()!, async ({file, fileInfo, onProgress}) => {
                                    const resp = await workflows.createStepAttachment(
                                        step,
                                        file,
                                        {onUploadProgress: (evt) => {
                                            console.log("Progress", evt)
                                            onProgress(evt)
                                        }}
                                    )
                                    console.log(resp)
                                }))
                            }
                        }}
                    }
                />
            </div>}

            {step instanceof PromptStep && workspaceCtx.mode == WorkspaceMode.Execute && Array.from(step.prompts.entries()).map( ([key, prompt]) => (<>
                <div className="text-lg font-semibold">Prompts</div>
                <div className="rounded border border-black p-2">
                    <SwTextField
                        label="Type"
                        value={prompt.type}
                        isDisabled={true}
                    />
                    <SwTextField
                        label="Name"
                        value={prompt.displayName}
                        onChange={e => prompt.name = e}
                        isDisabled={readOnly}
                    />
                    {step.status == StepStatus.Running &&
                    <SwButton variant="primary" onPress={() => workflows.response(workflow.orgId, workflow.state!.executionId!, step.key, key, true)}>
                        <SwText>Reply</SwText>
                    </SwButton>}
                </div>
            </>))}
        </div>
    )
})

interface ConcreteStepSettingsProps extends React.PropsWithoutRef<{}> {
    readonly: boolean
    step: AbstractStep
    onSubmit: (data: AbstractStep) => void
    isDirty: boolean
    setIsDirty: (isDirty: boolean) => void
    reset: () => void
}

export const ConcreteStepSettings = observer((props: ConcreteStepSettingsProps) => {
    const {step, ...otherProps} = props
    console.log("Concrete step", step)
    if (step instanceof PromptStep) return <PromptStepSetting {...otherProps} step={step}/>
    else if (step instanceof TaskStep) return <TaskStepSettings {...otherProps} step={step} />
    else throw new Error("Unknown step type")
})

interface PromptStepSettingsProps extends ConcreteStepSettingsProps {
    step: PromptStep
}

export const PromptStepSetting = observer(({step, onSubmit, reset, isDirty, setIsDirty, readonly}: PromptStepSettingsProps) => {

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
            readonly={readonly}
            onChange={(e, id) => {
                console.log(id)
                if (!id) return
                console.time("Update")
                const diffs = diff(formData, e.formData)
                updatePromptStep(step, e.formData)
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
    const {step, onSubmit, isDirty, setIsDirty, reset, readonly} = props
    const tasks = useTaskStore()

    console.log("Task settings for", step)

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
            readonly={readonly}
            onChange={(e, id) => {
                if (!id) return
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

function updatePromptStep(step: PromptStep, data: any) {
    console.log("Update task")
    runInAction(() => {
        step.name = data.name
        step.comment = data.comment

        if (step instanceof TaskStep)
            step.parameters = data.parameters

        for (const [key, prompt] of step.prompts.entries()) {
            if (!data.prompts.some((p: any) => p.key == key))
                step.prompts.delete(key)
        }

        for (const dataPrompt of data.prompts) {
            console.log("Updating prompts", step, dataPrompt)
            dataPrompt.type ??= PromptType.Approval
            dataPrompt.key ??= `Prompt-${step.prompts.size}`
            step.addPrompt(dataPrompt.key, dataPrompt)
        }
    })
}

const StepAttachments = observer(({step}: {step: AbstractStep}) => {
    const attachments = useExecutionAttachmentStore()
    const wf = step.workflow

    console.log(attachments.byStepId.get(step.id))

    useEffect(() => {
        if (!wf) return
        attachments.load(wf.orgId, wf.state!.executionId!)
    }, [wf])

    return <>
        {attachments.byStepId.get(step.id)?.map(a => <div>{a.file.fileName} {humanByteSize(a.file.size)}</div>)}
    </>
})

function updateTaskStep(step: AbstractStep, data: any) {
    console.log("Update task")
    runInAction(() => {
        step.name = data.name
        step.comment = data.comment

        if (step instanceof TaskStep)
            step.parameters = data.parameters

        // for (const [key, prompt] of step.prompts.entries()) {
        //     if (!data.prompts.some((p: any) => p.name == key))
        //         step.prompts.delete(key)
        // }

        // for (const dataPrompt of data.prompts) {
        //     console.log("Updating prompts", step, dataPrompt)
        //     dataPrompt.type ??= PromptType.Approval
        //     dataPrompt.name ??= `Prompt-${step.prompts.size}`
        //     step.addPrompt(dataPrompt.name, dataPrompt)
        // }
    })
}


function humanByteSize(size: number) {
    const units = ['B', 'KB', 'MB', 'GB', 'TB', 'PB']
    let unit = 0
    while (size > 1024) {
        size /= 1024
        unit++
    }
    return `${size.toFixed(2)} ${units[unit]}`
}