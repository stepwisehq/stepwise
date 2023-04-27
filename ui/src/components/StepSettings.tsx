import { RootContext } from "@/contexts";
import { observer } from "mobx-react-lite";
import { useContext } from "react";
import { TextField } from "./Input/TextField";
import { WorkspaceContext } from "@/contexts";


export const StepSettings = observer(() => {
    const rootStore = useContext(RootContext)!
    const {runbooks, workflows} = rootStore

    const workspaceCtx = useContext(WorkspaceContext)!

    const runbook = workspaceCtx.activeRunbook
    if (!runbook) return <></>
    const workflow = workflows.workflowsByRef.get(workflows.refToKey(runbook.workflow))
    const step = workflow?.selectedState
    if (!step) return <></>

    return (
        <div>
            {step.name}
            <TextField
                label="Label"
            />
            <TextField
                label="Description"
            />
        </div>
    )
})