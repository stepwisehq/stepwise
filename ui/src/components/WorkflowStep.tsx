import { observer } from "mobx-react-lite"
import { Button } from "@/components/Button"
import { AriaButtonProps, mergeProps, useButton, useDrag, useFocusRing } from "react-aria"
import clsx from "clsx"
import { State } from "@/stores/WorkflowDefinition"
import { useRef } from "react"
import { IconUsers } from "@tabler/icons-react"

const Styles = {
    focus: 'focus:ring-gray-300 dark:focus:ring-gray-800 focus:ring-4',
    selected: 'ring-gray-300 dark:ring-gray-800 ring-2',
}

interface Props extends React.PropsWithChildren<AriaButtonProps> {
    step: State
    selected?: boolean
}

export const WorkflowStepEntry = observer(({step, selected = false, ...props}: Props) => {
    let ref = useRef<HTMLDivElement>(null)
    let { buttonProps } = useButton({...props, elementType: 'div'}, ref)
    let { isFocusVisible, focusProps } = useFocusRing()

    console.log("Selected", selected)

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
        <div className={clsx("hover:cursor-grab w-full rounded bg-slate-200 p-1.5 flex flex-row items-center outline-none", isFocusVisible && Styles.focus, selected && Styles.selected)} key={step.name} {...mergeProps(dragProps, buttonProps, focusProps)} ref={ref} >
                <div className="rounded bg-orange-400 p-1 mr-1 flex items-center" ><IconUsers className="text-white" size={20}/></div>
                <div>
                    <span className={clsx(selected && "underline")}>{`${step.name}`}</span>
                </div>
        </div>
    )
})