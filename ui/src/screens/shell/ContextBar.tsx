import { ActionButton } from "@/components/ActionButton"
import { Button } from "@/components/Button"
import { SearchField } from "@/components/Input/SearchField"
import { TextField } from "@/components/Input/TextField"
import { Link } from "@/components/Link"
import { ModalTrigger } from "@/components/Modal"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { Text } from "@/components/Text/Text"
import { OrgContext, WorkspaceContext } from "@/contexts"
import { WorkflowStore } from "@/stores/Workflow"
import { Workflow } from "@/stores/WorkflowDefinition"
import { WorkspaceCtx, WorkspaceMode } from "@/stores/WorkspaceCtx"
import { LoginWidget } from "@/widgets/Login"
import { IconEdit, IconFolder, IconPlayerPlay, IconSettings, IconShare } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { useContext } from "react"


export const ContextBar = observer(() => {
  const orgCtx = useContext(OrgContext)!
  const workspaceCtx = useContext(WorkspaceContext)!

    const shouldShowReadControls = workspaceCtx.mode == WorkspaceMode.Read && workspaceCtx.activeRunbook
    const shouldShowWriteControls = workspaceCtx.mode == WorkspaceMode.Write && workspaceCtx.activeRunbook

    return (
        <div className="flex items-center justify-between px-4 h-12 border-black border-y grow-0 shrink-0" >
            <SplitGroup>
                <div className="flex items-center gap-20">
                    <ActionButton>
                        <IconFolder className="h-5 w-5 m-1"/>
                        <Text className='mr-3 only:ml-3'>Search box eventually but what width?</Text>
                    </ActionButton>
                    <ul style={{listStyle: 'none', display: 'flex'}}>
                            <li className='underline' style={{display: 'inline-block', margin: '0 5px'}}>Runbook</li>
                            <li style={{display: 'inline-block', margin: '0 5px'}}>Workflow</li>
                            <li style={{display: 'inline-block', margin: '0 5px'}}>Log Output</li>
                    </ul>
                </div>
                <div>
                    {shouldShowReadControls ? readControls(workspaceCtx) : <></>}
                    {shouldShowWriteControls ? writeControls(workspaceCtx) : <></>}
                </div>
            </SplitGroup>
          </div>
    )
})

function writeControls(workspace: WorkspaceCtx) {return (
    <div className="flex gap-2">
        <ActionButton isQuiet>
            <IconSettings className="h-5 w-5 m-1" />
        </ActionButton>
        <ActionButton onPress={() => workspace.setMode(WorkspaceMode.Read)}>
            <Text className='mr-3 only:ml-3'>Publish</Text>
        </ActionButton>
    </div>
)}

function readControls(workspace: WorkspaceCtx) {
    const { workflow } = workspace.activeRunbook!

    return (
    <div className="flex gap-2">
        <ActionButton isQuiet onPress={() => workspace.setMode(WorkspaceMode.Write)}>
            <IconEdit className="h-5 w-5 m-1" />
        </ActionButton>
        <ActionButton isQuiet>
            <IconSettings className="h-5 w-5 m-1" />
        </ActionButton>
        <ActionButton isQuiet>
            <IconShare className="h-5 w-5 m-1" />
            <Text className='mr-3 only:ml-3'>Share</Text>
        </ActionButton>
        <ActionButton onPress={() => workflow && workspace.executeWorkflow(workflow)}>
            <IconPlayerPlay className="h-5 w-5 m-1" />
            <Text className='mr-3 only:ml-3'>Run</Text>
        </ActionButton>
    </div>
)}