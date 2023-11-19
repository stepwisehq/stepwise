import { useContext } from "react"
import { SwButton } from "@/components"
import { SwIcon } from "@/components/Icon/Icon"
import { SwText } from "@/components/Text/Text"
import { useWorkflowStore } from "@/stores/Workflow"
import { PromptStep, PromptType, StepStatus } from "@/stores/WorkflowDefinition"
import { IconBox, IconCheck, IconCheckbox, IconSquare } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { StepName } from "./component/StepName"
import { StepEditButton } from "./component/StepEditButton"
import { useWorkspaceCtx } from "@/contexts"
import { WorkspaceMode } from "@/stores/WorkspaceCtx"

import { WorkspaceContext } from "../../../contexts.js"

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

    return <>
        <div contentEditable={false} className='bg-slate-200 flex items-center p-2 justify-between'>
            <StepName name={step.displayName} />
            <div className="flex space-x-4">
                <StepEditButton step={step} />
                <AckButton onPress={onSubmit} step={step} active={workspaceCtx.mode == WorkspaceMode.Execute}/>
            </div>
          
        </div>
    </>
})


interface AckButtonProps {
    onPress: () => void
    active: boolean
    step: PromptStep
}

const AckButton = observer(({step, active, onPress}: AckButtonProps) => {
    const workspaceCtx = useContext(WorkspaceContext)!
    const complete = active && step.status == StepStatus.Succeeded

    const label = complete ? 'Completed' : 'Complete'
    const icon = complete ? IconCheckbox : IconSquare

    const variant = active ?
        complete ? 'cta' : 'primary'
        : 'secondary'

    const style = active ? 'fill' : 'outline'

    if(workspaceCtx.mode == 'Read' || workspaceCtx.mode == 'Execute'){
        return <SwButton onPress={onPress} size="sm" style={style} variant={variant}><SwText>{label}</SwText><SwIcon icon={icon}/></SwButton>
    }
    
})
