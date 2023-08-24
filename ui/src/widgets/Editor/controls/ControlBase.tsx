import { useContext } from "react"
import { StepWiseEditorContext } from "../context"
import { BoldButton } from "./BoldButton"
import { observer } from "mobx-react-lite"
import { Icon, IconBold } from "@tabler/icons-react"
import { StepWiseEditor } from "@/stores/StepWiseEditor"
import { SwTooltip, SwTooltipTrigger } from "@/components/Tooltip/Tooltip"


export interface ControlBaseProps {
    onChange(editor?: StepWiseEditor): void
    isActive(editor?: StepWiseEditor): boolean
    isDisabled?: (editor?: StepWiseEditor) => boolean
    icon: Icon
    label: string
}

export const ControlBase = observer(({icon, label, isActive, isDisabled, onChange}: ControlBaseProps) => {
    const editor = useContext(StepWiseEditorContext)

    const active = isActive(editor || undefined)

    return (
        <SwTooltipTrigger>
            <BoldButton
                onChange={() => onChange(editor || undefined)}
                isActive={active}
                icon={icon}
                isDisabled={isDisabled?.(editor || undefined) || false}
            />
            <SwTooltip>
                {label}
            </SwTooltip>
        </SwTooltipTrigger>)
})