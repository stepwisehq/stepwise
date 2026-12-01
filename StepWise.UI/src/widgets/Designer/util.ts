import type { Edge, Node } from '@xyflow/react'
import { AbstractStep, Workflow } from '@/stores/WorkflowDefinition'

export type WorkflowNode = Node<{ step: AbstractStep; label: string }, 'step'>

export function WorkflowToNodes(workflow: Workflow): [WorkflowNode[], Edge[]] {
    const nodes: WorkflowNode[] = workflow.stepList.map((step, index) => ({
        id: step.id,
        type: 'step',
        position: { x: 0, y: index * 100 },
        data: { step, label: step.id },
    }))
    const edges: Edge[] = workflow.stepList.flatMap(step =>
        step.next ? [{ id: step.id, source: step.id, target: step.next.id }] : []
    )

    return [nodes, edges]
}
