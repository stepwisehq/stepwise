import { useEffect, useMemo } from 'react'
import {
    ReactFlow,
    MiniMap,
    Controls,
    Background,
    useNodesState,
    useEdgesState,
} from '@xyflow/react'

import '@xyflow/react/dist/style.css'
import { StepNode } from './StepNode'
import { Workflow } from '@/stores/WorkflowDefinition'
import { observer } from 'mobx-react-lite'
import { WorkflowToNodes, type WorkflowNode } from './util'
import { computed } from 'mobx'

export interface DesignerProps {
    workflow: Workflow
}

export const Designer = observer(({ workflow }: DesignerProps) => {
    const [wfNodes, wfEdges] = useMemo(() => computed(() => WorkflowToNodes(workflow)), [workflow]).get()

    const [nodes, setNodes, onNodesChange] = useNodesState<WorkflowNode>(wfNodes)
    const [edges, setEdges, onEdgesChange] = useEdgesState(wfEdges)

    const nodeTypes = useMemo(() => ({ step: StepNode }), [])
    const defaultViewport = { x: 300, y: 100, zoom: 1 }

    useEffect(() => {
        setNodes(wfNodes)
        setEdges(wfEdges)
    }, [wfNodes, wfEdges, setNodes, setEdges])

    return (
        <ReactFlow<WorkflowNode>
            defaultViewport={defaultViewport}
            nodeTypes={nodeTypes}
            nodes={nodes}
            edges={edges}
            onNodesChange={onNodesChange}
            onEdgesChange={onEdgesChange}
            nodesConnectable={false}
            edgesReconnectable={false}
            deleteKeyCode={null}
            ariaLabelConfig={{
                'node.a11yDescription.default': 'Press enter or space to select a node. You can then use the arrow keys to move it around or escape to cancel.',
                'edge.a11yDescription.default': 'Press enter or space to select an edge or escape to cancel.',
            }}
        >
            <MiniMap />
            <Controls showInteractive={false} />
            <Background />
        </ReactFlow>
    )
})
