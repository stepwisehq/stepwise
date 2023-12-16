import React, { useContext, useEffect, useLayoutEffect, useMemo } from 'react'
import { NodeViewWrapper, NodeViewProps, NodeViewContent, useEditor } from '@tiptap/react'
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
import { useStepWiseEditor } from '@/widgets/Editor/hooks'
import { StepWiseEditorContext } from '@/widgets/Editor/context'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'


function renderPlaceholder() {return(
    <div className="h-20">
        Oops.
    </div>
)}

export const Component =  observer((props: NodeViewProps) => {
    const ref = React.useRef<HTMLDivElement>(null)

    const editor = useContext(StepWiseEditorContext)

    const workspaceCtx = useContext(WorkspaceContext)!
    const workflow = workspaceCtx.activeWorkflow

    const stepId = props.node.attrs['id']
    const step = workflow?.stepsById.get(stepId)

    const stepSelected = computed( () => workflow?.selectedStep === step).get()

    useEffect(() => {
        if (props.selected) {
            workflow && (workflow.selectedStep = step ?? null)
        }
    }, [props.selected])

    useLayoutEffect(() => {
        const section = ref.current!.querySelector('section')!
        section.classList.add('prose')
        section.classList.add('prose-doc')
        section.classList.add('max-w-none')
        section.classList.add('dark:prose-invert')
    }, [])

    const selectNode = () => {
        const pos = props.getPos()
        editor?.tipTap.chain().setNodeSelection(pos).run()
    }

    return (
        <NodeViewWrapper
            draggable={true}
            onClick={workspaceCtx.mode == WorkspaceMode.Read ? selectNode : () => {} }
            className={
                clsx(
                    "hover:shadow-xl transition duration-75 ease-out hover:ease-in border rounded-md overflow-hidden box-content",
                    stepSelected ? 'ring-blue-400 ring-2' : 'border-gray-300'
                )
            }
            data-drag-handle
        >
            <div ref={ref}>
                {/* {workflow && step ? renderStep(workflow, step) : renderPlaceholder()} */}
                {/* <div className="h-2 bg-slate-100" contentEditable={false}></div> */}
                <NodeViewContent className="max-w-none px-4 py-2"/>
            </div>
            <div onClick={selectNode} className='drag-component'>
                {step && step instanceof PromptStep && step.flavor == PromptStepFlavor.Ack && <AckStep step={step}/>}
                {step && step instanceof PromptStep && step.flavor == PromptStepFlavor.Approval && <ApprovalStep step={step}/>}
                {step && step instanceof TaskStep && <TaskStepDisplay step={step}/>}
            </div>
        </NodeViewWrapper>
    )
})
Component.displayName = 'StepNodeView'