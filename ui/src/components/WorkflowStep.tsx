import { observer } from "mobx-react-lite"
import { Button } from "./Button"
import { WorkflowStep } from "@/stores/Workflow"
import { useDrag } from "react-aria"


interface Props {
    step: WorkflowStep
}

export const WorkflowStepEntry = observer(({step}: Props) => {
    let { dragProps, isDragging } = useDrag({
        getItems() {
          return [{
            'text/html': `<stepwise-step step-id="${step.id}"/>`,
            'stepwise/item': JSON.stringify({
                type: 'WorkflowStep',
                id: step.id,
            })
          }];
        }
    });

    return (
        <div key={step.id} {...dragProps} >
            {`${step.name}-${step.id}`}
        </div>
    )
})