import { EditorState } from "prosemirror-state"
import { IDoc } from "./DocStore"
import { EditorView } from "prosemirror-view"
import { CacheState, ICacheContainer, cacheKey } from "@/widgets/Editor/plugins/ProseCache"
import { Editor } from "@tiptap/react"
import { SWTipTapEditor } from "@/widgets/Editor/StepWiseEditor"

export class StepWiseEditor {
    readonly doc: IDoc
    readonly tipTap: Editor
    readonly proseCache: CacheState

    state: EditorState
    view: EditorView


    get isEditable() {
        return this.tipTap.isEditable
    }

    constructor(doc: IDoc, tipTap: SWTipTapEditor) {
        this.doc = doc
        this.tipTap = tipTap
        this.state = this.tipTap.state
        this.view = this.tipTap.view
        const cacheState = cacheKey.getState(this.state)


        if (!cacheState) throw new Error('StepWiseEditor requires the pm-cache Prosemirror plugin')

        this.proseCache = cacheState
    }
}