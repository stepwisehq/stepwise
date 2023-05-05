import { observer } from "mobx-react-lite"
import { AriaButtonProps } from "react-aria"
import { State, StateStatus } from "@/stores/WorkflowDefinition"
import { IconCircleDotted, IconProgress, IconProgressCheck, IconUsers } from "@tabler/icons-react"
import { SplitGroup } from "../SplitGroup/SplitGroup"

const Styles = {
    focus: 'focus:ring-gray-300 dark:focus:ring-gray-800 focus:ring-4',
    selected: 'ring-gray-300 dark:ring-gray-800 ring-2',
}

interface Props extends React.PropsWithChildren<AriaButtonProps> {
    step: State
    selected?: boolean
}

export const WorkflowStepInfo = observer(({step, selected = false, ...props}: Props) => {

    return (
        <div className="flex items-center w-full">
            <SplitGroup>
                <div className="flex items-center">
                    <div className="rounded bg-orange-400 p-2.5 mr-1 flex items-center" ><IconUsers className="text-white" size={20}/></div>
                    <div className="flex flex-col">
                        <span className={"font-semibold"}>{`${step.name}`}</span>
                        <span className="text-sm">{`${step.comment}`}</span>
                    </div>
                </div>
                <div>
                    {step.status == StateStatus.Running && <div>
                        <IconProgress className="text-green-600"/>
                    </div>}
                    {step.status == StateStatus.Pending && <div>
                        <IconCircleDotted/>
                    </div>}
                    {step.status == StateStatus.Succeeded && <div>
                        <IconProgressCheck className="text-green-600"/>
                    </div>}
                </div>
            </SplitGroup>
        </div>
    )
})