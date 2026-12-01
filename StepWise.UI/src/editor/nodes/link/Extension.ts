import { CommandProps, mergeAttributes, Node } from '@tiptap/core'
import { Component } from './Component'
import { ReactNodeViewRenderer } from '@tiptap/react'

export interface AlertOptions {
    type: 'note' | 'important' | 'warning'
}

declare module '@tiptap/core' {
    interface Commands<ReturnType> {
        swLink: {
            /** Toggle alert. */
            toggleSwLink: (href: string) => ReturnType,
        }
    }
}

export const Link = Node.create<AlertOptions>({

    name: 'swLink',

    inline: true,

    // content: 'inline*',

    group: 'inline',

    addAttributes: () => ({
        href: { default: null, }
    }),

    parseHTML() {
        return [
            { tag: 'a' },
        ]
    },

    renderHTML({ HTMLAttributes }) {
        return ['a', mergeAttributes(HTMLAttributes), 0]
    },

    addCommands() {
        return {
            toggleSwLink: (href: string) => ({ commands }: CommandProps) => {
                console.log('Link goooooo!!!', href)
                return commands.insertContent({type: this.name, attrs: {href}})
            },
        }
    },

    addKeyboardShortcuts() {
        return {
            // 'Mod-Shift-b': () => this.editor.commands.toggleBlockquote(),
        }
    },

    addNodeView: () => (props) => {
        return ReactNodeViewRenderer(Component, {className: "inline", contentDOMElementTag: 'span'})(props)
    }
})