import * as monaco from 'monaco-editor'
import { useLayoutEffect, useRef } from 'react'

self.MonacoEnvironment = {
    getWorker: async function (workerId, label) {
        let worker

        switch (label) {
        case 'json':
            worker = await import('monaco-editor/esm/vs/language/json/json.worker?worker')
            break
        case 'css':
        case 'scss':
        case 'less':
            worker = await import('monaco-editor/esm/vs/language/css/css.worker?worker')
            break
        case 'html':
        case 'handlebars':
        case 'razor':
            worker = await import('monaco-editor/esm/vs/language/html/html.worker?worker')
            break
        case 'typescript':
        case 'javascript':
            worker = await import('monaco-editor/esm/vs/language/typescript/ts.worker?worker')
            break
        default:
            worker = await import('monaco-editor/esm/vs/editor/editor.worker?worker')
        }

        return new worker.default()
    }
}
monaco.languages.typescript.typescriptDefaults.setEagerModelSync(true)

export const Monaco = ({proj}: {proj: string}) => {
    const ref = useRef<HTMLDivElement>(null)
    const context = useRef<monaco.IDisposable | null>(null)

    console.log(proj)

    useLayoutEffect(() => {

        const editor = monaco.editor.create(ref.current!, {
            model: null,
            minimap: {enabled: false},
            lineNumbers: 'on',
            renderLineHighlight: 'none',
            fixedOverflowWidgets: false,
            language: "typescript",
        })

        editor.setModel(monaco.editor.createModel(
            "",
            "ts2",
            monaco.Uri.parse(`${proj}.tsx`)
        ))

        const lib = [`declare var $$: { resp: {code: string}, proj: "${proj}" }`, "node_modules/@types/stepwise/context.d.ts"] as const

        editor.onDidBlurEditorWidget(() => {
            const oldModel = editor.getModel()!
            const newModel = switchModelToNewUri(oldModel, monaco.Uri.parse(`${proj}.ts2`))
            editor.setModel(newModel)
            monaco.editor.setModelLanguage(newModel, "typescript")
            oldModel.dispose()
            context.current?.dispose()
        })

        editor.onDidFocusEditorWidget(() => {
            context.current = monaco.languages.typescript.typescriptDefaults.addExtraLib(...lib)
            setTimeout(() => {
                const pos = editor.getPosition()
                console.log(pos)
                const oldModel = editor.getModel()!
                const newModel = switchModelToNewUri(oldModel, monaco.Uri.parse(`${proj}.ts`))
                monaco.editor.setModelLanguage(newModel, "typescript")
                editor.setModel(newModel)
                editor.focus()
                editor.setPosition(pos!)
                oldModel.dispose()
                monaco.languages.typescript.getTypeScriptWorker().then(fn => fn(monaco.Uri.parse(`${proj}.ts`)).then(w => w.getQuickInfoAtPosition(`file:///${proj}.ts`, 2).then(d => console.log(d))))
            }, 0)
        })

        monaco.languages.typescript.typescriptDefaults.setCompilerOptions({
            allowJs: false,
            module: 99,
            moduleResolution: 2,
            isolatedModules: true,
            target: 99,
        })

        return () => {
            editor.getModel()!.dispose()
            editor.dispose()
        }
    }, [])

    return <div className="h-full w-full" ref={ref}/>
}

function switchModelToNewUri(oldModel: monaco.editor.ITextModel, newUri: monaco.Uri) {
    const newModel = monaco.editor.createModel(
        oldModel.getValue(),
        oldModel.getLanguageId(),
        newUri,
    )

    const fsPath = newUri.fsPath // \\filename
    const formatted = newUri.toString() // file:///filename

    // @ts-ignore
    const editStacks = oldModel._commandManager._undoRedoService._editStacks

    const newEditStacks = new Map()

    // @ts-ignore
    function adjustEditStack(c) {
        c.actual.model = newModel
        c.resourceLabel = fsPath
        c.resourceLabels = [fsPath]
        c.strResource = formatted
        c.strResources = [formatted]
    }

    // @ts-ignore
    editStacks.forEach((s) => {
        s.resourceLabel = fsPath
        s.strResource = formatted

        s._future.forEach(adjustEditStack)
        s._past.forEach(adjustEditStack)

        newEditStacks.set(formatted, s)
    })

    // @ts-ignore
    newModel._commandManager._undoRedoService._editStacks = newEditStacks

    // oldModel.dispose()

    return newModel
}