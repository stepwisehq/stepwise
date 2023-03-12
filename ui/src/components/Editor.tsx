import {schema} from 'prosemirror-schema-basic'
import { Schema, DOMParser } from 'prosemirror-model'
import { EditorState } from 'prosemirror-state'
import { EditorView } from 'prosemirror-view'
import React, { useEffect, MouseEventHandler, useCallback, useState, useContext } from 'react'
import { addListNodes } from 'prosemirror-schema-list'
import { exampleSetup } from 'prosemirror-example-setup'

import 'prosemirror-view/style/prosemirror.css'
import 'prosemirror-example-setup/style/style.css'
import 'prosemirror-menu/style/menu.css'

import './Editor.css'

import { RichTextEditor, Link } from '@mantine/tiptap'
import Dropcursor from '@tiptap/extension-dropcursor'
import Highlight from '@tiptap/extension-highlight'
import Image from '@tiptap/extension-image'
import StarterKit from '@tiptap/starter-kit'
import Underline from '@tiptap/extension-underline'
import TextAlign from '@tiptap/extension-text-align'
import Superscript from '@tiptap/extension-superscript'
import SubScript from '@tiptap/extension-subscript'
import { useStepWiseEditor } from '../hooks/UseEditor.js'
import { RootContext, WorkspaceContext } from '@/contexts'
import { observer } from 'mobx-react-lite'
import { useDrop } from 'react-aria'
import { ReactNodeExt } from '@/editor/nodes/step/Extension'

const mouseToDragMap = new Map([
    ['mouseover', 'dragover'],
    ['mouseleave', 'dragleave'],
    ['mouseup', 'dragend'],
 ]);
 export type Id = string;

 export interface EditorProps {
    isDragging: boolean;
    draggableId?: Id;
 }

export const Editor = observer(() => {
    const rootStore = useContext(RootContext)!
    const workspaceCtx = useContext(WorkspaceContext)!
    const runbooks = rootStore.runbooks



    let [dropped, setDropped] = React.useState(null);
    let ref = React.useRef(null);
    let { dropProps, isDropTarget } = useDrop({
      ref,
      async onDrop(e) {
        // let items = await Promise.all(
        //   e.items
        //     .filter((item) =>
        //       item.kind === 'text' && item.types.has('text/plain')
        //     )
        //     .map((item) => item.getText('text/plain'))
        // );
        // setDropped(items.join('\n'));
      }
    });

    // useEffect(() => {
    //     const mySchema = new Schema({
    //         nodes: addListNodes(schema.spec.nodes, "paragraph block*", "block"),
    //         marks: schema.spec.marks
    //     })

    //     const state = EditorState.create({
    //         doc: DOMParser.fromSchema(mySchema).parse(document.querySelector("#content")!),
    //         plugins: exampleSetup({schema: mySchema}),
    //         schema
    //     })
    //     const view = new EditorView(document.querySelector('#editor'), {state})
    // }, [])


    // return (
    //     <div style={{height: '100%', width: '100%', backgroundColor: 'white'}}>
    //         <div id="editor" />
    //         <div id="content" />
    //     </div>
    // )

    // const mouseToDragEvent: MouseEventHandler<HTMLDivElement> = useCallback(
    //     ({ type, view: eventView, ...rest }) => {
    //        if (!isDragging) {
    //          return;
    //        }
    //        const newType = mouseToDragMap.get(type);
    //        if (!newType) {
    //          return;
    //        }

    //        const dragEvent = new DragEvent(newType, rest);
    //        view.dom.dispatchEvent(dragEvent);
    //     },
    //     [view, isDragging],
    //   );

    console.log('Firing up editor for', workspaceCtx.activeRunbook)

    const editor = useStepWiseEditor(workspaceCtx.activeRunbook, {
        extensions: [
          ReactNodeExt,
          StarterKit,
          Underline,
          Image,
          Link,
          Superscript,
          SubScript,
          Highlight,
          TextAlign.configure({ types: ['heading', 'paragraph'] }),
        ],

        // content: "r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>r<br/>"
    }, [workspaceCtx.activeRunbook])


    return (
        <div id="editor" style={{display: 'flex', width: '100%', backgroundColor: 'white', minHeight: 0, height: '100%'}}>
        <RichTextEditor
          style={{
            display: 'flex',
            flexDirection: 'column',
            height: '100%', borderBottom: 'none', borderBottomLeftRadius: '0', borderBottomRightRadius: '0'
          }}
          editor={editor}
        >
      <RichTextEditor.Toolbar>
        <RichTextEditor.ControlsGroup>
          <RichTextEditor.Bold />
          <RichTextEditor.Italic />
          <RichTextEditor.Underline />
          <RichTextEditor.Strikethrough />
          <RichTextEditor.ClearFormatting />
          <RichTextEditor.Highlight />
          <RichTextEditor.Code />
        </RichTextEditor.ControlsGroup>

        <RichTextEditor.ControlsGroup>
          <RichTextEditor.H1 />
          <RichTextEditor.H2 />
          <RichTextEditor.H3 />
          <RichTextEditor.H4 />
        </RichTextEditor.ControlsGroup>

        <RichTextEditor.ControlsGroup>
          <RichTextEditor.Blockquote />
          <RichTextEditor.Hr />
          <RichTextEditor.BulletList />
          <RichTextEditor.OrderedList />
          <RichTextEditor.Subscript />
          <RichTextEditor.Superscript />
        </RichTextEditor.ControlsGroup>

        <RichTextEditor.ControlsGroup>
          <RichTextEditor.Link />
          <RichTextEditor.Unlink />
        </RichTextEditor.ControlsGroup>

        <RichTextEditor.ControlsGroup>
          <RichTextEditor.AlignLeft />
          <RichTextEditor.AlignCenter />
          <RichTextEditor.AlignJustify />
          <RichTextEditor.AlignRight />
        </RichTextEditor.ControlsGroup>
      </RichTextEditor.Toolbar>

      <RichTextEditor.Content style={{height: '100%', overflow: 'auto'}} />
    </RichTextEditor>
    </div>
    );
}) as React.FunctionComponent
Editor.displayName = 'Editor'