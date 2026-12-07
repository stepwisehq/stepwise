import Highlight from '@tiptap/extension-highlight'
import Link from '@tiptap/extension-link'
import Underline from '@tiptap/extension-underline'
import TextAlign from '@tiptap/extension-text-align'
import Superscript from '@tiptap/extension-superscript'
import SubScript from '@tiptap/extension-subscript'
import { Table } from '@tiptap/extension-table'
import TableRow from '@tiptap/extension-table-row'
import TableCell from '@tiptap/extension-table-cell'
import TableHeader from '@tiptap/extension-table-header'
import { WorkflowStepExt } from '@/editor/nodes/step/Extension'
import { ImageExt } from '@/editor/nodes/image/Extension'
import { EmbedExt } from '@/editor/nodes/embed/Extension'
import { Alert } from '@/editor/nodes/alert/Extension'
import { Step } from '@/editor/nodes/step-block/Extension'
import { Base } from '@/editor/extensions/Base'
import { MetaData } from '@/editor/nodes/meta/Extension'

export function documentExtensions({runbook = false, imageUrl = (id: string) => id} = {}) {
    return [
        Base,
        MetaData,
        ImageExt.configure({
            genLink: imageUrl
        }),
        EmbedExt,
        Underline.extend({
            parseHTML: () => ([
                {
                    tag: 'u'
                },
                {
                    tag: ':not(a)',
                    priority: 100,
                    consuming: false,
                    getAttrs: (node) => {
                        const elm = node as HTMLElement
                        return elm.style.textDecoration.includes("underline") ? {} : false
                    }
                }
            ])
        }),
        Superscript,
        SubScript,
        Highlight,
        Link.configure({openOnClick: false}),
        Alert,
        Table.extend({group: 'top'}).configure({
            resizable: false,
        }),
        TableRow,
        TableHeader,
        TableCell,
        TextAlign.configure({ types: ['heading', 'paragraph'] }),
        ...(runbook ? [WorkflowStepExt, Step] : []),
    ]
}
