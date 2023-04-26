import { observer } from "mobx-react-lite"
import { Button } from "@/components/Button"
import { useDrag } from "react-aria"
import clsx from "clsx"
import { State } from "@/stores/WorkflowDefinition"


interface Props {
    step: State
    selected?: boolean
}

export const WorkflowStepEntry = observer(({step, selected = false}: Props) => {
    let { dragProps, isDragging } = useDrag({
        getItems() {
          return [{
            'text/html': `<stepwise-step step-id="${step.name}"/>`,
            'stepwise/item': JSON.stringify({
                type: 'WorkflowStep',
                id: step.name,
            })
          }];
        },
    });

    return (
        <div className="hover:cursor-grab w-full" key={step.name} {...dragProps} >
            <Button variant="link" onPress={() => {}}>
                <span className={clsx(selected && "underline")}>{`${step.name}`}</span>
            </Button>
        </div>
    )
})