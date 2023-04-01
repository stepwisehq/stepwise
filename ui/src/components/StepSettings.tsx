import { RootContext } from "@/contexts";
import { observer } from "mobx-react-lite";
import { useContext } from "react";
import { TextField } from "./Input/TextField";


export const StepSettings = observer(() => {
    const rootStore = useContext(RootContext)!
    const {runbooks, workflows} = rootStore

    const runbook = runbooks.selectedRunbook
    const step = workflows.workflows[0].selectedStep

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