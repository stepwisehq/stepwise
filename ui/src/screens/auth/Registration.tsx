import { useNavigate, useSearchParams } from "react-router-dom"
import { RegistrationForm } from "./RegistrationForm"

export const RegistrationScreen = () => {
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
                <RegistrationForm onLogin={continueTo}/>
            </div>
        </div>
    )
}