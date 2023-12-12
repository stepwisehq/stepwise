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

export interface AckStepProps {
    step: PromptStep
}

export const AckStep = observer(({step}: AckStepProps) => {
    const workspaceCtx = useWorkspaceCtx()
    const workflows = useWorkflowStore()

    const onSubmit = async () => {
        const prompt = Array.from(step.prompts.values())[0]

        await workflows.bulkResponse(step.workflow!, {
            step: step.key,
            prompts: [
                {
                    type: PromptType.Ack,
                    key: prompt.key,
                    value: true
                }
            ]
        })
    }
    console.log('bassshhhhh')
    console.log(step.displayType)
    return <>
        <div contentEditable={false} className='bg-slate-200 flex items-center p-2 justify-between'>
           
            <StepName name={step.displayName} />
            <AckButton onPress={onSubmit} step={step} active={workspaceCtx.mode == WorkspaceMode.Execute}/>
        </div>
    </>
})


interface AckButtonProps {
    onPress: () => void
    active: boolean
    step: PromptStep
}

const AckButton = observer(({step, active, onPress}: AckButtonProps) => {
    const workspaceCtx = useWorkspaceCtx()
    const complete = active && step.status == StepStatus.Succeeded

    const workflow = workspaceCtx.activeWorkflow

    const label = complete ? 'Completed' : 'Complete'
    const icon = complete ? IconCheckbox : IconSquare

    const variant = active ?
        complete ? 'cta' : 'primary'
        : 'secondary'

    const style = active ? 'fill' : 'outline'

    if(workspaceCtx.mode == WorkspaceMode.Write){
        return (
            <SwButton onPress={() => {workflow.selectedStep = step}} size="sm" style='secondary' variant={variant}>
                <SwText>edit</SwText>
            </SwButton>
        )
    } else {
        return (<SwButton onPress={onPress} size="sm" style={style} variant={variant}><SwText>{label}</SwText><SwIcon icon={icon}/></SwButton>)
    }
})
