import { CommandProps, mergeAttributes, Node } from '@tiptap/core'
import { ReactNodeViewRenderer } from '@tiptap/react'

import { NodeRange, Node as PNode } from 'prosemirror-model'

import { Component } from './Component'
import { Selection, TextSelection } from 'prosemirror-state'
import { v4 } from 'uuid'
import { IStep } from '@/stores/WorkflowDefinition'



export interface StepOptions {
    id: string
}

declare module '@tiptap/core' {
    interface Commands<ReturnType> {
        swStep: {
            /** Toggle alert. */
            toggleSwStep: () => ReturnType,
            createSwStep: (id: string) => ReturnType,
            setSwStepData: (step: IStep) => ReturnType,
        }
    }
}

export const Step = Node.create<StepOptions>({
    name: 'swStep',

    content: 'top+',

    group: 'top',

    draggable: true,

    addAttributes() {
        return {
            id: {},
            step: {},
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
                    console.log('range', range)
                    dispatch?.(tr.lift(range, 0))
                    return true
                }

                console.log('Wrap it')
                return commands.createSwStep(v4())
            },

            createSwStep: (id: string) => ({commands}: CommandProps) => {
                return commands.toggleWrap(this.name, {id})
            },
        }
    },

    parseHTML() {
        return [{
            tag: 'sw-step',
            getAttrs: (dom) => {
                if (typeof dom == "string") return {}
                return {
                    id: dom.getAttribute('id'),
                }
            }
        }]
    },

    renderHTML({ HTMLAttributes }) {
        console.log('Render opts', this.options)
        return ['sw-step', mergeAttributes({'data-id': this.options.id}, HTMLAttributes), 0]
    },

    addNodeView: () => (props) => {
        return ReactNodeViewRenderer(Component, {className: 'my-4', contentDOMElementTag: 'section', attrs: {id: props.node.attrs.id}})(props)
    },
})
