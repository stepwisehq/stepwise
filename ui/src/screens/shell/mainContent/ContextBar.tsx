import { SwActionButton } from "@/components/ActionButton"
import { SwButton } from "@/components/Button"
import { SwTab, SwTabList, SwTabs } from "@/components/Tabs/Tabs"
import { Icon } from "@/components/Icon"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { SwText } from "@/components/Text/Text"
import { OrgContext, WorkspaceContext } from "@/contexts"
import { RunbookView, WorkspaceCtx, WorkspaceMode } from "@/stores/WorkspaceCtx"
import { IconBook, IconCircleCheck, IconEdit, IconExternalLink, IconListCheck, IconListDetails, IconPlayerPlay, IconSettings } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { useContext } from "react"
import { SwIcon } from "@/components/Icon/Icon"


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

                    {shouldShowViewTabs ?
                        <SwTabs
                            disabledKeys={['output']}
                            onSelectionChange={(e: any) => workspaceCtx.setRunbookView(e == 'runbook' ? RunbookView.Runbook : RunbookView.Workflow)}
                        >
                            <SwTabList aria-label="Runbook View" >
                                <SwTab id="runbook">
                                    <Icon icon={IconBook}/>
                                    <div>Runbook</div>
                                </SwTab>
                                <SwTab id="workflow">
                                    <Icon icon={IconListCheck}/>
                                    <div>Workflow</div>
                                </SwTab>
                                {/* <SwTab id="output">
                                    <Icon icon={IconListDetails}/>
                                    <div>Output</div>
                                </SwTab> */}
                            </SwTabList>
                        </SwTabs> :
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
        {/* <SwActionButton isQuiet>
            <IconSettings className="h-5 w-5 m-1" />
        </SwActionButton> */}
        <SwButton isQuiet onPress={() => workspace.setMode(WorkspaceMode.Read)}>
            <SwText className='mr-3 only:ml-3'>Close</SwText>
        </SwButton>
        <SwButton variant="cta" onPress={() => workspace.publishActiveRunbook()}>
            <SwIcon icon={IconCircleCheck}/>
            <SwText className='mr-3 only:ml-3'>Publish</SwText>
        </SwButton>
    </div>
)}

function readControls(workspace: WorkspaceCtx) {
    const workflow = workspace.activeWorkflow

    return (
    <div className="flex gap-2">
        <SwActionButton isQuiet onPress={() => workspace.setMode(WorkspaceMode.Write)}>
            <Icon icon={IconEdit}/>
        </SwActionButton>
        {/* <SwActionButton isQuiet>
            <Icon icon={IconSettings}/>
        </SwActionButton>
        <SwActionButton isQuiet>
            <SwText>Share</SwText>
            <Icon icon={IconExternalLink}/>
        </SwActionButton> */}
        <SwButton variant="primary" onPress={() => workflow && workspace.executeRunbook(workspace.activeRunbook!)}>
            <SwIcon icon={IconPlayerPlay}/>
            <SwText>Run</SwText>
        </SwButton>
    </div>
    )}