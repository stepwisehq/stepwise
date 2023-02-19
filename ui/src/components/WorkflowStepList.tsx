import { Button } from "@/components/Button.js"
import { observer } from "mobx-react-lite"
import { useContext, useEffect } from "react"
import { RootContext } from "../contexts.js"
import { WorkflowStepEntry } from "./WorkflowStep.js"


export const WorkflowStepList = observer(() => {
    const rootStore = useContext(RootContext)!
    const workflows = rootStore.workflows

    useEffect(() => {
    }, [])

    return (
        <div style={{display: 'flex', flexDirection: 'column'}}>
            <Button label="Create"/>
            <div>Selected</div>
            {[...workflows.workflows[0].steps].map(r =>
                <WorkflowStepEntry step={r} />
            )}
        </div>
    )
}) as React.FunctionComponent
WorkflowStepList.displayName = 'WorkflowStepList'
