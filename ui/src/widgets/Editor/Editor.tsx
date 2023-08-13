import React, { useContext } from 'react'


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
import { FormatBar } from './FormatBar'
import clsx from 'clsx'
import { ImageExt } from '@/editor/nodes/image/Extension'
import { observer } from 'mobx-react-lite'
import { WorkspaceContext } from '@/contexts'

export type Id = string;

export interface EditorProps {
    doc?: IDoc
    layout?: 'doc' | 'blog'
 }

export const Editor = observer(({doc, layout = 'doc'}: EditorProps) => {
    const ref = React.useRef(null)
    const wrapperRef = React.useRef(null)
    const {dropProps} = useDrop({ref})

    const workspaceCtx = useContext(WorkspaceContext)!
    const mode = workspaceCtx.mode

    const editor = useStepWiseEditor(doc, {
        editorProps: {
            attributes: {
                class: 'prose prose-doc max-w-none dark:prose-invert'
            }
        },
        extensions: [
            ReactNodeExt,
            StarterKit,
            Underline,
            ImageExt,
            Superscript,
            SubScript,
            Highlight,
            TextAlign.configure({ types: ['heading', 'paragraph'] }),
        ],

        content: doc?.content
    }, [doc])

    return (
        <StepWiseEditorContext.Provider value={editor}>
            <div className="flex flex-col h-full w-full grow" {...dropProps}>
            <FormatBar/>
            <div className='w-full h-full sw-editor__scroller'>
                <div className="sw-editor__header"/>
                <div className='sw-editor__content-wrapper' ref={wrapperRef} onClick={(e) => {
                    console.log(e)
                    if (e.target !== wrapperRef.current) return
                    editor?.setCursorAtCoords(e.clientX, e.clientY)
                }}>
                    <EditorContent editor={editor?.tipTap || null} className={clsx(
                        'sw-editor',
                        'dark:text-zinc-100'
                    )}/>
                </div>
            </div>
            </div>
        </StepWiseEditorContext.Provider>
    )
})
Editor.displayName = 'Editor'