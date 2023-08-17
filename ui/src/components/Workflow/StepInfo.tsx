import { observer } from "mobx-react-lite"
import { AriaButtonProps } from "react-aria"
import { Step, StepStatus } from "@/stores/WorkflowDefinition"
import { IconCircleDotted, IconProgress, IconProgressCheck, IconUsers } from "@tabler/icons-react"
import { SplitGroup } from "../SplitGroup/SplitGroup"
import clsx from "clsx"

const Styles = {
    focus: 'focus:ring-gray-300 dark:focus:ring-gray-800 focus:ring-4',
    selected: 'ring-gray-300 dark:ring-gray-800 ring-2',
    border: {
        default: 'rounded',
        chip: 'rounded-tl rounded-bl'
    }
}

interface Props extends React.PropsWithChildren<AriaButtonProps> {
    step: Step
    selected?: boolean
    variant?: 'default' | 'chip'
}

export const WorkflowStepInfo = observer(({step, selected = false, ...props}: Props) => {

    return (
        <div className="flex items-center w-full">
            <SplitGroup>
                <div className=" w-full ">
                    <div className="bg-orange-100 p-1.5 rounded-tr-lg rounded-tl-lg flex items-start">
                        <div className={clsx(
                            "bg-orange-400 p-1 mr-1 flex items-start",
                            Styles.border[props.variant ?? 'default'],
                        )}>
                            <IconUsers className="text-white" size={20}/>
                        </div>
                        <div className="flex flex-col">
                            <span className="font-semibold text-sm">{`${step.name}`}</span>
                        </div>
                    </div>
                    <div className="bg-white p-1.5 rounded-br-lg rounded-bl-lg">
                        <div className="rounded-lg bg-gray-100 p-3 leading-tight">
                            <span className="text-sm">{`${step.comment}`}</span>
                        </div>
                    </div>
                </div>
               
                <div>
                    {step.status == StepStatus.Running && <div>
                        <IconProgress className="text-green-600"/>
                    </div>}
                    {step.status == StepStatus.Pending && <div>
                        <IconCircleDotted/>
                    </div>}
                    {step.status == StepStatus.Succeeded && <div>
                        <IconProgressCheck className="text-green-600"/>
                    </div>}
                </div>
            </SplitGroup>
        </div>
    )
})