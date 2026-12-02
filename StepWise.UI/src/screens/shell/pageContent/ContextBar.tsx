import { observer } from "mobx-react-lite"

import { SwButton } from "@/components/Button"
import { SwTab, SwTabList, SwTabs } from "@/components/Tabs/Tabs"
import { Icon } from "@/components/Icon"
import { SwText } from "@/components/Text/Text"
import { useWorkspaceCtx } from "@/contexts"
import { WorkspaceCtx, WorkspaceMode } from "@/stores/WorkspaceCtx"
import { IconBook, IconChartBar, IconEdit, IconListCheck, IconListDetails, IconLogin, IconPlayerPlay } from "@tabler/icons-react"
import { SwIcon } from "@/components/Icon/Icon"
import { DialogTrigger } from "react-aria-components"
import { PageRenameModal } from "@/components/widgets/PageList/PageItemMenu"
import { useState } from "react"


export const ContextBar = observer(() => {
    const workspaceCtx = useWorkspaceCtx()

    const shouldShowViewTabs = !!workspaceCtx.activePage?.isRunbook
    const shouldShowReadControls = workspaceCtx.mode == WorkspaceMode.Read && workspaceCtx.activePage
    const shouldShowWriteControls = workspaceCtx.mode == WorkspaceMode.Write && workspaceCtx.activePage
    const shouldShowSummaryTab = workspaceCtx.mode == WorkspaceMode.Execute && !!workspaceCtx.activePage?.isRunbook

    return (
        <div
            className={`page-context-bar px-4 border-b border-control-border grow-0 shrink-0 text-content ${workspaceCtx.mode == WorkspaceMode.Write ? 'bg-surface-inverse text-content-inverse invert-tabs invert-buttons' : 'bg-shell-panel'}`}>
            <div className="page-context-layout">
                <div className="page-context-actions">
                    {shouldShowReadControls ? leftReadControls(workspaceCtx) : <></>}
                    {shouldShowWriteControls ? <LeftWriteControls/> : <></>}
                </div>
                <div className="page-context-view">
                    {shouldShowViewTabs ?
                        <SwTabs
                            size="sm"
                            disabledKeys={['output']}
                            onSelectionChange={(e: any) => workspaceCtx.setPageView(e)}
                        >
                            <SwTabList aria-label="Page View" className="flex-wrap justify-center">
                                <SwTab size="sm" id="Page">
                                    <Icon icon={IconBook}/>
                                    <div>Page</div>
                                </SwTab>
                                <SwTab size="sm" id="Workflow">
                                    <Icon icon={IconListCheck}/>
                                    <div>Workflow</div>
                                </SwTab>
                                <SwTab size="sm" id="Insights">
                                    <Icon icon={IconChartBar}/>
                                    <div>Insights</div>
                                </SwTab>
                                {shouldShowSummaryTab &&
                                <SwTab size="sm" id="Summary">
                                    <Icon icon={IconListDetails}/>
                                    <div>Summary</div>
                                </SwTab>}
                            </SwTabList>
                        </SwTabs> : <PageTitle workspace={workspaceCtx}/>}
                </div>
                <div className="page-context-actions page-context-actions--end">
                    {shouldShowReadControls ? rightReadControls(workspaceCtx) : <></>}
                    {shouldShowWriteControls ? rightWriteControls(workspaceCtx) : <></>}
                </div>
            </div>
          </div>
    )
})
ContextBar.displayName = 'ContextBar'

const LeftWriteControls = observer(() => {
    const workspace = useWorkspaceCtx()

    const title = workspace.activePage?.name ?? "--"

    let path = (workspace.activePage?.ancestors ?? []).map(r => r.name).join(" / ")

    return (
        <div className="flex gap-2 items-center min-h-0 min-w-0">
            <SwButton isQuiet appearance="outline" onPress={() => workspace.setActivePage(workspace.activePage, WorkspaceMode.Read)}>
                <SwIcon icon={IconLogin}/>
                <SwText className='mr-3 only:ml-3'>Exit</SwText>
            </SwButton>
            <div className="ml-2 min-w-0 truncate" title={[path, title].filter(Boolean).join(" / ")}>
            {path && <SwText className="text-sm text-content-inverse font-sm">{path} / </SwText>}
            <SwText className="text-2xl text-content-inverse font-sm">{title}</SwText>
            </div>
            <DialogTrigger>
            <SwButton variant="icon"><SwIcon icon={IconEdit} /></SwButton>
            <PageRenameModal page={workspace.activePage!}/>
            </DialogTrigger>
        </div>
    )
})

function leftReadControls(workspace: WorkspaceCtx) {
    return (
        <div className="flex gap-2">
            <SwButton isQuiet onPress={() => workspace.setActivePage(workspace.activePage, WorkspaceMode.Write)}>
                <Icon icon={IconEdit}/>
                <SwText>Edit</SwText>
            </SwButton>
        </div>
    )
}

function rightWriteControls(workspace: WorkspaceCtx) {

    return (
        <div className="flex gap-2">
            <SwButton variant="cta" onPress={() => workspace.publishActivePage()}>
                <SwIcon icon={IconLogin}/>
                <SwText className='mr-3 only:ml-3'>Publish</SwText>
            </SwButton>
        </div>
    )
}

function rightReadControls(workspace: WorkspaceCtx) {
    if (!workspace.activePage?.isRunbook) return null
    const workflow = workspace.activeWorkflow

    return (
    <div className="flex gap-2">
        <SwButton variant="primary" isDisabled={!workspace.activePage.currentPublication || !workflow?.stepList.length} onPress={() => workflow && workspace.executeRunbook(workspace.activePage!)}>
            <SwIcon icon={IconPlayerPlay}/>
            <SwText>Run</SwText>
        </SwButton>
    </div>
    )
}

const PageTitle = observer(({workspace}: {workspace: WorkspaceCtx}) => {
    const page = workspace.activePage
    if (!page) return null
    const path = page.ancestors.map(ancestor => ancestor.name).reverse().join(" / ")
    return <div className="min-w-0 truncate text-lg" title={[path, page.name].filter(Boolean).join(" / ")}>
        {path && <SwText className="text-content-muted">{path} /</SwText>}
        <SwText>{page.name}</SwText>
    </div>
})
