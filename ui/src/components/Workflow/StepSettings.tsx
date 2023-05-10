import { RootContext } from "@/contexts"
import { observer } from "mobx-react-lite"
import { memo, useContext, useState } from "react"
import { TextField } from "../Input/TextField"
import { WorkspaceContext } from "@/contexts"
import validator from '@rjsf/validator-ajv8'
import { SchemaForm } from "@/components/SchemaForm/SchemaForm"
import { WorkspaceMode } from "@/stores/WorkspaceCtx"
import { RJSFSchema, UiSchema } from "@rjsf/utils"
import { State, StateStatus } from "@/stores/WorkflowDefinition"
import { createViewModel } from "mobx-utils"
import { Button } from "../Button"
import { SplitGroup } from "../SplitGroup/SplitGroup"
import { ActionButton } from "../ActionButton"
import { Text } from "../Text/Text"
import { AriaButton } from "../AriaButton/AriaButton"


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
        submitText: "Save"
    }
}


export const StepSettings = observer(() => {
    const rootStore = useContext(RootContext)!
    const {runbooks, workflows} = rootStore

    const workspaceCtx = useContext(WorkspaceContext)!

    const readOnly = [WorkspaceMode.Execute, WorkspaceMode.Read].includes(workspaceCtx.mode)
    console.log(workspaceCtx.mode, readOnly)

    const runbook = workspaceCtx.activeRunbook
    if (!runbook) return <></>
    const workflow = workflows.workflowsByRef.get(workflows.refToKey(runbook.workflowRef))
    const step = workflow?.selectedState
    if (!step) return <></>

    console.log('Render step settings!!!')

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
                    {workspaceCtx.mode == WorkspaceMode.Execute && step.status == StateStatus.Running &&
                    <AriaButton variant="primary" onPress={() => workflows.response(workflow.executionId!, step.name, key, true)}>
                        <Text>Reply</Text>
                    </AriaButton>}
                </div>
            ))}
        </div>
    )
})

interface StepSettingProps extends React.PropsWithoutRef<{}> {
    step: State
    onSubmit: (data: Partial<State>) => void
}

export const StepSetting = observer(({step, onSubmit}: StepSettingProps) => {
    const [vm] = useState(createViewModel(step))

    const formData = { name: vm.name, comment: vm.comment }
    console.log(formData)

    return (
        <SchemaForm
            schema={schema}
            uiSchema={uiSchema}
            formData={formData}
            validator={validator}
            onChange={(e, id) => Object.assign(vm, e.formData)}
            onSubmit={({formData}) => {onSubmit(formData)}}>
            <SplitGroup>
                <div>{vm.isDirty && <Button type="submit">Save</Button>}</div>
                <div>{vm.isDirty && <Button onPress={() => vm.reset()}>Reset</Button>}</div>
            </SplitGroup>
        </SchemaForm>
    )
})