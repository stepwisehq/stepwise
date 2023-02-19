import React from 'react'
import { NodeViewWrapper, NodeViewProps } from '@tiptap/react'


export const Component =  (props: NodeViewProps) => {
  const increase = () => {
    props.updateAttributes({
      count: props.node.attrs.count + 1,
    })
  }

  return (
    <NodeViewWrapper className="stepwise-step bg-slate-800 rounded-md p-2 text-white my-2" data-drag-handle>
      <span className="label">Step {props.node.attrs['step-id']}</span>

      <div className="content">
        <button onClick={increase}>
          This button has been clicked 0 times.
        </button>
      </div>
    </NodeViewWrapper>
  )
}