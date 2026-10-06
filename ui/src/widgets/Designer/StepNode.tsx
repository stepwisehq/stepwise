import { WorkflowStepInfo } from '@/components/Workflow/StepInfo'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'
import { observer } from 'mobx-react-lite'
import { Handle, Position, type NodeProps } from '@xyflow/react'
import type { WorkflowNode } from './util'

export const StepNode = observer(({ data }: NodeProps<WorkflowNode>) => (
    <>
        <Handle type="target" position={Position.Top} />
        <div className="rounded bg-slate-200 border border-black p-1">
            <WorkflowStepInfo mode={WorkspaceMode.Read} step={data.step} />
        </div>
        <Handle type="source" position={Position.Bottom} id="a" />
    </>
))
