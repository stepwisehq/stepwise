import { Button } from "@/components/Button"
import { observer } from "mobx-react-lite"
import { useContext, useEffect } from "react"
import { OrgContext, RootContext, WorkspaceContext } from "../contexts.js"
import { WorkflowStepEntry } from "./WorkflowStep.js"


export const WorkflowStepList = observer(() => {
    const workspaceCtx = useContext(WorkspaceContext)!
    const orgCtx = useContext(OrgContext)!
    const rootStore = useContext(RootContext)!
    const workflows = rootStore.workflows

    const runbook = workspaceCtx.activeRunbook
    if (!runbook) return <></>

    workflows.load(orgCtx.orgId!, runbook.workflow.id!)

    const workflow = workflows.workflowsByRef.get(workflows.refToKey(runbook.workflow))
    if (!workflow) return <></>

    console.log(workflow)

    return (
        <div className="flex flex-col">
            <div className="mb-1.5">
                <Button variant="link" onPress={() => workflow.addState()}>
                    <span className="underline">Create</span>
                </Button>
            </div>
            <div className="flex flex-col pl-2">
                {[...workflow.states].map(([k,v]) =>
                    <div key={k} className="my-0.5 w-full flex-grow"><WorkflowStepEntry selected={false} step={v} /></div>
                )}
            </div>
        </div>
    )
}) as React.FunctionComponent
WorkflowStepList.displayName = 'WorkflowStepList'
