import { Button } from "@/components/Button"
import { observer } from "mobx-react-lite"
import { useContext, useEffect } from "react"
import { RootContext, WorkspaceContext } from "../../contexts.js"
import { WorkflowStepEntry } from "./WorkflowStep.js"
import { WorkspaceMode } from "@/stores/WorkspaceCtx.js"



export const WorkflowStepList = observer(() => {
    const workspaceCtx = useContext(WorkspaceContext)!
    const rootStore = useContext(RootContext)!
    const workflows = rootStore.workflows

    const runbook = workspaceCtx.activeRunbook
    if (!runbook) return <></>

    const workflow = runbook.workflow
    if (!workflow) return <></>

    const edit = workspaceCtx.mode === WorkspaceMode.Write

    return (
        <div className="flex flex-col">
            <div className="mb-1.5">
                <Button variant="link" onPress={() => {workflow.addState(); workflows.save(workflow)}}>
                    <span className="underline">Create</span>
                </Button>
            </div>
            <div className="flex flex-col gap-y-2">
                {workflow.stateList.map(s =>
                    <div key={s.id} className="w-full flex-grow">
                        <WorkflowStepEntry
                            selected={workflow.selectedState === s}
                            step={s}
                            edit={edit}
                            onPress={() => {workflow.selectedState = s}}
                            onInsertAfter={(state, next) => {
                                workflow.insertAfter(state, workflow.statesById.get(next)!)
                                workflows.save(workflow)}
                            }/>
                    </div>
                )}
            </div>
        </div>
    )
}) as React.FunctionComponent
WorkflowStepList.displayName = 'WorkflowStepList'
