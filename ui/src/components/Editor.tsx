import {schema} from 'prosemirror-schema-basic'
import { Schema, DOMParser } from 'prosemirror-model'
import { EditorState } from 'prosemirror-state'
import { EditorView } from 'prosemirror-view'
import { useEffect, MouseEventHandler, useCallback, useState } from 'react'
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

export default function Editor() {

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



    const content =
  '<h2 style="text-align: center;">Welcome to Mantine rich text editor</h2><p><code>RichTextEditor</code> component focuses on usability and is designed to be as simple as possible to bring a familiar editing experience to regular users. <code>RichTextEditor</code> is based on <a href="https://tiptap.dev/" rel="noopener noreferrer" target="_blank">Tiptap.dev</a> and supports all of its features:</p><ul><li>General text formatting: <strong>bold</strong>, <em>italic</em>, <u>underline</u>, <s>strike-through</s> </li><li>Headings (h1-h6)</li><li>Sub and super scripts (<sup>&lt;sup /&gt;</sup> and <sub>&lt;sub /&gt;</sub> tags)</li><li>Ordered and bullet lists</li><li>Text align&nbsp;</li><li>And all <a href="https://tiptap.dev/extensions" target="_blank" rel="noopener noreferrer">other extensions</a></li></ul><img src="https://source.unsplash.com/8xznAGy4HcY/800x400" />'

    const editor = useStepWiseEditor({
        extensions: [
          Dropcursor,
          StarterKit,
          Underline,
          Image,
          Link,
          Superscript,
          SubScript,
          Highlight,
          TextAlign.configure({ types: ['heading', 'paragraph'] }),
        ],
        content,
    })


    return (
        <div style={{height: '100%', width: '100%', backgroundColor: 'white'}}>
        <RichTextEditor editor={editor}>
      <RichTextEditor.Toolbar sticky stickyOffset={60}>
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

      <RichTextEditor.Content />
    </RichTextEditor>
    </div>
    );
}