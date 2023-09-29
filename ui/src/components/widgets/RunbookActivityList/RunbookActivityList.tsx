import { GridList, Item } from "react-aria-components"
import { SwTable } from "@/components/Table/Table"
import { useWorkspaceCtx } from "@/contexts"
import { RunbookExecution } from "@/stores/Runbook"
import { ExecutionStatus } from "@/stores/WorkflowDefinition"
import { IconProgress, IconProgressCheck, IconProgressX } from "@tabler/icons-react"
import { Cell, Column, ResizableTableContainer, Row, TableBody, TableHeader } from "react-aria-components"

import './RunbookActivityList.css'
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { useNavigate } from "react-router-dom"

export const RunbookActivityList = ({executions}: {executions: RunbookExecution[]}) => {
    const workspaceCtx = useWorkspaceCtx()
    const navigate = useNavigate()

    return <>
        <GridList
            className="sw-activitylist"
            selectionMode="single"
            items={executions}
            selectedKeys={[workspaceCtx.activeRunbookExecution?.id ?? ""]}
            onSelectionChange={id => {
                if (id == 'all' || id.size == 0) return
                const key = id.entries().next().value[0]
                workspaceCtx.setActiveRunbookExecution(executions.find(e => e.id == key)!)
                navigate(`/${workspaceCtx.orgCtx.orgId}/1/runbook-execution/${key}`)
            }}
        >
            {item => <ActivityRow execution={item}/>}
        </GridList>
    </>
}

const ActivityRow = ({execution}: {execution: RunbookExecution}) => {
    const { executionStatus, id } = execution

    return <Item id={id} className="sw-activitylist-item">
        <SplitGroup>
            <div>
                <div>
                    <pre><span>#{id.substring(0, 6)}</span></pre>
                </div>
                <div>{execution.createdAt.toLocaleString()}</div>
            </div>
            <div className="ml-auto">
                {executionStatus == ExecutionStatus.Running && <div>
                    <IconProgress className="text-green-600"/>
                </div>}
                {executionStatus == ExecutionStatus.Succeeded && <div>
                    <IconProgressCheck className="text-green-600"/>
                </div>}
                {executionStatus == ExecutionStatus.Failed && <div>
                    <IconProgressX className="text-red-600"/>
                </div>}
            </div>
        </SplitGroup>
    </Item>
}