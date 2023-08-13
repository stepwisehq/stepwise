import React, { useContext, useEffect, useMemo } from 'react'
import { NodeViewWrapper, NodeViewProps } from '@tiptap/react'
import { observer } from 'mobx-react-lite'
import clsx from 'clsx'
import { RootContext, WorkspaceContext } from '@/contexts'
import { Step, Workflow } from '@/stores/WorkflowDefinition'
import { WorkflowStepInfo } from '@/components/Workflow/StepInfo'
import { computed } from 'mobx'
import { useButton, usePress } from 'react-aria'


function renderStep(workflow: Workflow, step: Step) {
    return (<>
        {step ? <WorkflowStepInfo step={step} variant='chip' /> : renderPlaceholder()}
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
    console.log('Runbook', runbook)
    const workflow = workflows.workflowsByRef.get(workflows.refToKey(runbook.workflowRef))

    const stepId = props.node.attrs['step-id']
    const step = workflow?.stepsById.get(stepId)

    const selected = computed( () => workflow?.selectedStep === step).get()

    useEffect(() => {
        if (props.selected) {
            workflow && (workflow.selectedStep = step)
        }
    }, [props.selected])

    return (
        <NodeViewWrapper
            draggable={true}
            className={clsx(
                'text-white stepwise-step rounded bg-slate-600 w-1/4',
                props.selected ? 'ring-4 ring-blue-300' :
                selected ? 'ring-2 ring-blue-300' : '',
            )}
            data-drag-handle
        >
            {workflow && step ? renderStep(workflow, step) : renderPlaceholder()}
        </NodeViewWrapper>
    )
})
Component.displayName = 'StepNodeView'