import { observer } from "mobx-react-lite"
import { Button } from "@/components/Button"
import { WorkflowStep } from "@/stores/Workflow"
import { useDrag } from "react-aria"
import clsx from "clsx"


interface Props {
    step: WorkflowStep
    selected?: boolean
}

export const WorkflowStepEntry = observer(({step, selected = false}: Props) => {
    let { dragProps, isDragging } = useDrag({
        getItems() {
          return [{
            'text/html': `<stepwise-step step-id="${step.id}"/>`,
            'stepwise/item': JSON.stringify({
                type: 'WorkflowStep',
                id: step.id,
            })
          }];
        },
    });

    return (
        <div className="hover:cursor-grab w-full" key={step.id} {...dragProps} >
            <Button variant="link" onPress={() => {step.setSelected()}}>
                <span className={clsx(selected && "underline")}>{`${step.name}-${step.id}`}</span>
            </Button>
        </div>
    )
})