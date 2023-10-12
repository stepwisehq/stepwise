import { observer } from "mobx-react-lite"
import { useContext, useEffect } from "react"
import { IconLayoutSidebarRightExpand, IconPlus, IconBook2, IconListDetails  } from "@tabler/icons-react"

import { SwButton } from "@/components/Button/index.js"
import { RunbookList } from "@/components/widgets/RunbookList/RunbookList"
import { WorkflowStepSettings } from "@/components/Workflow/StepSettings"
import { WorkflowStepList } from "@/components/Workflow/WorkflowStepList"
import { RunbookActivityList } from "@/components/widgets/RunbookActivityList/RunbookActivityList.js"
import { OrgContext, RootContext, WorkspaceContext } from "@/contexts"
import { Editor } from "@/widgets/Editor"
import { Designer } from "@/widgets/Designer"
import { RunbookView, WorkspaceMode } from "@/stores/WorkspaceCtx"
import { SwTabs as AriaTabs, SwTab, SwTabList as AriaTabList, SwTabPanel } from "@/components/Tabs/Tabs.js"
import { Icon } from "@/components/Icon"
import { SwToggleButton } from "@/components/ToggleButton/index.js"
import { SwTooltip, SwTooltipTrigger } from "@/components/Tooltip/Tooltip"
import { SwPanel } from "@/components/Panel/Panel"
import { ContextBar } from '../shell/ContextBar.js'
import { ExecutionStatusBar } from "./ExecutionStatusBar.js"
import { StepPanel } from "@/components/Workflow/StepPanel.js"
import './MainContent.css'

export const MainContent = observer(() => {
    const orgCtx = useContext(OrgContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const rootStore = useContext(RootContext)!
    const runbooks = rootStore.runbooks

    const execution = workspaceCtx.activeRunbookExecution
    const runbook = workspaceCtx.activeRunbook
    const workflow = runbook?.workflow

    const doc =  execution?.doc ?? runbook?.doc

    return (
        <div  style={{display: 'flex', flexDirection: 'row', flexGrow: 1, minHeight: 0}}>

            <div
                className="bg-gray-50 w-[20%] min-w-[320px] flex-none dark:bg-zinc-900 border-r border-gray-300 dark:border-zinc-700"
            >
                <AriaTabs variant="compact" orientation="vertical">
                    <div className="dark:bg-zinc-800 border-r border-gray-300 dark:border-gray-700 bg-gray-50">
                        <AriaTabList variant="compact">
                            {tabsToInclude(!!workspaceCtx.activeRunbook)}
                        </AriaTabList>

                    </div>
                    <SwTabPanel id="RbL">
                        <div className="flex flex-col h-full">
                            <div className=" p-2 px-3 flex flex-row justify-between items-center">
                                <div className="tracking-widest font-medium dark:text-zinc-200">RUNBOOKS</div>
                                <SwTooltipTrigger>
                                    <SwButton variant="link" onPress={() => {
                                        console.log("Creating runbook for org", orgCtx.orgId)
                                        workspaceCtx.createRunbook(orgCtx.orgId!)
                                    }}>
                                        <div className="w-8 h-6 flex items-center justify-center">
                                            <IconPlus/>
                                        </div>

                                    </SwButton>
                                    <SwTooltip placement="bottom">Create Runbook</SwTooltip>
                                </SwTooltipTrigger>
                            </div>
                            <RunbookList/>
                        </div>
                    </SwTabPanel>
                    <SwTabPanel id="WfS">
                        <WorkflowStepList/>
                    </SwTabPanel>

                </AriaTabs>
            </div>
            <div
                id="main-content-center"
                className="h-full"
                style={{width: '100%', display: 'flex', flexDirection: 'column', minHeight: 0, flexGrow: 1, overflow: 'hidden', minWidth: '600px', flexBasis: 0}}
            >
                <ContextBar/>
                {workspaceCtx.mode == WorkspaceMode.Execute && runbook?.workflow?.state && <>
                    <div className="shrink-0 min-h-0 flex flex-col">
                        <ExecutionStatusBar execution={runbook.workflow!} />
                    </div>
                </>}
                <div className="h-full min-h-0">
                    {workspaceCtx.view == RunbookView.Runbook && <Editor doc={workspaceCtx.activeDoc}/>}
                    {workflow && workspaceCtx.view == RunbookView.Workflow && <Designer workflow={workflow} />}
                </div>
            </div>
            <SwPanel
                id="main-panel-right"
                className="
                    grow-1
                    shrink-1
                    min-w-[300px]
                    dark:bg-zinc-900
                    border-l
                    border-gray-300
                    bg-gray-50
                    dark:bg-zinc-900
                    dark:border-zinc-700
                    dark:bg-zinc-900"
                initX={400}
                axis="left"
            >
            {workspaceCtx.activeRunbook && <AriaTabs onSelectionChange={() => {}}>
                    <div className="flex items-center justify-between py-2">
                        <AriaTabList aria-label="Right Bar">
                            <SwTab id="options">Options</SwTab>
                            <SwTab id="activity">Activity</SwTab>
                        </AriaTabList>

                        <SwTooltipTrigger>
                            <SwToggleButton isQuiet><Icon icon={IconLayoutSidebarRightExpand}/></SwToggleButton>
                            <SwTooltip placement="bottom">Expand</SwTooltip>
                        </SwTooltipTrigger>
                    </div>
                    <SwTabPanel id="options">
                        <StepPanel/>
                    </SwTabPanel>
                    <SwTabPanel id="activity">
                        <ActivityTab/>
                    </SwTabPanel>
                </AriaTabs>}
            </SwPanel>
        </div>
    )
})
MainContent.displayName = 'MainContent'

function tabsToInclude(runbookSelected: boolean) {
    const tabs = [
        <SwTab id="RbL" variant="compact">
            <div className="flex justify-center flex-col text-center h-10 w-6">
                <IconBook2 className="h-7 w-7 mx-auto"/>

            </div>
        </SwTab>
    ]

    runbookSelected && tabs.push(
        <SwTab id="WfS" variant="compact">
            <div className="flex justify-center flex-col text-center h-10 w-6">
                <IconListDetails className="h-7 w-7 mx-auto"/>

            </div>
        </SwTab>
    )

    return tabs
}


const ActivityTab = observer(() => {
    const workspaceCtx = useContext(WorkspaceContext)!
    const rootStore = useContext(RootContext)!
    const runbooks = rootStore.runbooks

    const runbook = workspaceCtx.activeRunbook
    const workflow = runbook?.workflow

    useEffect(() => {
        runbooks.loadRunbookExecutions(runbook!)
    }, [runbook])

    return <div className="h-full sw-scroller--slim"><RunbookActivityList executions={runbook?.executions || []}/></div>
})