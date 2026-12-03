import { RoutePath } from '@/routePaths'
import { useAuthStore } from "@/hooks/useStores"
import { useNavigate, useSearch } from "@tanstack/react-router"
import { ResetPasswordForm } from "./ResetPasswordForm"
import { getAuthReturnPath } from "./navigation"

export const ResetPasswordScreen = () => {
    const auth = useAuthStore()
    const params = useSearch({from: RoutePath.AuthResetPassword})

    const code = params.code!
    const email = params.email!

    const navigate = useNavigate()

    const continueTo = () => {
        navigate({href: getAuthReturnPath(params.continueTo)})
    }

    return (
        <div className="flex items-center w-screen h-screen justify-around">
            <div className="w-80 h-80">
                <ResetPasswordForm onLogin={continueTo} code={code} email={email}/>
            </div>
        </div>
    )
}
