import { SwButton } from "@/components"
import { SwIcon } from "@/components/Icon/Icon"
import { SwText } from "@/components/Text/Text"
import { useWorkflowStore } from "@/stores/Workflow"
import { PromptStep, PromptType, StepStatus } from "@/stores/WorkflowDefinition"
import { IconBox, IconCheck, IconCheckbox, IconSquare } from "@tabler/icons-react"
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
    <AckButton onPress={onSubmit} step={step}/>
    </div>
})


interface AckButtonProps {
    onPress: () => void
    step: PromptStep
}

const AckButton = observer(({step, onPress}: AckButtonProps) => {

    const label = step.status == StepStatus.Succeeded ? 'Completed' : 'Incomplete'

    const icon = step.status == StepStatus.Succeeded ? IconCheckbox : IconSquare

    const variant = step.status == StepStatus.Succeeded ? 'cta' : 'primary'

    return <SwButton onPress={onPress} size="sm" variant={variant}><SwText>{label}</SwText><SwIcon icon={icon}/></SwButton>
})
