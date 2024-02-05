import { SwAvatar } from "@/components/Avatar/Avatar"
import { IUser } from "@/stores/AuthStore"

export const UserAvatar = ({user}: {user?: IUser}) => <SwAvatar src={user?.avatarUrl} alt={user?.userName} />