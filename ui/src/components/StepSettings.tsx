import { RootContext } from "@/contexts";
import { observer } from "mobx-react-lite";
import { useContext } from "react";
import { TextField } from "./Input/TextField";
import { WorkspaceContext } from "@/contexts";


export const StepSettings = observer(() => {
    const rootStore = useContext(RootContext)!
    const {runbooks, workflows} = rootStore

    const workspaceCtx = useContext(WorkspaceContext)!



    const runbook = runbooks.selectedRunbook
    const step = workflows.workflows[0]

    if (!runbook || !step) return <></>

    const wf = runbook

    return (
        <div>
            <TextField
                label="Label"
            />
            <TextField
                label="Description"
            />
        </div>
    )
})