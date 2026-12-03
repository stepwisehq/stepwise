import { RoutePath } from '@/routePaths'
import { useAuthStore } from "@/hooks/useStores"
import { LoginWidget } from "@/widgets/Login"
import { useEffect } from "react"
import { useNavigate, useSearch } from "@tanstack/react-router"
import { getAuthReturnPath } from "./navigation"

export const ConfirmEmailScreen = () => {
    const auth = useAuthStore()
    const params = useSearch({from: RoutePath.AuthConfirmEmail})

    const code = params.code
    const userId = params.userId

    const confirm = async () => {
        await auth.confirmEmail(userId!, code!)
    }

    useEffect(() => {
        if (userId && code) {
            confirm().then(continueTo)
        }
    }, [])

    const navigate = useNavigate()

    const continueTo = () => {
        navigate({href: getAuthReturnPath(params.continueTo)})
    }

    return (
        <div className="flex items-center w-screen h-screen justify-around">
            <div className="w-80 h-80">
                <LoginWidget onLogin={continueTo}/>
            </div>
        </div>
    )
}
