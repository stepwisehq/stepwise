import { observer } from "mobx-react-lite"
import { useContext } from "react"

import { Button } from "@/components/Button"
import { RunbookList } from "@/components/widgets/RunbookList/RunbookList"
import { Item, TabList, Tabs } from "@/components/Tabs"
import { WorkflowStepSettings } from "@/components/Workflow/StepSettings"
import { WorkflowStepList } from "@/components/Workflow/WorkflowStepList"
import { OrgContext, RootContext, WorkspaceContext } from "@/contexts"
import { Editor } from "@/widgets/Editor"
import { IconLayoutSidebarRightExpand, IconPlus } from "@tabler/icons-react"
import { Designer } from "@/widgets/Designer"
import { RunbookView } from "@/stores/WorkspaceCtx"
import { Tabs as AriaTabs, Tab, TabList as AriaTabList } from "@/components/AriaTabs/Tabs"
import { Icon } from "@/components/Icon"
import { AriaToggleButton } from "@/components/AriaToggleButton"
import { Tooltip, TooltipTrigger } from "@/components/Tooltip/Tooltip"
import { Panel } from "@/components/Panel/Panel"


export const MainContent = observer(() => {
    const orgCtx = useContext(OrgContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const rootStore = useContext(RootContext)!
    const runbooks = rootStore.runbooks

    const runbook = workspaceCtx.activeRunbook
    const workflow = runbook?.workflow

    return (
        <div style={{display: 'flex', flexDirection: 'row', flexGrow: 1, minHeight: 0}}>
            <div className="px-1 bg-gray-50 dark:bg-zinc-900 border-r border-gray-300 dark:border-zinc-700 " style={{width: '250px', flexShrink: 0}}>
                <Tabs>
                <div className="flex justify-between w-full mb-1.5 items-center">
                    <TabList>
                        {tabsToInclude(!!workspaceCtx.activeRunbook)}
                    </TabList>
                    <TooltipTrigger>
                        <Button variant="link" onClick={() => {
                            console.log("Creating runbook for org", orgCtx.orgId)
                            workspaceCtx.createRunbook(orgCtx.orgId!)
                        }}>
                        <IconPlus/>
                        </Button>
                        <Tooltip placement="bottom">Create Runbook</Tooltip>
                    </TooltipTrigger>

                </div>
                </Tabs>
            </div>
            <div
                style={{width: '100%', display: 'flex', flexDirection: 'column', minHeight: 0, overflow: 'hidden', flexGrow: 1}}
            >
                {/* <div style={{flexGrow: 1, minHeight: 0, overflow: 'hidden', width: '700px'}}> */}
                    {workspaceCtx.view == RunbookView.Runbook && <Editor doc={workspaceCtx?.activeRunbook?.doc}/>}
                    {workflow && workspaceCtx.view == RunbookView.Workflow && <Designer workflow={workflow} />}
                {/* </div> */}
            </div>
            <Panel 
                id="main-panel-right" 
                className="
                    px-4
                    grow-0 
                    shrink-0 
                    dark:bg-zinc-900 
                    border-l 
                    border-gray-300 
                    bg-gray-50
                    dark:bg-zinc-900 
                    dark:border-zinc-700
                    dark:bg-zinc-900 " 
                initX={400}>
                <div className="flex items-center justify-between py-2">
                    <AriaTabs variant="secondary">
                        <AriaTabList aria-label="Right Bar" onSelectionChange={() => {}}>
                            <Tab id="options">Options</Tab>
                            <Tab id="activity">Activity</Tab>
                        </AriaTabList>
                    </AriaTabs>
                    <TooltipTrigger>
                        <AriaToggleButton isQuiet><Icon icon={IconLayoutSidebarRightExpand}/></AriaToggleButton>
                        <Tooltip placement="bottom">Expand</Tooltip>
                    </TooltipTrigger>
                </div>
                <WorkflowStepSettings/>
            </Panel>
        </div>
    )
})
MainContent.displayName = 'MainContent'

function tabsToInclude(runbookSelected: boolean) {
    const tabs = [
        <Item key="RbL" title="Runbooks">
            <RunbookList/>
        </Item>
    ]

    runbookSelected && tabs.push(
        <Item key="WfS" title="Steps">
            <WorkflowStepList/>
        </Item>
    )

    return tabs
}
