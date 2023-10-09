import { SwButton } from "@/components"
import { PromptStep } from "@/stores/WorkflowDefinition"
import { observer } from "mobx-react-lite"


export interface AckStepProps {
    step: PromptStep
}

export const AckStep = observer(({step}: AckStepProps) => {
    return <div contentEditable={false} className='bg-slate-200 flex items-center p-2 justify-between'>
    <div className='bg-slate-900 text-white rounded text-sm py-0.5 px-1'>{step?.displayName}</div>
    <SwButton size="sm" variant='primary'>Incomplete</SwButton>
    </div>
})
