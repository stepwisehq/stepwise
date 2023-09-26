import { CommandProps, mergeAttributes, Node } from '@tiptap/core'
import { ReactNodeViewRenderer } from '@tiptap/react'

import { NodeRange, Node as PNode } from 'prosemirror-model'

import { Component } from './Component'
import { Selection, TextSelection } from 'prosemirror-state'


declare module '@tiptap/core' {
    interface Commands<ReturnType> {
        swStep: {
            /** Toggle alert. */
            toggleSwStep: () => ReturnType,
        }
    }
}

export const Step = Node.create({
    name: 'swStep',

    content: 'top+',

    draggable: true,

    addAttributes() {
        return {
            "step-id": {
                default: 0,
            },
        }
    },

    addCommands() {
        return {
            toggleSwStep: () => ({commands, state, tr, dispatch}: CommandProps) => {
                let { $from, empty } = state.selection

                let parent: PNode = $from.node($from.depth)
                let depth = $from.depth
                while (depth > 0) {
                    parent = $from.node(depth)
                    depth--
                }

                if (parent.type === state.schema.nodes[this.name]) {
                    if(!empty) return false
                    const start = state.doc.resolve($from.start(1))
                    const end = state.doc.resolve($from.end(1))

                    const range = new NodeRange(start, end, 1)
                    dispatch?.(tr.lift(range, 0))
                    return true
                }

                return commands.toggleWrap(this.name)
            },
        }
    },

    parseHTML() {
        return [
            {
                tag: 'sw-step',
            },
        ]
    },

    renderHTML({ HTMLAttributes }) {
        return ['sw-step', mergeAttributes(HTMLAttributes), 0]
    },

    addNodeView() {
        return ReactNodeViewRenderer(Component, {className: 'my-4', contentDOMElementTag: 'section'})
    },
})