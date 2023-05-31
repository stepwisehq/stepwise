import { LoginWidget } from "@/widgets/Login"
import { useNavigate, useSearchParams } from "react-router-dom"

export const LoginScreen = () => {
    const [params, _] = useSearchParams()
    const navigate = useNavigate()

    const continueTo = () => {
        const continueTo = params.get('continueTo')
        if (continueTo) {
            navigate(continueTo)
        } else {
            navigate('/')
        }
    }

    return (
        <div className="flex items-center w-screen h-screen justify-around">
            <div className="w-80 h-80">
                <LoginWidget onLogin={continueTo}/>
            </div>
        </div>
    )
}