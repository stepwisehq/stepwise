import React, { useContext } from 'react'
import { NodeViewWrapper, NodeViewProps } from '@tiptap/react'
import { observer } from 'mobx-react-lite'
import clsx from 'clsx'
import { RootContext, WorkspaceContext } from '@/contexts'
import { State, Workflow } from '@/stores/WorkflowDefinition'
import { WorkflowStepInfo } from '@/components/Workflow/StepInfo'


function renderStep(workflow: Workflow, state: string) {
    const step = workflow.states.get(state)

    return (<>
        {step ? <WorkflowStepInfo step={step}/> : renderPlaceholder()}
    </>
)}

function renderPlaceholder() {return(
    <div className="h-20">
        Oops.
    </div>
)}

export const Component =  observer((props: NodeViewProps) => {
    const rootStore = useContext(RootContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const {runbooks, workflows} = rootStore

    const runbook = workspaceCtx.activeRunbook!
    const workflow = workflows.workflowsByRef.get(workflows.refToKey(runbook.workflow))

    const stepId = props.node.attrs['step-id']

    return (
        <NodeViewWrapper className={clsx('p-1.5 stepwise-step border border-black rounded bg-slate-200', props.selected && 'ring-4 ring-gray-300')} data-drag-handle>
            {workflow ? renderStep(workflow, stepId) : renderPlaceholder()}
        </NodeViewWrapper>
    )
})
Component.displayName = 'StepNodeView'