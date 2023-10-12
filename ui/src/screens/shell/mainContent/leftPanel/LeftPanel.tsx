import { useContext } from "react"
import { observer } from "mobx-react-lite"

import { SwTabs as AriaTabs, SwTab, SwTabList as AriaTabList, SwTabPanel } from "@/components/Tabs/Tabs"
import { SwButton } from "@/components"
import { SwTooltip, SwTooltipTrigger } from "@/components/Tooltip/Tooltip"
import { OrgContext, useWorkspaceCtx } from "@/contexts"
import { RunbookList } from "@/components/widgets/RunbookList/RunbookList"
import { WorkflowStepList } from "./WorkflowStepList"
import { IconBook2, IconListDetails, IconPlus } from "@tabler/icons-react"


export const LeftPanel = observer(() => {
    const workspaceCtx = useWorkspaceCtx()
    const orgCtx = useContext(OrgContext)!

    return <>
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
    </>
})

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