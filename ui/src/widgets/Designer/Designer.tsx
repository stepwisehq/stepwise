import { useCallback, useEffect, useMemo } from 'react';
import ReactFlow, {
    MiniMap,
    Controls,
    Background,
    useNodesState,
    useEdgesState,
    addEdge,
} from 'reactflow';

import 'reactflow/dist/style.css';
import { StepNode } from './StepNode';
import { Workflow } from '@/stores/WorkflowDefinition';
import { observer } from 'mobx-react-lite';
import { WorkflowToNodes } from './util';

export interface DesignerProps {
        workflow: Workflow
}

export const Designer = observer(({workflow}: DesignerProps) => {
    const [wfNodes, wfEdges] = WorkflowToNodes(workflow)

    return <DesignerInner wfNodes={wfNodes} wfEdges={wfEdges} />
})

const DesignerInner = observer(({wfNodes, wfEdges}: {wfNodes: any[], wfEdges: any[]}) => {
    const [nodes, setNodes, onNodesChange] = useNodesState(wfNodes);
    const [edges, setEdges, onEdgesChange] = useEdgesState(wfEdges);

    const nodeTypes = useMemo(() => ({ step: StepNode }), []);
    const onConnect = useCallback((params: any) => setEdges((eds) => addEdge(params, eds)), [setEdges]);

    useEffect(() => {
        setNodes(wfNodes)
        setEdges(wfEdges)
    }, [wfNodes, wfEdges])

    return (
        <ReactFlow
            nodeTypes={nodeTypes}
            nodes={nodes}
            edges={edges}
            onNodesChange={onNodesChange}
            onEdgesChange={onEdgesChange}
            onConnect={onConnect}
            fitView={true}
        >
            <MiniMap />
            <Controls />
            <Background />
        </ReactFlow>
    );
})