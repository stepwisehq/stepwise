import { ActionButton } from "@/components/ActionButton"
import { AriaButton } from "@/components/AriaButton/AriaButton"
import { Tab, TabList, Tabs } from "@/components/AriaTabs/Tabs"
import { Icon } from "@/components/Icon"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { Text } from "@/components/Text/Text"
import { OrgContext, WorkspaceContext } from "@/contexts"
import { RunbookView, WorkspaceCtx, WorkspaceMode } from "@/stores/WorkspaceCtx"
import { IconBook, IconEdit, IconExternalLink, IconFolder, IconListCheck, IconListDetails, IconPlayerPlay, IconSettings } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { useContext } from "react"


export const ContextBar = observer(() => {
    const orgCtx = useContext(OrgContext)!
    const workspaceCtx = useContext(WorkspaceContext)!

    const shouldShowViewTabs = !!workspaceCtx.activeRunbook
    const shouldShowReadControls = workspaceCtx.mode == WorkspaceMode.Read && workspaceCtx.activeRunbook
    const shouldShowWriteControls = workspaceCtx.mode == WorkspaceMode.Write && workspaceCtx.activeRunbook

    return (
        <div className="flex items-center justify-between px-4 h-12 border-b border-gray-300 grow-0 shrink-0 bg-gray-50 dark:border-zinc-700 dark:bg-zinc-900  dark:text-white" >
            <SplitGroup>
                <div className="flex items-center gap-20 h-full">
                    <ActionButton>
                        <IconFolder className="h-5 w-5 m-1"/>
                        <Text className='mr-3 only:ml-3'>Search box eventually but what width?</Text>
                    </ActionButton>
                    {shouldShowViewTabs ?
                        <Tabs>
                            <TabList aria-label="Runbook View" disabledKeys={['output']} onSelectionChange={(e) => workspaceCtx.setRunbookView(e == 'runbook' ? RunbookView.Runbook : RunbookView.Workflow)}>
                                <Tab id="runbook">
                                    <Icon icon={IconBook}/>
                                    <div>Runbook</div>
                                </Tab>
                                <Tab id="workflow">
                                    <Icon icon={IconListCheck}/>
                                    <div>Workflow</div>
                                </Tab>
                                <Tab id="output">
                                    <Icon icon={IconListDetails}/>
                                    <div>Output</div>
                                </Tab>
                            </TabList>
                        </Tabs> :
                    <></>}
                </div>
                <div>
                    {shouldShowReadControls ? readControls(workspaceCtx) : <></>}
                    {shouldShowWriteControls ? writeControls(workspaceCtx) : <></>}
                </div>
            </SplitGroup>
          </div>
    )
})
ContextBar.displayName = 'ContextBar'

function writeControls(workspace: WorkspaceCtx) {return (
    <div className="flex gap-2">
        <ActionButton isQuiet>
            <IconSettings className="h-5 w-5 m-1" />
        </ActionButton>
        <AriaButton isQuiet onPress={() => workspace.setMode(WorkspaceMode.Read)}>
            <Text className='mr-3 only:ml-3'>Close</Text>
        </AriaButton>
        <AriaButton variant="primary" onPress={() => workspace.publishActiveRunbook()}>
            <Text className='mr-3 only:ml-3'>Publish</Text>
        </AriaButton>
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