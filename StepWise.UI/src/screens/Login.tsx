import { RoutePath } from '@/routePaths'
import { LoginWidget } from "@/widgets/Login"
import { useNavigate, useSearch } from "@tanstack/react-router"
import { Logo } from "@/components/Logo"
import { IconBulbFilled } from "@tabler/icons-react"
import { Link } from "@/components/Link"
import { GoogleLogo } from "@/components/icons/GoogleLogo"
import { SwIcon } from "@/components/Icon/Icon"
import { SwButton } from "@/components"
import { SwText } from "@/components/Text/Text"
import { useState } from "react"
import { useRootStore } from "@/hooks/useStores"
import { SwRadio, SwRadioGroup } from "@/components/RadioGroup/RadioGroup"
import { getAuthReturnPath, isSpaReturnPath } from "./auth/navigation"
import { AuthDiscoveryStatus, useAuthDiscovery } from "./auth/useAuthDiscovery"
import { SetupForm } from "./auth/SetupForm"


export const LoginScreen = () => {
    const params = useSearch({from: RoutePath.AuthLogin})
    const navigate = useNavigate()
    const root = useRootStore()
    const checkemail = params.checkemail

    const { auth, isLoading, hasError, refresh } = useAuthDiscovery()
    const [selectedDevelopmentUserId, setSelectedDevelopmentUserId] = useState<string>()
    const [developmentLoginPending, setDevelopmentLoginPending] = useState(false)
    const [developmentLoginError, setDevelopmentLoginError] = useState<string>()

    const returnUrl = getAuthReturnPath(params.returnUrl)
    const continueTo = () => {
        navigate({ href: returnUrl, reloadDocument: !isSpaReturnPath(returnUrl) })
    }

    const googleEntry = auth?.methods.find(m => m.provider == 'Google')?.entry
    const googleAuth = googleEntry && new URL(googleEntry)
    if (googleAuth) googleAuth.searchParams.set('returnUrl', returnUrl)
    const developmentUsers = auth?.developmentUsers ?? []
    const selectedDevelopmentUser = developmentUsers.find(user => user.id == selectedDevelopmentUserId) ?? developmentUsers[0]

    const developmentLogin = async () => {
        if (!selectedDevelopmentUser) return

        setDevelopmentLoginPending(true)
        setDevelopmentLoginError(undefined)

        try {
            await root.auth.developmentLogin(selectedDevelopmentUser.id)
            continueTo()
        } catch {
            setDevelopmentLoginError("Development sign-in failed. Refresh the page and try again.")
        } finally {
            setDevelopmentLoginPending(false)
        }
    }

    return (

        <div className="flex items-center px-3 min-h-screen py-6 justify-around radial-top-right  bg-gradient-to-r from-login-gradient-start via-login-gradient-middle to-login-gradient-end">
        <div className="max-w-6xl mx-auto grid grid-cols-12 gap-6 md:gap-12 bg-surface rounded-xl p-4 md:p-12 shadow-xl">
            <div className="col-span-12 md:col-span-6 p-4 md:p-8 flex items-center">
                <div>
                    {checkemail ? (
                        <div className="bg-positive-subtle p-2 rounded-control px-2 text-positive text-center font-bold mb-6">
                                <p>Check your Email for Confirmation!</p>
                        </div>

                    ) : <></>}
                    <Logo />
                    <h1 className="my-6 text-[2rem] font-medium text-auth-heading leading-tight">{auth?.isSetupRequired ? "Welcome to StepWise" : "Login"}</h1>
                    {isLoading || hasError ? <AuthDiscoveryStatus isLoading={isLoading} refresh={refresh} /> : auth?.isSetupRequired ? <>
                        <p className="text-content-muted">Create your administrator account to get started.</p>
                        <SetupForm onLogin={continueTo} onUnavailable={refresh} />
                    </> : <>
                    <div className="mt-6 mb-6 text-content-muted"><span className="text-auth-highlight-content bg-auth-highlight py-1 px-2 font-bold">Log In</span> to your account.{auth?.isRegistrationAllowed && <> Or <Link to="/auth/register" className="underline">Register</Link> for a new one.</>}</div>
                    {developmentUsers.length > 0 &&
                        <div className="mb-6 w-80 rounded-lg border border-control-border bg-accent-subtle p-4">
                            <SwRadioGroup
                                label="Development user"
                                value={selectedDevelopmentUser.id}
                                onChange={setSelectedDevelopmentUserId}
                                className="font-semibold text-content">
                                {developmentUsers.map(user => <SwRadio key={user.id} value={user.id}>
                                    <span className="flex flex-col font-normal">
                                        <span className="font-semibold">
                                            {user.displayName}
                                            <span className="ml-2 text-xs font-normal text-accent">
                                                {user.isSysAdmin ? "System administrator" : "Member"}
                                            </span>
                                        </span>
                                        <span className="text-xs text-content-muted">{user.userName}</span>
                                    </span>
                                </SwRadio>)}
                            </SwRadioGroup>
                            <SwButton
                                className="mt-4 w-full"
                                variant="primary"
                                isDisabled={developmentLoginPending}
                                onPress={developmentLogin}>
                                {developmentLoginPending ? "Signing in…" : `Sign in as ${selectedDevelopmentUser.displayName}`}
                            </SwButton>
                            {developmentLoginError && <div className="mt-3 text-sm text-danger" role="alert">{developmentLoginError}</div>}
                        </div>
                    }
                    {googleAuth && <form action={googleAuth.href} method="POST">
                        <SwButton type="submit"><SwIcon icon={GoogleLogo}/><SwText>Continue with Google</SwText></SwButton>
                    </form>}
                    {(developmentUsers.length > 0 || googleAuth) && <div className="my-4 text-sm text-content-subtle">or sign in with password</div>}
                    <div className="mt-4 w-72">
                        <LoginWidget onLogin={continueTo}/>
                    </div>
                    </>}
                </div>

            </div>
            <div className="hidden md:flex col-span-6 items-center">
                <div className="p-6 bg-auth-aside rounded-lg">
                    <img src="/images/svg/login.svg" className="w-9/12 mx-auto"></img>

                    <div className="bg-auth-tip p-4 rounded-lg flex items-start">
                        <IconBulbFilled className="text-accent mr-3 w-24"/>
                        <div>
                        <div className="text-sm font-bold text-auth-tip-content tracking-loose">ProTip: Did you know that most automated processes lack proper documentation?</div>
                        <div className="text-sm mt-3 text-auth-tip-content">StepWise has been meticulously crafted with a "Documentation First" approach, ensuring that your processes are always contextualized and devoid of any ambiguity.</div>
                        </div>


                    </div>
                </div>

            </div>
        </div>
        </div>
    )
}
