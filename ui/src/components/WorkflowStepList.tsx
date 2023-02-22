import { Button } from "@/components/Button"
import { observer } from "mobx-react-lite"
import { useContext, useEffect } from "react"
import { RootContext } from "../contexts.js"
import { WorkflowStepEntry } from "./WorkflowStep.js"


export const WorkflowStepList = observer(() => {
    const rootStore = useContext(RootContext)!
    const workflows = rootStore.workflows

    const workflow = workflows.workflows[0]!

    useEffect(() => {
    }, [])

    console.log(workflow.steps)

    return (
        <div className="flex flex-col">
            <div className="mb-1.5">
                <Button variant="link">
                    <span className="underline">Create</span>
                </Button>
            </div>
            <div className="flex flex-col pl-2">
                {[...workflow.steps].map(r =>
                    <div key={r.id} className="my-0.5 w-full flex-grow"><WorkflowStepEntry selected={workflow.selectedStep === r} step={r} /></div>
                )}
            </div>
        </div>
    )
}) as React.FunctionComponent
WorkflowStepList.displayName = 'WorkflowStepList'
