import { useContext } from "react"
import { observer } from "mobx-react-lite"

import { SwTabs as AriaTabs, SwTab, SwTabList as AriaTabList, SwTabPanel } from "@/components/Tabs/Tabs"
import { SwButton } from "@/components"
import { SwTooltip, SwTooltipTrigger } from "@/components/Tooltip/Tooltip"
import { OrgContext, useWorkspaceCtx } from "@/contexts"
import { PageList } from "@/components/widgets/RunbookList/RunbookList"
import { WorkflowStepList } from "./WorkflowStepList"
import { IconBook2, IconFileText, IconListCheck, IconListDetails, IconPlus } from "@tabler/icons-react"
import { SwIcon } from "@/components/Icon/Icon"
import { WorkspaceMode } from '@/stores/WorkspaceCtx'
import { SwMenu, SwMenuItem, SwMenuTrigger } from "@/components/Menu/Menu"
import { SwPopover } from "@/components/Popover/Popover"
import { SwText } from "@/components/Text/Text"


export const LeftPanel = observer(() => {
    const workspaceCtx = useWorkspaceCtx()
    const orgCtx = useContext(OrgContext)!

    if (workspaceCtx.mode == WorkspaceMode.Write)
        return (
            <WorkflowStepList/>
        )
    else return (
        <div className="flex flex-col h-full">
            <div className=" p-2 px-3 flex flex-row justify-between items-center">
                <div className="tracking-wide text-3xl font-medium dark:text-zinc-200">Knowledge</div>
                <SwMenuTrigger>
                    <SwButton variant="link" aria-label="Create knowledge item">
                        <div className="w-8 h-8 rounded-full bg-indigo-600 text-white flex items-center justify-center">
                            <IconPlus size="18"/>
                        </div>
                    </SwButton>
                    <SwPopover>
                        <div className="p-2">
                            <SwMenu onAction={key => workspaceCtx.createPage(key == 'runbook')}>
                                <SwMenuItem id="document">
                                    <SwIcon icon={IconFileText}/><SwText slot="label">New document</SwText>
                                </SwMenuItem>
                                <SwMenuItem id="runbook">
                                    <SwIcon icon={IconListCheck}/><SwText slot="label">New runbook</SwText>
                                </SwMenuItem>
                            </SwMenu>
                        </div>
                    </SwPopover>
                </SwMenuTrigger>
            </div>
            <PageList/>
        </div>
    )




})

function tabsToInclude(pageSelected: boolean) {
    const tabs = [
        <SwTab id="RbL" variant="compact">
            <SwIcon icon={IconBook2}/>
        </SwTab>
    ]

    pageSelected && tabs.push(
        <SwTab id="WfS" variant="compact">
            <SwIcon icon={IconListDetails} />
        </SwTab>
    )

    return tabs
}
