import { observer } from "mobx-react-lite"
import { useContext } from "react"
import clsx from "clsx"

import { AlignTextCenter, AlignTextLeft, AlignTextRight, Bold, Code, CodeBlock, Embed, H1, H2, H3, Italic, BlockQuote, Strike, Alert, Table, AddRowAfter, AddColumnAfter, DeleteRow, DeleteColumn, MergeCells, HeaderRow, HeaderColumn, SplitCell, OrderedList, BulletList } from "./controls"
import { StepWiseEditorContext } from "./context"
import { SwButton } from "@/components"
import { Link } from "./controls/Link"
import { TableMenu } from "./controls/Table"
import { useWorkspaceCtx } from "@/contexts"
import { PresenceAvatars } from "./PresenceAvatars"


export const FormatBar = observer(() => {
    const editor = useContext(StepWiseEditorContext)
    const workspace = useWorkspaceCtx()

    const isCursorInStep = editor?.proseCache.obj.containingNodeTypes.has(editor.state.schema.nodes['swStep'])

    return (
        <div className={clsx("w-full min-w-0 flex p-1 gap-x-3 items-center", !editor?.isEditable && "hidden")}>
            <div className="min-w-0 flex-1 flex gap-x-3 overflow-x-auto sw-scroller--slim [&>div]:shrink-0">
                <div className="flex gap-x-0.5">
                    <Bold/>
                    <Italic/>
                    <Strike/>
                </div>
                <div className="flex gap-x-0.5">
                    <H1/>
                    <H2/>
                    <H3/>
                </div>
                <div className="flex gap-x-0.5">
                    <BulletList/>
                    <OrderedList/>
                </div>
                <div className="flex gap-x-0.5">
                    <AlignTextLeft/>
                    <AlignTextCenter/>
                    <AlignTextRight/>
                </div>
                <div className="flex gap-x-0.5">
                    <Code/>
                    <CodeBlock/>
                    <BlockQuote/>
                    <Alert/>
                    <Link/>
                    {/* <Step/> */}
                </div>
                 <div className="flex gap-x-0.5">
                    <Embed/>
                    <TableMenu/>
                </div>
            </div>
            {workspace.activePage?.isRunbook && <SwButton
                className="shrink-0 whitespace-nowrap"
                aria-label={isCursorInStep ? 'Unwrap Step' : 'Create Step from selection'}
                variant={isCursorInStep ? 'secondary' : 'primary'}
                size="sm"
                onPress={() => editor?.tipTap?.commands.toggleSwStep()}
            >
                {isCursorInStep ? 'Unwrap Step' : 'Create Step'}
            </SwButton>}
            <PresenceAvatars/>
        </div>

    )
})
