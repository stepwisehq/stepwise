import React from 'react'


import 'prosemirror-view/style/prosemirror.css'
import 'prosemirror-example-setup/style/style.css'
import 'prosemirror-menu/style/menu.css'

import './Editor.css'

import Highlight from '@tiptap/extension-highlight'
import { Image } from './plugins/Image'
import StarterKit from '@tiptap/starter-kit'
import Underline from '@tiptap/extension-underline'
import TextAlign from '@tiptap/extension-text-align'
import Superscript from '@tiptap/extension-superscript'
import SubScript from '@tiptap/extension-subscript'
import { useStepWiseEditor } from './hooks.js'
import { useDrop } from 'react-aria'
import { ReactNodeExt } from '@/editor/nodes/step/Extension'
import { IDoc } from '@/stores/DocStore'
import { EditorContent } from '@tiptap/react'
import { StepWiseEditorContext } from './context'
import { Controls } from './Controls'

const mouseToDragMap = new Map([
    ['mouseover', 'dragover'],
    ['mouseleave', 'dragleave'],
    ['mouseup', 'dragend'],
 ]);
 export type Id = string;

 export interface EditorProps {
    doc?: IDoc
 }

export const Editor = ({doc}: EditorProps) => {
    let ref = React.useRef(null);
    const {dropProps} = useDrop({ref})

    const editor = useStepWiseEditor(doc, {
        extensions: [
          ReactNodeExt,
          StarterKit,
          Underline,
          Image,
          Superscript,
          SubScript,
          Highlight,
          TextAlign.configure({ types: ['heading', 'paragraph'] }),
        ],

        content: doc?.content
    }, [doc])

    return (
        <StepWiseEditorContext.Provider value={editor}>
            <div className="flex flex-col h-full w-full" {...dropProps}>
            <Controls/>
            <div className='w-full h-full overflow-auto sw-editor__scroller'>
                <div className="h-8 bg-slate-100"/>
                <EditorContent editor={editor?.tipTap || null} className='sw-editor mx-auto prose max-w-none'/>
            </div>
            </div>
        </StepWiseEditorContext.Provider>
    )
}
Editor.displayName = 'Editor'