import { LoginWidget } from "@/widgets/Login"
import { useNavigate, useSearchParams } from "react-router-dom"
import { Logo } from "@/components/Logo"
import { IconBulbFilled } from "@tabler/icons-react"
import { Link, RouterLink } from "@/components/Link"
import { GoogleLogo } from "@/components/icons/GoogleLogo"
import { SwIcon } from "@/components/Icon/Icon"
import { SwButton } from "@/components"
import { SwText } from "@/components/Text/Text"
import { useEffect, useState } from "react"
import { AuthInfoDto } from "@/client"
import { useRootStore } from "@/hooks/useStores"
import { SwRadio, SwRadioGroup } from "@/components/RadioGroup/RadioGroup"


export const LoginScreen = () => {
    const [params] = useSearchParams()
    const navigate = useNavigate()
    const root = useRootStore()
    const checkemail = params.get('checkemail')

    const [auth, setAuth] = useState<Nullable<AuthInfoDto>>(null)
    const [selectedDevelopmentUserId, setSelectedDevelopmentUserId] = useState<string>()
    const [developmentLoginPending, setDevelopmentLoginPending] = useState(false)
    const [developmentLoginError, setDevelopmentLoginError] = useState<string>()

    const getAuthMethods = async () => {
        const authInfo = await root.sw.authGet()
        setAuth(authInfo)
    }

    useEffect(() => {
        getAuthMethods()
    }, [])

    const continueTo = () => {
        const returnUrl = params.get('returnUrl')
        if (returnUrl) {
            navigate(returnUrl)
        } else {
            navigate('/')
        }
    }

    const googleAuth = auth?.methods.find(m => m.provider == 'Google')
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

        <div className="flex items-center px-3 w-screen h-screen justify-around radial-top-right  bg-gradient-to-r from-indigo-500/60 via-purple-400/60 to-pink-400/60 dark:from-indigo-900 dark:via-purple-900 dark:to-pink-900">
        <div className="max-w-6xl mx-auto grid grid-cols-12 gap-12 bg-white dark:bg-zinc-900 rounded-xl p-12 shadow-xl">
            <div className="col-span-6 p-8 flex items-center">
                <div>
                    {checkemail ? (
                        <div className="bg-green-100 p-2 rounded px-2 text-green-700 text-center font-bold mb-6">
                                <p>Check your Email for Confirmation!</p>
                        </div>

                    ) : <></>}
                    <Logo />
                    <div className="my-6 text-[2rem] font-medium text-indigo-800 dark:text-indigo-500 leading-6">Login</div>
                    <div className="mt-6 mb-6 text-gray-600 dark:text-zinc-100"><span className="text-black bg-yellow-300 py-1 px-2 font-bold">Log In</span> to your account or <Link className="underline"><RouterLink to="/auth/register">Register</RouterLink></Link> for a new one.</div>
                    {developmentUsers.length > 0 &&
                        <div className="mb-6 w-80 rounded-lg border border-indigo-200 bg-indigo-50/70 p-4 dark:border-indigo-800 dark:bg-indigo-950/40">
                            <SwRadioGroup
                                label="Development user"
                                value={selectedDevelopmentUser.id}
                                onChange={setSelectedDevelopmentUserId}
                                className="font-semibold text-indigo-950 dark:text-indigo-100">
                                {developmentUsers.map(user => <SwRadio key={user.id} value={user.id}>
                                    <span className="flex flex-col font-normal">
                                        <span className="font-semibold">
                                            {user.displayName}
                                            <span className="ml-2 text-xs font-normal text-indigo-700 dark:text-indigo-300">
                                                {user.isSysAdmin ? "System administrator" : "Member"}
                                            </span>
                                        </span>
                                        <span className="text-xs text-gray-600 dark:text-zinc-300">{user.userName}</span>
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
                            {developmentLoginError && <div className="mt-3 text-sm text-red-700 dark:text-red-300" role="alert">{developmentLoginError}</div>}
                        </div>
                    }
                    {googleAuth && <form action={googleAuth.entry!} method="POST">
                        <SwButton type="submit"><SwIcon icon={GoogleLogo}/><SwText>Continue with Google</SwText></SwButton>
                    </form>}
                    {(developmentUsers.length > 0 || googleAuth) && <div className="my-4 text-sm text-gray-500">or sign in with password</div>}
                    <div className="mt-4 w-72">
                        <LoginWidget onLogin={continueTo}/>
                    </div>
                </div>

            </div>
            <div className="col-span-6 flex items-center">
                <div className="p-6 bg-[rgb(238,242,255,0.5)] rounded-lg">
                    <img src="/images/svg/login.svg" className="w-9/12 mx-auto"></img>

                    <div className="bg-indigo-100 dark:bg-[rgb(238,242,255,0.3)] p-4 rounded-lg flex items-start">
                        <IconBulbFilled className="text-indigo-600 mr-3 w-24"/>
                        <div>
                        <div className="text-sm font-bold text-indigo-900 tracking-loose">ProTip: Did you know that most automated processes lack proper documentation?</div>
                        <div className="text-sm mt-3 text-indigo-900">StepWise has been meticulously crafted with a "Documentation First" approach, ensuring that your processes are always contextualized and devoid of any ambiguity.</div>
                        </div>


                    </div>
                </div>

            </div>
        </div>
        </div>
    )
}
