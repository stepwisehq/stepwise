import { ToggleButton } from "@/components/ToggleButton"
import { Icon, IconBold } from "@tabler/icons-react"

export interface BoldButtonProps {
    isActive: boolean
    onChange(): void
    icon: Icon
}

export const BoldButton = ({isActive, onChange, icon: Icon}: BoldButtonProps) => (
    <ToggleButton isQuiet isSelected={isActive} onChange={onChange}>
        <Icon size={20} className="m-1" />
    </ToggleButton>
)