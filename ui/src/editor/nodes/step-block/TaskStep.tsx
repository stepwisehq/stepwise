import { SwButton } from "@/components"
import { SwIcon } from "@/components/Icon/Icon"
import { SwText } from "@/components/Text/Text"
import { useWorkflowStore } from "@/stores/Workflow"
import { AbstractStep, ExecutionStatus, PromptStep, PromptType, Step, StepStatus } from "@/stores/WorkflowDefinition"
import { IconBox, IconCheck, IconCheckbox, IconSquare } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { StepName } from "./component/StepName"
import { useWorkspaceCtx } from "@/contexts"
import { WorkspaceMode } from "@/stores/WorkspaceCtx"
import { StepStatusIcon } from "@/components/Workflow/StepInfo"


export interface TaskStepProps {
    step: PromptStep
}

export const TaskStep = observer(({step}: TaskStepProps) => {
    const workspaceCtx = useWorkspaceCtx()
    const workflows = useWorkflowStore()

    return <>
        <div contentEditable={false} className='bg-slate-200 flex items-center p-2 justify-between'>
            <StepName name={step.displayName} />
            {workspaceCtx.mode == WorkspaceMode.Execute && <TaskIcon step={step} /> }
        </div>
    </>
})


interface TaskIconProps {
    step: AbstractStep
}

const TaskIcon = observer(({step}: TaskIconProps) => {
    return <StepStatusIcon step={step}/>
})
