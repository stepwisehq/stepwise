import { useContext } from "react"
import { StepWiseEditorContext } from "./context"
import { observer } from "mobx-react-lite"
import { IconBold } from "@tabler/icons-react"
import { ToggleButton } from "@/components/ToggleButton"
import { Bold, Code, H1, H2, Italic, Strike } from "./controls"


export const Controls = observer(() => {
    const editor = useContext(StepWiseEditorContext)

    const isActive = editor?.proseCache.obj.activeMarks.has(editor.tipTap.schema.marks['bold'])

    console.log(isActive)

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