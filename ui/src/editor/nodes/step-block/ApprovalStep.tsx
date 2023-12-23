import { SwButton } from "@/components"
import { SwIcon } from "@/components/Icon/Icon"
import { SwText } from "@/components/Text/Text"
import { useWorkflowStore } from "@/stores/Workflow"
import { PromptStep, PromptType, StepStatus } from "@/stores/WorkflowDefinition"
import { IconBox, IconCheck, IconCheckbox, IconSquare } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { StepName } from "./component/StepName"
import { useWorkspaceCtx } from "@/contexts"
import { WorkspaceMode } from "@/stores/WorkspaceCtx"
import { StepIcon } from "@/components/Workflow/StepIcon"

export interface AckStepProps {
    step: PromptStep
}

export const ApprovalStep = observer(({step}: AckStepProps) => {
    const workspaceCtx = useWorkspaceCtx()
    const workflows = useWorkflowStore()

    const onSubmit = async (decision: boolean) => {
        const prompt = Array.from(step.prompts.values())[0]

        await workflows.bulkResponse(step.workflow!, {
            step: step.key,
            prompts: [
                {
                    type: PromptType.Approval,
                    key: prompt.key,
                    value: decision,
                }
            ]
        })
    }

    return <>
        <div contentEditable={false} className='bg-slate-200 flex items-center p-2 justify-between'>
            <div className="flex justify-start items-center space-x-1 bg-neutral-50 rounded pr-2">
                
                <StepIcon iconType={step.displayType} size="sm"/>
                <StepName name={step.displayName} />
            </div>
            <div className="flex gap-2">
                <RejectButton onPress={onSubmit} step={step} active={workspaceCtx.mode == WorkspaceMode.Execute}/>
                <ApproveButton onPress={onSubmit} step={step} active={workspaceCtx.mode == WorkspaceMode.Execute}/>
            </div>
        </div>
    </>
})


interface ApproveButtonProps {
    onPress: (decision: boolean) => void
    active: boolean
    step: PromptStep
}

const ApproveButton = observer(({step, active, onPress}: ApproveButtonProps) => {
    const complete = active && step.status == StepStatus.Succeeded

    const label = complete ? 'Approved' : 'Approve'
    const icon = complete ? IconCheckbox : IconSquare

    const variant = active ?
        complete ? 'cta' : 'primary'
        : 'secondary'

    const style = active ? 'fill' : 'outline'

    return <SwButton onPress={() => onPress(true)} size="sm" style={style} variant={variant}><SwText>{label}</SwText><SwIcon icon={icon}/></SwButton>
})

const RejectButton = observer(({step, active, onPress}: ApproveButtonProps) => {
    const complete = active && step.status == StepStatus.Succeeded

    const label = complete ? 'Rejected' : 'Reject'
    const icon = complete ? IconCheckbox : IconSquare

    const variant = active ?
        complete ? 'secondary' : 'negative'
        : 'secondary'

    const style = active ? 'fill' : 'outline'

    return <SwButton onPress={() => onPress(false)} size="sm" style={style} variant={variant}><SwText>{label}</SwText><SwIcon icon={icon}/></SwButton>
})