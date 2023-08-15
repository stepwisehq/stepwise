import { useContext } from "react"
import { StepWiseEditorContext } from "../context"
import { BoldButton } from "./BoldButton"
import { observer } from "mobx-react-lite"
import { Icon, IconBold } from "@tabler/icons-react"
import { StepWiseEditor } from "@/stores/StepWiseEditor"


export interface ControlBaseProps {
    onChange(editor?: StepWiseEditor): void
    isActive(editor?: StepWiseEditor): boolean
    isDisabled?: (editor?: StepWiseEditor) => boolean
    icon: Icon
}

export const ControlBase = observer(({icon, isActive, isDisabled, onChange}: ControlBaseProps) => {
    const editor = useContext(StepWiseEditorContext)

    const active = isActive(editor || undefined)

    return (
    <BoldButton
        onChange={() => onChange(editor || undefined)}
        isActive={active}
        icon={icon}
        isDisabled={isDisabled?.(editor || undefined) || false}
    />)
})