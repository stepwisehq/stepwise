import { GridList, GridListItem } from "react-aria-components"

import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { useWorkspaceCtx } from "@/contexts"
import { RunbookExecution } from "@/stores/Page"
import { ExecutionStatus } from "@/stores/WorkflowDefinition"
import { WorkspaceMode } from "@/stores/WorkspaceCtx"
import { IconProgress, IconProgressCheck, IconProgressX } from "@tabler/icons-react"

import './RunbookActivityList.css'
import { observer } from "mobx-react-lite"

export const RunbookActivityList = observer(({executions}: {executions: RunbookExecution[]}) => {
    const workspaceCtx = useWorkspaceCtx()

    const selectKeys = workspaceCtx.mode == WorkspaceMode.Execute ?
        [workspaceCtx.activeRunbookExecution?.id ?? ""] :
        []

    return <>
        <GridList
            aria-label="Runbook executions"
            className="sw-activitylist"
            selectionMode="single"
            items={executions}
            selectedKeys={selectKeys}
            onSelectionChange={id => {
                if (id == 'all' || id.size == 0) return
                const key = id.values().next().value
                workspaceCtx.setActiveRunbookExecution(executions.find(e => e.id == key)!)
            }}
        >
            {item => <ActivityRow execution={item}/>}
        </GridList>
    </>
})

const ActivityRow = observer(({execution}: {execution: RunbookExecution}) => {
    const { executionStatus, id } = execution

    return <GridListItem
        id={id}
        textValue={`Execution ${id}, ${executionStatus}, ${execution.createdAt.toLocaleString()}`}
        className="sw-activitylist-item bg-surface"
    >
        <SplitGroup>
            <div>
                <div>
                    <pre><span className="text-sm font-bold font-mono">#{id.substring(0, 6)}</span></pre>
                </div>
                <div>{execution.createdAt.toLocaleString()}</div>
            </div>
            <div className="ml-auto">
                {executionStatus == ExecutionStatus.Running && <div>
                    <IconProgress className="text-warning bg-warning-subtle rounded-full animate-spin"/>
                </div>}
                {executionStatus == ExecutionStatus.Succeeded && <div>
                    <IconProgressCheck className="text-positive-fill-on bg-positive-fill rounded-full"/>
                </div>}
                {executionStatus == ExecutionStatus.Failed && <div>
                    <IconProgressX className="text-danger-fill-on bg-danger-fill rounded-full"/>
                </div>}
            </div>
        </SplitGroup>
    </GridListItem>
})
