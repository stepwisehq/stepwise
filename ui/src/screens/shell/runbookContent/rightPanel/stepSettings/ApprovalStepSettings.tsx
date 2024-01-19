import { diff } from "deep-diff"
import { runInAction, toJS } from "mobx"
import { observer } from "mobx-react-lite"
import validator from '@rjsf/validator-ajv8'

import { SchemaForm } from "@/components/SchemaForm/SchemaForm"
import { ApprovalPrompt, PromptStep, PromptType, TaskStep } from "@/stores/WorkflowDefinition"
import { ConcreteStepSettingsProps, PromptSchema, StepSchema, StepUiSchema } from "../StepSettings"
import { cloneDeep, merge } from "lodash-es"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { SwButton } from "@/components"
import { UserData, UserTagField } from "@/components/widgets/UserTagField/UserTagField"


interface PromptStepSettingsProps extends ConcreteStepSettingsProps {
    step: PromptStep
}

export const ApprovalStepSetting = observer(({step, onSubmit, reset, isDirty, setIsDirty, readonly}: PromptStepSettingsProps) => {

    const stepSchema = merge(cloneDeep(StepSchema),
        {
            // properties: {
            //     prompts: cloneDeep(PromptSchema)
            // }
        }
    )

    const formData = {
        name: step.name,
        comment: step.comment,
        // prompts: [...step.prompts.values()]
    }

    return <div>
        <SchemaForm
            schema={stepSchema}
            uiSchema={StepUiSchema}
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
                console.log('Submitting step', toJS(step))
                onSubmit(step)
                setIsDirty(false)
            }}
        >
            <PromptSettings setIsDirty={setIsDirty} step={step}/>
            <div className="mt-4">
                <SplitGroup>
                    <div>{isDirty && <SwButton onPress={() => reset()}>Reset</SwButton>}</div>
                    <div>{isDirty && <SwButton type="submit" variant="cta">Save</SwButton>}</div>
                </SplitGroup>
            </div>
          
        </SchemaForm>
    </div>
})

const PromptSettings = observer(({step, setIsDirty}: {step: PromptStep, setIsDirty: (val: boolean) => void}) => {
    const prompts: ApprovalPrompt[] = Array.from(step.prompts.values()).filter(p => (p instanceof ApprovalPrompt)) as ApprovalPrompt[]

    const _onUsersChange = (prompt: ApprovalPrompt, value: UserData[]) => {
        console.log('Users change')
        prompt.users = value.map(v => v.name)
        setIsDirty(true)
    }

    return <>
        {prompts.map(s => {
            return <UserTagField tagItems={s.users.map(u => ({id: u, name: u, orgId: 0}))} onChange={(value) => _onUsersChange(s, value)}/>
        })}
    </>
})

function updatePromptStep(step: PromptStep, data: any) {
    console.log("Update task")
    runInAction(() => {
        step.name = data.name
        step.comment = data.comment

        if (step instanceof TaskStep)
            step.parameters = data.parameters

        // for (const [key, prompt] of step.prompts.entries()) {
        //     if (!data.prompts.some((p: any) => p.key == key))
        //         step.prompts.delete(key)
        // }

        // for (const dataPrompt of data.prompts) {
        //     console.log("Updating prompts", step, dataPrompt)
        //     dataPrompt.type ??= PromptType.Ack
        //     dataPrompt.key ??= `prompt-${step.prompts.size}`
        //     step.addPrompt(dataPrompt.key, dataPrompt)
        // }
    })
}