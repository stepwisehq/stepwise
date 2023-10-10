import { SwButton } from "@/components"
import { useWorkflowStore } from "@/stores/Workflow"
import { PromptStep, PromptType } from "@/stores/WorkflowDefinition"
import { observer } from "mobx-react-lite"


export interface AckStepProps {
    step: PromptStep
}

export const AckStep = observer(({step}: AckStepProps) => {
    const workflows = useWorkflowStore()

    const onSubmit = async () => {
        await workflows.bulkResponse(step.workflow!, {
            step: step.key,
            prompts: [
                {
                    type: PromptType.Ack,
                    key: "ack",
                    value: true
                }
            ]
        })
    }

    return <div contentEditable={false} className='bg-slate-200 flex items-center p-2 justify-between'>
    <div className='bg-slate-900 text-white rounded text-sm py-0.5 px-1'>{step?.displayName}</div>
    <SwButton onPress={onSubmit} size="sm" variant='primary'>Incomplete</SwButton>
    </div>
})
