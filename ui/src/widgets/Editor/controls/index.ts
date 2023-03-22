import { IconBold, IconCode, IconH1, IconH2, IconItalic, IconStrikethrough } from "@tabler/icons-react";
import { createControl } from "./createControl";


export const Bold = createControl({
    label: "Bold",
    icon: IconBold,
    isActive: (editor) => editor?.proseCache.obj.activeMarks.has(editor.tipTap.schema.marks['bold']) || false,
    onChange: (editor) => { editor?.tipTap.chain().focus().toggleBold().run() }
})

export const Italic = createControl({
    label: "Italic",
    icon: IconItalic,
    isActive: (editor) => editor?.proseCache.obj.activeMarks.has(editor.tipTap.schema.marks['italic']) || false,
    onChange: (editor) => { editor?.tipTap.chain().focus().toggleItalic().run() }
})

export const Strike = createControl({
    label: "Strike through",
    icon: IconStrikethrough,
    isActive: (editor) => editor?.proseCache.obj.activeMarks.has(editor.tipTap.schema.marks['strike']) || false,
    onChange: (editor) => { editor?.tipTap.chain().focus().toggleStrike().run() }
})

export const Code = createControl({
    label: "Strike through",
    icon: IconCode,
    isActive: (editor) => editor?.proseCache.obj.activeMarks.has(editor.tipTap.schema.marks['strike']) || false,
    onChange: (editor) => { editor?.tipTap.chain().focus().toggleStrike().run() }
})

export const H1 = createControl({
    label: "Heading 1",
    icon: IconH1,
    isActive: (editor) => editor?.proseCache.obj.activeMarks.has(editor.tipTap.schema.marks['heading']) || false,
    onChange: (editor) => { editor?.tipTap.chain().focus().toggleHeading({ level: 1}).run() }
})

export const H2 = createControl({
    label: "Heading 2",
    icon: IconH2,
    isActive: (editor) => editor?.proseCache.obj.activeMarks.has(editor.tipTap.schema.marks['heading']) || false,
    onChange: (editor) => { editor?.tipTap.chain().focus().toggleHeading({ level: 2}).run() }
})