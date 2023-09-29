import { observer } from "mobx-react-lite"
import { EditorView } from "@codemirror/view"
import { basicSetup } from 'codemirror'
import { memo, useLayoutEffect, useMemo, useRef, useState } from "react"

export const CodeMirror = observer(() => {
    const ref = useRef<HTMLDivElement>(null)

    const [view, setView] = useState(() => new EditorView({
        doc: "Foo",
        extensions: [
            basicSetup
        ],
        parent: ref.current!
    }))

    useLayoutEffect(() => {
        ref.current?.appendChild(view.dom)
    }, [ref.current])


    return <div ref={ref} />
})