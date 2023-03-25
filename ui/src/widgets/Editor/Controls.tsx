import { observer } from "mobx-react-lite"
import { Bold, Code, H1, H2, Italic, Strike } from "./controls"


export const Controls = observer(() => {
    return (
        <div className="w-full flex p-1 gap-x-6">
            <div className="flex gap-x-0.5">
                <Bold/>
                <Italic/>
                <Strike/>
                <Code/>
            </div>
            <div className="flex gap-x-0.5">
                <H1/>
                <H2/>
            </div>
        </div>
    )
})