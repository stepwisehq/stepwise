import { NodeViewWrapper, NodeViewProps, NodeViewContent } from '@tiptap/react'
import { observer } from 'mobx-react-lite'


export const Component =  observer((props: NodeViewProps) => {
    const href = props.node.attrs['href'] as string

    return (
        <NodeViewWrapper className="inline-block">
            <a href={href}>
                Foo
                <NodeViewContent/>
            </a>
        </NodeViewWrapper>
    )
})
Component.displayName = 'LinkView'