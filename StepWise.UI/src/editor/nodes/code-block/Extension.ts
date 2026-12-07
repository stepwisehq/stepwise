import { CodeBlock } from '@tiptap/extension-code-block'
import { ReactNodeViewRenderer } from '@tiptap/react'
import { Component } from './Component'
import { highlightingPlugin } from './highlighting'

export const StepWiseCodeBlock = CodeBlock.extend({
    content: 'text*',
    group: 'top block',

    addProseMirrorPlugins() {
        return [...this.parent?.() ?? [], highlightingPlugin()]
    },

    addNodeView() {
        return ReactNodeViewRenderer(Component)
    },
})
