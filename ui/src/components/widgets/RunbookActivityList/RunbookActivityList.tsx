import { GridList, Item } from "@/components/GridList/GridList"
import { SwTable } from "@/components/Table/Table"
import { useWorkspaceCtx } from "@/contexts"
import { RunbookExecution } from "@/stores/Runbook"
import { ExecutionStatus } from "@/stores/WorkflowDefinition"
import { IconProgress, IconProgressCheck, IconProgressX } from "@tabler/icons-react"
import { Cell, Column, ResizableTableContainer, Row, TableBody, TableHeader } from "react-aria-components"



export const RunbookActivityList = ({executions}: {executions: RunbookExecution[]}) => {
    const workspaceCtx = useWorkspaceCtx()

    return <GridList items={executions} onAction={id => workspaceCtx.setActiveRunbookExecution(executions.find(e => e.id == id)!)}>
        {item => <ActivityRow execution={item}/>}
    </GridList>
}

const ActivityRow = ({execution}: {execution: RunbookExecution}) => {
    const { executionStatus, id } = execution

    return <Item id={id}>
        <div className="flex items-center gap-4">
            <div>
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
            <div>
                <pre><span>{id.substring(0, 8)}</span></pre>
            </div>
            <div>{execution.createdAt.toLocaleString()}</div>
        </div>
    </Item>
}