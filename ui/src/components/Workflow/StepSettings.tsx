import { RootContext } from "@/contexts";
import { observer } from "mobx-react-lite";
import { useContext } from "react";
import { TextField } from "../Input/TextField";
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
            <div className="t text-xl font-semibold">{step.name}</div>
            <TextField
                label="Label"
                value={step.name}
                onChange={e => step.name = e}
            />
            <TextField
                label="Description"
                value={step.comment}
                onChange={e => step.comment = e}
            />
            <div className="text-lg font-semibold">Prompts</div>
            {Array.from(step.prompts.entries()).map( ([key, prompt]) => (
                <div className="rounded border border-black p-2">
                    <TextField
                        label="Type"
                        value={prompt.type}
                        isDisabled={true}
                    />
                    <TextField
                        label="Name"
                        value={prompt.name}
                        onChange={e => prompt.name = e}
                    />
                </div>
            ))}
        </div>
    )
})