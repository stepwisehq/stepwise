// MIT License
// Based on code from https://github.com/ueberdosis/tiptap


import {
    mergeAttributes,
    Node,
    nodeInputRule,
} from '@tiptap/core'
import { ReactNodeViewRenderer } from '@tiptap/react'
import { Component } from './Component'

export interface ImageOptions {
    genLink: (id: string) => string
    inline: boolean,
    allowBase64: boolean,
    HTMLAttributes: Record<string, any>,
}

declare module '@tiptap/core' {
    interface Commands<ReturnType> {
        swImage: {
            /**
             * Add an image
             */
            setImage: (options: { src?: string, alt?: string, title?: string, id?: string }) => ReturnType,
        }
    }
}

export const inputRegex = /(?:^|\s)(!\[(.+|:?)]\((\S+)(?:(?:\s+)["'](\S+)["'])?\))$/

export const ImageExt = Node.create<ImageOptions>({
    name: 'swImage',

    addOptions() {
        return {
            inline: false,
            genLink: (id: string) => id,
            allowBase64: false,
            HTMLAttributes: {},
        }
    },

    inline() {
        return this.options.inline
    },

    group() {
        return this.options.inline ? 'inline' : 'top'
    },

    draggable: true,

    addAttributes() {
        return {
            id: { default: null },
            src: { default: null },
            alt: { default: null },
            title: { default: null },
            width: { default: 100 },
        }
    },

    parseHTML() {
        return [
            {
                tag: this.options.allowBase64
                    ? 'img[src]'
                    : 'img[src]:not([src^="data:"])',
                getAttrs: (dom) => {
                    if (typeof dom == "string") return {}

                    const id = dom.getAttribute('id')

                    return {
                        id: id,
                        src: id ? null : dom.getAttribute('src'),
                        alt: dom.getAttribute('alt'),
                        title: dom.getAttribute('title'),
                    }
                }
            },
        ]
    },

    renderHTML({ HTMLAttributes }) {
        console.log(HTMLAttributes)
        const src = this.options.genLink(HTMLAttributes.id)
        return ['img', mergeAttributes(this.options.HTMLAttributes, HTMLAttributes,{src})]
    },

    addCommands() {
        return {
            setImage: options => ({ commands }) => {
                return commands.insertContent({
                    type: this.name,
                    attrs: options,
                })
            },
        }
    },

    addInputRules() {
        return [
            nodeInputRule({
                find: inputRegex,
                type: this.type,
                getAttributes: match => {
                    const [,, alt, src, title] = match

                    return { src, alt, title }
                },
            }),
        ]
    },

    addNodeView() {
        return ReactNodeViewRenderer(Component, {className: 'my-4'})
    },
})