import { ActionButton } from "@/components/ActionButton"
import { AriaButton } from "@/components/AriaButton/AriaButton"
import { Tab, TabList, Tabs } from "@/components/AriaTabs/Tabs"
import { Button } from "@/components/Button"
import { Icon } from "@/components/Icon"
import { SearchField } from "@/components/Input/SearchField"
import { TextField } from "@/components/Input/TextField"
import { Link } from "@/components/Link"
import { ModalTrigger } from "@/components/Modal"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { Text } from "@/components/Text/Text"
import { OrgContext, WorkspaceContext } from "@/contexts"
import { WorkflowStore } from "@/stores/Workflow"
import { Workflow } from "@/stores/WorkflowDefinition"
import { RunbookView, WorkspaceCtx, WorkspaceMode } from "@/stores/WorkspaceCtx"
import { LoginWidget } from "@/widgets/Login"
import { IconBook, IconCheckbox, IconChecklist, IconChecks, IconCheckupList, IconEdit, IconExternalLink, IconFolder, IconGraph, IconListCheck, IconListDetails, IconPlayerPlay, IconSettings, IconShare } from "@tabler/icons-react"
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
                    <Tabs>
                        <TabList aria-label="Runbook View" disabledKeys={['output']} onSelectionChange={(e) => workspaceCtx.setRunbookView(e == 'runbook' ? RunbookView.Runbook : RunbookView.Workflow)}>
                            <Tab id="runbook"><Icon icon={IconBook}/>Runbook</Tab>
                            <Tab id="workflow"><Icon icon={IconListCheck}/>Workflow</Tab>
                            <Tab id="output"><Icon icon={IconListDetails}/>Output</Tab>
                        </TabList>
                    </Tabs>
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
            <Icon icon={IconEdit}/>
        </ActionButton>
        <ActionButton isQuiet>
            <Icon icon={IconSettings}/>
        </ActionButton>
        <ActionButton isQuiet>
            <Text>Share</Text>
            <Icon icon={IconExternalLink}/>
        </ActionButton>
        <AriaButton variant="primary" onPress={() => workflow && workspace.executeWorkflow(workflow)}>
            <Icon icon={IconPlayerPlay}/>
            <Text>Run</Text>
        </AriaButton>
    </div>
)}