import { observer } from "mobx-react-lite"
import { useContext } from "react"

import { Button } from "@/components/Button"
import { RunbookList } from "@/components/widgets/RunbookList/RunbookList"
import { Item, TabList, Tabs } from "@/components/Tabs"
import { WorkflowStepSettings } from "@/components/Workflow/StepSettings"
import { WorkflowStepList } from "@/components/Workflow/WorkflowStepList"
import { OrgContext, RootContext, WorkspaceContext } from "@/contexts"
import { Editor } from "@/widgets/Editor"
import { IconLayoutSidebarRightExpand, IconPlus, IconBook2, IconListDetails  } from "@tabler/icons-react"
import { Designer } from "@/widgets/Designer"
import { RunbookView } from "@/stores/WorkspaceCtx"
import { Tabs as AriaTabs, Tab, TabList as AriaTabList, TabPanel } from "@/components/AriaTabs/Tabs"
import { Icon } from "@/components/Icon"
import { AriaToggleButton } from "@/components/AriaToggleButton"
import { Tooltip, TooltipTrigger } from "@/components/Tooltip/Tooltip"
import { Panel } from "@/components/Panel/Panel"
import { ContextBar } from '../shell/ContextBar.js'

export const MainContent = observer(() => {
    const orgCtx = useContext(OrgContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const rootStore = useContext(RootContext)!
    const runbooks = rootStore.runbooks

    const runbook = workspaceCtx.activeRunbook
    const workflow = runbook?.workflow

    return (
        <div  style={{display: 'flex', flexDirection: 'row', flexGrow: 1, minHeight: 0}}>

            <Panel
                id="main-panel-right"
                className="bg-gray-50 dark:bg-zinc-900 border-r border-gray-300 dark:border-zinc-700 "
                initX={600}
            >
                <AriaTabs variant="secondary" orientation="vertical">
                    <div className="p-2 border-r border-gray-300 bg-gray-50">
                        <AriaTabList>
                            {tabsToInclude(!!workspaceCtx.activeRunbook)}
                        </AriaTabList>

                    </div>
                    <TabPanel id="RbL">
                        <div className="flex flex-col h-full">
                            <div className=" p-2 px-3 flex flex-row justify-between items-center">
                                <div className="tracking-widest font-medium">RUNBOOKS</div>
                                <TooltipTrigger>
                                    <Button variant="link" onClick={() => {
                                        console.log("Creating runbook for org", orgCtx.orgId)
                                        workspaceCtx.createRunbook(orgCtx.orgId!)
                                    }}>
                                        <div className="w-8 h-6 flex items-center justify-center">
                                            <IconPlus/>
                                        </div>

                                    </Button>
                                    <Tooltip placement="bottom">Create Runbook</Tooltip>
                                </TooltipTrigger>
                            </div>
                            <RunbookList/>
                        </div>
                    </TabPanel>
                    <TabPanel id="WfS">
                        <WorkflowStepList/>
                    </TabPanel>

                </AriaTabs>
            </Panel>
            <div
                className="h-full"
                style={{width: '100%', display: 'flex', flexDirection: 'column', minHeight: 0, overflow: 'hidden', flexGrow: 1}}
            >
                <ContextBar/>
                    <div className="h-full min-h-0">
                        {workspaceCtx.view == RunbookView.Runbook && <Editor doc={workspaceCtx?.activeRunbook?.doc}/>}
                        {workflow && workspaceCtx.view == RunbookView.Workflow && <Designer workflow={workflow} />}
                    </div>
            </div>
            {/*<Panel
                id="main-panel-right"
                className="
                    grow-0
                    shrink-0
                    dark:bg-zinc-900
                    border-l
                    border-gray-300
                    bg-gray-50
                    dark:bg-zinc-900
                    dark:border-zinc-700
                    dark:bg-zinc-900 "
                initX={200}
            >
                <AriaTabs variant="secondary" onSelectionChange={() => {}}>
                    <div className="flex items-center justify-between py-2">
                        <AriaTabList aria-label="Right Bar">
                            <Tab id="options">Options</Tab>
                            <Tab id="activity">Activity</Tab>
                        </AriaTabList>

                        <TooltipTrigger>
                            <AriaToggleButton isQuiet><Icon icon={IconLayoutSidebarRightExpand}/></AriaToggleButton>
                            <Tooltip placement="bottom">Expand</Tooltip>
                        </TooltipTrigger>
                    </div>
                    <TabPanel id="options">
                        <WorkflowStepSettings/>
                    </TabPanel>
                </AriaTabs>
                    </Panel> */}
        </div>
    )
})
MainContent.displayName = 'MainContent'

function tabsToInclude(runbookSelected: boolean) {
    const tabs = [
        <Tab id="RbL">
            <div className="flex justify-center flex-col text-center h-10 w-6">
                <IconBook2 className="h-7 w-7 mx-auto"/>

            </div>
        </Tab>
    ]

    runbookSelected && tabs.push(
        <Tab id="WfS">
            <div className="flex justify-center flex-col text-center h-10 w-6">
                <IconListDetails className="h-7 w-7 mx-auto"/>

            </div>
        </Tab>
    )

    return tabs
}
