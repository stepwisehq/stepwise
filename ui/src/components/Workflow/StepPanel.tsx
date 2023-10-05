import { useWorkspaceCtx } from "@/contexts";
import { useWorkflowStore } from "@/stores/Workflow";
import { observer } from "mobx-react-lite";
import { WorkflowStepSettings } from "./StepSettings";
import { CreateStep } from "./CreateStep";


export const StepPanel = observer(() => {
    const workflows = useWorkflowStore()
    const ctx = useWorkspaceCtx()

    const runbook = ctx.activeRunbook
    if (!runbook) return <></>
    const workflow = workflows.workflowsByRef.get(workflows.refToKey(runbook.workflowRef))
    const step = workflow?.selectedStep

    return <>
        {step && <WorkflowStepSettings/>}
        {!step && workflow?.stepList.length == 0 && ctx.editor && <CreateStep/>}
    </>
})