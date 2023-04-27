import React, { useContext } from 'react'
import { NodeViewWrapper, NodeViewProps } from '@tiptap/react'
import { observer } from 'mobx-react-lite'
import { useEffect } from 'react'
import clsx from 'clsx'
import { RootContext, WorkspaceContext } from '@/contexts'
import { State, Workflow } from '@/stores/WorkflowDefinition'


function renderStep(workflow: Workflow, state: string) {
    const step = workflow.states.get(state)

    return (<>
    <span className="border-b-2 border-l-2 border-r-2 border-black inline-block rounded-b-md ml-5 px-2">{step?.name}</span>
    <div className="p-5">
        I'm a step!
    </div>
    <div className="w-full flex items-center justify-center mb-5">
        <div className="border-2 border-dashed border-black rounded w-1/2 h-20 flex items-center justify-center">
            <span className="text-lg font-semibold">Drop Image</span>
        </div>
    </div>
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
        <NodeViewWrapper className={clsx('stepwise-step border-2 border-black rounded', props.selected && 'ring-4 ring-gray-300')} data-drag-handle>
            {workflow ? renderStep(workflow, stepId) : renderPlaceholder()}
        </NodeViewWrapper>
    )
})
Component.displayName = 'StepNodeView'