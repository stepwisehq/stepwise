import { SwIcon } from "@/components/Icon/Icon"
import {  IconWebhook, IconUsers } from "@tabler/icons-react"

interface StepIconProps{
    iconType: string
}

const iconMap = {
    'Confirmation': {
        icon: IconUsers,
        color: '#E0891C',
    },
    'Task': {
        icon: IconWebhook,
        color: '#8957BB',
    },
    'Approval': {
        icon: IconUsers,
        color: '#E0891C',
    },
}

export const StepIcon = ({ iconType }: StepIconProps) => {
    return (
    <div className="flex-none rounded h-8 w-8  mr-3 justify-center flex items-center " style={{ backgroundColor: iconMap[iconType].color }}>
     <SwIcon icon={iconMap[iconType].icon} className="text-white"  size={20}/>
    </div>
    )

}