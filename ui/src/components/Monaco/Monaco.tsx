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

export const Monaco = () => {
    const ref = useRef<HTMLDivElement>(null)

    useLayoutEffect(() => {

        monaco.editor.create(ref.current!, {
            value: "",
            language: 'typescript',
            minimap: {enabled: false}
        })
        monaco.editor.createModel(
            "declare var $ = { resp: {code: number} }",
            "typescript"
        )
        monaco.languages.typescript.javascriptDefaults.setCompilerOptions({
            allowNonTsExtensions: true,
        })
    }, [])

    return <div className="h-full w-full" ref={ref}/>
}

