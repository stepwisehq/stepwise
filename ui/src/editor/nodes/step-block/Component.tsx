import React, { useContext, useEffect, useLayoutEffect, useMemo } from 'react'
import { NodeViewWrapper, NodeViewProps, NodeViewContent } from '@tiptap/react'
import { observer } from 'mobx-react-lite'
import clsx from 'clsx'
import { RootContext, WorkspaceContext } from '@/contexts'
import { PromptStep, PromptStepFlavor, AbstractStep, Workflow, TaskStep } from '@/stores/WorkflowDefinition'
import { WorkflowStepInfo } from '@/components/Workflow/StepInfo'
import { computed } from 'mobx'
import { useButton, usePress } from 'react-aria'
import { SwButton } from '@/components'
import { AckStep } from './AckStep'
import { ApprovalStep } from './ApprovalStep'
import { TaskStep as TaskStepDisplay } from './TaskStep'


function renderStep(workflow: Workflow, step: AbstractStep) {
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
    const ref = React.useRef<HTMLDivElement>(null)

    console.log(props.node.attrs)


    // const rootStore = useContext(RootContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    // const {runbooks, workflows} = rootStore

    const runbook = workspaceCtx.activeRunbook!
    const workflow = workspaceCtx.activeWorkflow
    // console.log('Runbook', runbook)
    // const workflow = workflows.workflowsByRef.get(workflows.refToKey(runbook.workflowRef))

    const stepId = props.node.attrs['id']
    const step = workflow?.stepsById.get(stepId)

    // const selected = computed( () => workflow?.selectedStep === step).get()

    // useEffect(() => {
    //     if (props.selected) {
    //         workflow && (workflow.selectedStep = step)
    //     }
    // }, [props.selected])

    useLayoutEffect(() => {
        const section = ref.current!.querySelector('section')!
        section.classList.add('prose')
        section.classList.add('prose-doc')
    }, [])

    return (
        <NodeViewWrapper
            draggable={true}
            className={clsx("border-slate-800 border rounded-md overflow-hidden -mx-2", props.selected && 'border-blue-400')}
            data-drag-handle
        >
            <div ref={ref}>
                {/* {workflow && step ? renderStep(workflow, step) : renderPlaceholder()} */}
                {/* <div className="h-2 bg-slate-100" contentEditable={false}></div> */}
                <NodeViewContent className="prose p-2"/>
            </div>
            {step && step instanceof PromptStep && step.flavor == PromptStepFlavor.Ack && <AckStep step={step}/>}
            {step && step instanceof PromptStep && step.flavor == PromptStepFlavor.Approval && <ApprovalStep step={step}/>}
            {step && step instanceof TaskStep && <TaskStepDisplay step={step}/>}
        </NodeViewWrapper>
    )
})
Component.displayName = 'StepNodeView'