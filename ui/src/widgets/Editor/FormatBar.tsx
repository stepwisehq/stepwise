import { observer } from "mobx-react-lite"
import { AlignTextCenter, AlignTextLeft, AlignTextRight, Bold, Code, Embed, H1, H2, H3, Italic, BlockQuote, Strike, Alert, Table, AddRowAfter, AddColumnAfter, DeleteRow, DeleteColumn, MergeCells, HeaderRow, HeaderColumn, SplitCell, Step } from "./controls"
import { useContext } from "react"
import { WorkspaceContext } from "@/contexts"
import { WorkspaceMode } from "@/stores/WorkspaceCtx"
import { StepWiseEditorContext } from "./context"
import clsx from "clsx"


export const FormatBar = observer(() => {
    const editor = useContext(StepWiseEditorContext)

    return (
        <div className={clsx("w-full flex p-1 gap-x-6", !editor?.isEditable && "hidden")}>
            <div className="flex gap-x-0.5">
                <Bold/>
                <Italic/>
                <Strike/>

            </div>
            <div className="flex gap-x-0.5">
                <Code/>
                <BlockQuote/>
                <Alert/>
                <Step/>
            </div>
            <div className="flex gap-x-0.5">
                <H1/>
                <H2/>
                <H3/>
            </div>
            <div className="flex gap-x-0.5">
                <AlignTextLeft/>
                <AlignTextCenter/>
                <AlignTextRight/>
            </div>
            <div className="flex gap-x-0.5">
                <Embed/>
            </div>
            <div className="flex gap-x-0.5">
                <Table/>
                <AddRowAfter/>
                <AddColumnAfter/>
                <DeleteRow/>
                <DeleteColumn/>
                <HeaderRow/>
                <HeaderColumn/>
                <MergeCells/>
                <SplitCell/>
            </div>
        </div>
    )
})