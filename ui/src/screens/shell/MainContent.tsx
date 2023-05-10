import { observer } from "mobx-react-lite"
import { useContext } from "react"

import { Button } from "@/components/Button"
import { RunbookList } from "@/components/RunbookList"
import { Item, TabList, Tabs } from "@/components/Tabs"
import { StepSettings } from "@/components/Workflow/StepSettings"
import { WorkflowStepList } from "@/components/Workflow/WorkflowStepList"
import { OrgContext, RootContext, WorkspaceContext } from "@/contexts"
import { Editor } from "@/widgets/Editor"
import { IconPlus } from "@tabler/icons-react"
import { Designer } from "@/widgets/Designer"
import { RunbookView } from "@/stores/WorkspaceCtx"


export const MainContent = observer(() => {
    const orgCtx = useContext(OrgContext)!
    console.log(orgCtx)
    const workspaceCtx = useContext(WorkspaceContext)!
    const rootStore = useContext(RootContext)!
    const runbooks = rootStore.runbooks

    const runbook = workspaceCtx.activeRunbook
    const workflow = runbook?.workflow

    return (
        <div style={{display: 'flex', flexDirection: 'row', flexGrow: 1, minHeight: 0}}>
            <div className="px-4" style={{width: '300px', flexShrink: 0}}>
                <Tabs>
                <div className="flex justify-between w-full mb-1.5 items-center">
                    <TabList>
                        {tabsToInclude(!!workspaceCtx.activeRunbook)}
                    </TabList>
                    <Button variant="link" onClick={() => {
                        console.log("Creating runbook for org", orgCtx.orgId)
                        runbooks.create(orgCtx.orgId!, 1, 'Runbook')
                    }}>
                        <IconPlus/>
                    </Button>
                </div>
                </Tabs>
            </div>
            <div className="mt-2" style={{display: 'flex', flexDirection: 'column', minHeight: 0}}>
                <div style={{flexGrow: 1, minHeight: 0, overflow: 'hidden', width: '700px'}} className='border-black border-t border-l border-r rounded-t'>
                {workspaceCtx.view == RunbookView.Runbook && <Editor doc={workspaceCtx?.activeRunbook?.doc}/>}
                {workflow && workspaceCtx.view == RunbookView.Workflow && <Designer workflow={workflow} />}
                </div>
            </div>
            <div style={{width: '300px', padding: '20px', flexGrow: 0}}>
                <StepSettings/>
            </div>
        </div>
    )
})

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
