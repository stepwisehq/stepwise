import { RoutePath } from '@/routePaths'
import { useNavigate, useSearch } from "@tanstack/react-router"
import { RegistrationForm } from "./RegistrationForm"
import { Logo } from "@/components/Logo"
import { Link } from "@/components/Link"
import { getAuthReturnPath } from "./navigation"
import { AuthDiscoveryStatus, useAuthDiscovery } from "./useAuthDiscovery"

export const RegistrationScreen = () => {
    const params = useSearch({from: RoutePath.AuthRegistration})
    const navigate = useNavigate()
    const { auth, isLoading, hasError, refresh } = useAuthDiscovery()

    const continueTo = () => {
        navigate({href: getAuthReturnPath(params.continueTo)})
    }

    return (
        <div className="flex items-center w-screen h-screen justify-around radial-top-right  bg-gradient-to-r from-auth-gradient-start via-auth-gradient-middle to-auth-gradient-end">
            <div className="max-w-6xl mx-auto grid grid-cols-12 gap-12 bg-surface rounded-xl p-12 shadow-xl">
                <div className="col-span-6 p-8 flex items-center">
                    <div>
                        <Logo/>
                        <div className="mt-4 text-2xl font-medium text-auth-heading leading-6">Effortlessly create Process Automation for your team.</div>
                        <div className="text-content text-sm leading-5 mt-4">Fine-tune automation through a blend of manual and automated tasks until the perfect equilibrium is achieved.</div>
                        <div className="mt-6 text-content-muted">{auth?.isRegistrationAllowed ? <>Create an account or </> : null}<Link to="/auth/login" className="underline">Log In</Link> to continue.</div>
                        <div className="mt-4 max-w-sm">
                            {isLoading || hasError ? <AuthDiscoveryStatus isLoading={isLoading} refresh={refresh} />
                                : auth?.isRegistrationAllowed ? <RegistrationForm onLogin={continueTo}/>
                                : <div>
                                    <p className="mb-4 text-content">{auth?.isSetupRequired ? "Create the initial administrator account to get started." : "Public registration is not available."}</p>
                                    <Link to="/auth/login" className="underline">{auth?.isSetupRequired ? "Set up StepWise" : "Go to login"}</Link>
                                </div>}
                        </div>
                    </div>

                </div>
                <div className="col-span-6 flex items-center">
                    <div className="p-6 bg-auth-aside rounded-lg">
                        <img src="/images/svg/laidback.svg" className="w-9/12 mx-auto"></img>

                        <div className="bg-auth-tip p-4 text-center rounded-lg">
                            <div className="text-sm font-bold text-auth-tip-content tracking-loose">BUILT WITH:</div>
                            <img src="/images/svg/stack.svg" className="mt-4"/>
                        </div>
                    </div>

                </div>
            </div>
        </div>
    )
}
