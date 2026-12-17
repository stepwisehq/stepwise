import { Extension } from '@tiptap/core'
import { Blockquote, BlockquoteOptions } from '@tiptap/extension-blockquote'
import { Bold, BoldOptions } from '@tiptap/extension-bold'
import { BulletList, BulletListOptions } from '@tiptap/extension-bullet-list'
import { Code, CodeOptions } from '@tiptap/extension-code'
import { CodeBlockOptions } from '@tiptap/extension-code-block'
import { StepWiseCodeBlock } from '../nodes/code-block/Extension'
import { Document } from '@tiptap/extension-document'
import { Dropcursor, DropcursorOptions } from '@tiptap/extension-dropcursor'
import { Gapcursor } from '@tiptap/extension-gapcursor'
import { HardBreak, HardBreakOptions } from '@tiptap/extension-hard-break'
import { Heading, HeadingOptions } from '@tiptap/extension-heading'
import { History, HistoryOptions } from '@tiptap/extension-history'
import { HorizontalRuleOptions } from '@tiptap/extension-horizontal-rule'
import { Italic, ItalicOptions } from '@tiptap/extension-italic'
import { ListItem, ListItemOptions } from '@tiptap/extension-list-item'
import { OrderedList, OrderedListOptions } from '@tiptap/extension-ordered-list'
import { Paragraph, ParagraphOptions } from '@tiptap/extension-paragraph'
import { Strike, StrikeOptions } from '@tiptap/extension-strike'
import { Text } from '@tiptap/extension-text'


const VALID_BR_CONTAINERS = ['SPAN', 'PARAGRAPH', null]

export interface BaseOptions {
    blockquote: Partial<BlockquoteOptions> | false,
    bold: Partial<BoldOptions> | false,
    bulletList: Partial<BulletListOptions> | false,
    code: Partial<CodeOptions> | false,
    codeBlock: Partial<CodeBlockOptions> | false,
    document: false,
    dropcursor: Partial<DropcursorOptions> | false,
    gapcursor: false,
    hardBreak: Partial<HardBreakOptions> | false,
    heading: Partial<HeadingOptions> | false,
    history: Partial<HistoryOptions> | false,
    horizontalRule: Partial<HorizontalRuleOptions> | false,
    italic: Partial<ItalicOptions> | false,
    listItem: Partial<ListItemOptions> | false,
    orderedList: Partial<OrderedListOptions> | false,
    paragraph: Partial<ParagraphOptions> | false,
    strike: Partial<StrikeOptions> | false,
    text: false,
}

export const Base = Extension.create<BaseOptions>({
    name: 'stepwiseBase',

    addExtensions() {
        const extensions = []

        if (this.options.blockquote !== false) {
            extensions.push(Blockquote.extend({
                content: 'paragraph+',
                group: 'block top',
            }).configure(this.options?.blockquote))
        }

        if (this.options.bold !== false) {
            extensions.push(Bold.configure(this.options?.bold))
        }

        if (this.options.bulletList !== false) {
            extensions.push(BulletList.extend({
                content: 'listItem+',
                group: 'top block list'
            }).configure(this.options?.bulletList))
        }

        if (this.options.code !== false) {
            extensions.push(Code.configure(this.options?.code))
        }

        if (this.options.codeBlock !== false) {
            extensions.push(StepWiseCodeBlock.configure(this.options?.codeBlock))
        }

        if (this.options.document !== false) {
            extensions.push(Document.extend({
                content: 'top+',
                addAttributes: () => ({
                    sourcePath: {default: null, rendered: false},
                    sourceHash: {default: null, rendered: false},
                }),
            }).configure(this.options?.document))
        }

        if (this.options.dropcursor !== false) {
            extensions.push(Dropcursor.configure(this.options?.dropcursor))
        }

        if (this.options.gapcursor !== false) {
            extensions.push(Gapcursor.configure(this.options?.gapcursor))
        }

        if (this.options.hardBreak !== false) {
            extensions.push(HardBreak.extend({
                parseHTML: () => [{
                    tag: 'br',
                    getAttrs(node) {
                        return VALID_BR_CONTAINERS.includes((<HTMLElement>node).parentNode?.nodeName ?? null) && null
                    },
                }],
            }).configure(this.options?.hardBreak))
        }

        if (this.options.heading !== false) {
            extensions.push(Heading.extend({
                content: 'inline*',
                group: 'top block'
            }).configure(this.options?.heading))
        }

        if (this.options.history !== false) {
            extensions.push(History.configure(this.options?.history))
        }

        // if (this.options.horizontalRule !== false) {
        //     extensions.push(HorizontalRule.configure(this.options?.horizontalRule))
        // }

        if (this.options.italic !== false) {
            extensions.push(Italic.configure(this.options?.italic))
        }

        if (this.options.listItem !== false) {
            extensions.push(ListItem.extend({
                content: 'paragraph (list|paragraph)*'
            }).configure(this.options?.listItem))
        }

        if (this.options.orderedList !== false) {
            extensions.push(OrderedList.extend({
                content: 'listItem+',
                group: 'top block list'
            }).configure(this.options?.orderedList))
        }

        if (this.options.paragraph !== false) {
            extensions.push(Paragraph.extend({
                content: 'inline*',
                group: 'block top',
                parseHTML: () => ([{
                    tag: 'br',
                    getAttrs(node) {
                        const elm = node as HTMLElement
                        return !VALID_BR_CONTAINERS.includes(elm.parentNode?.nodeName ?? null) && {
                            textAlign: elm.style.textAlign || 'left'
                        }
                    }
                }, {
                    tag: 'p'
                }])
            }).configure(this.options?.paragraph))
        }

        if (this.options.strike !== false) {
            extensions.push(Strike.configure(this.options?.strike))
        }

        if (this.options.text !== false) {
            extensions.push(Text.configure(this.options?.text))
        }

        return extensions
    },
})
