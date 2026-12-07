import { documentExtensions } from '@/editor/extensions/documentExtensions'
import React, { useContext } from 'react'


import 'prosemirror-view/style/prosemirror.css'
import 'prosemirror-example-setup/style/style.css'
import 'prosemirror-menu/style/menu.css'

import './Editor.css'

import { useStepWiseEditor } from './hooks.js'
import { useDrop } from 'react-aria'
import { IDoc } from '@/stores/DocStore'
import { EditorContent } from '@tiptap/react'
import { StepWiseEditorContext } from './context'
import { FormatBar } from './FormatBar'
import clsx from 'clsx'

import { observer } from 'mobx-react-lite'
import { WorkspaceContext } from '@/contexts'
import { WorkflowSync } from '@/editor/extensions/WorkflowSync'


export type Id = string

export interface EditorProps {
    doc?: Nullable<IDoc>
    layout?: 'doc' | 'blog'
    collaborative?: boolean
}

export const Editor = observer(({doc, layout = 'doc', collaborative = true}: EditorProps) => {
    const ref = React.useRef(null)
    const wrapperRef = React.useRef(null)
    const [collaborationError, setCollaborationError] = React.useState<string>()
    const {dropProps} = useDrop({ref})

    const workspaceCtx = useContext(WorkspaceContext)!
    const mode = workspaceCtx.mode
    const handleCollaborationError = React.useCallback((error: Error) => {
        setCollaborationError(error.message)
    }, [])

    React.useEffect(() => setCollaborationError(undefined), [doc?.id, doc?.version])

    const editor = useStepWiseEditor(doc, {
        editorProps: {
            attributes: {
                class: 'prose prose-doc max-w-none dark:prose-invert'
            },
            handlePaste(view, evt, slice) { console.log('paste', slice) }
        },
        editable: mode == 'Write',
        extensions: [
            ...documentExtensions({
                runbook: workspaceCtx.activePage?.isRunbook,
                imageUrl: id => `${location.origin}/f/${workspaceCtx.orgId}/${id}`,
            }),
            ...(workspaceCtx.activePage?.isRunbook ? [WorkflowSync.configure({workspaceCtx})] : []),
        ],

        content: doc?.content
    }, [doc?.id], collaborative, handleCollaborationError)

    workspaceCtx.setActiveEditor(editor)

    return (
        <StepWiseEditorContext.Provider value={editor}>
            <div className="flex flex-col h-full w-full grow" {...dropProps}>
            <FormatBar/>
            {collaborationError && (
                <div role="alert" className="bg-danger-subtle px-4 py-2 text-sm text-danger">
                    Changes could not be saved: {collaborationError}
                </div>
            )}
            <div className='w-full h-full sw-editor__scroller'>
                <div className="sw-editor__header"/>
                <EditorContent editor={editor?.tipTap || null} className={clsx(
                    'sw-editor',
                    'text-content',
                )}/>
            </div>
            </div>
        </StepWiseEditorContext.Provider>
    )
})
Editor.displayName = 'Editor'
