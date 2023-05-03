import { observer } from "mobx-react-lite"
import { Button } from "@/components/Button"
import { AriaButtonProps, DragPreview, mergeProps, useButton, useDrag, useFocusRing } from "react-aria"
import clsx from "clsx"
import { State } from "@/stores/WorkflowDefinition"
import { useRef } from "react"
import { IconDragDrop, IconUsers } from "@tabler/icons-react"
import { WorkflowStepInfo } from "./StepInfo"

const Styles = {
    focus: 'focus:ring-gray-300 dark:focus:ring-gray-800 focus:ring-4',
    selected: 'ring-blue-300 dark:ring-gray-800 ring-2',
}

interface Props extends React.PropsWithChildren<AriaButtonProps> {
    step: State
    selected?: boolean
}

export const WorkflowStepEntry = observer(({step, selected = false, ...props}: Props) => {
    const preview = useRef(null);
    let ref = useRef<HTMLDivElement>(null)
    let { buttonProps } = useButton({...props, elementType: 'div'}, ref)
    let { isFocusVisible, focusProps } = useFocusRing()

    let { dragProps, dragButtonProps, isDragging } = useDrag({
        hasDragButton: true,
        preview,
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

    const dragRef = useRef<HTMLDivElement>(null)
    const { buttonProps: buttonDragProps } = useButton({...dragButtonProps, elementType: 'div'}, dragRef)

    return (
        <div className={clsx(" w-full rounded bg-slate-200 p-1.5 outline-none flex items-center justify-between", isFocusVisible && Styles.focus, selected && Styles.selected)} key={step.name} {...mergeProps(dragProps, buttonProps, focusProps)} ref={ref} >
            <WorkflowStepInfo step={step}/>
            <div
                className="hover:cursor-grab outline-none"
                {...buttonDragProps}
                {...dragProps}
                ref={dragRef}
            >
                <IconDragDrop/>
            </div>
            <DragPreview ref={preview}>
                {(items) => (
                    renderIcon()
                )}
            </DragPreview>
        </div>
    )
})

function renderIcon() {
    return (
        <div className="bg-orange-400 p-2.5 flex items-center relative" >
            <IconUsers className="text-white" size={20}/>
        </div>
    )
}