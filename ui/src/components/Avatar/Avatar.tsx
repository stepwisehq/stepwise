import { IconUser } from "@tabler/icons-react"

export interface AvatarProps {
    src?: string
    alt?: string
}

export const Avatar = (props: AvatarProps) => {
    return (
        <IconUser className="w-6 h-6 rounded-full border-[1.5px] border-black dark:border-white pt-[0.8px]" />
    )
}
