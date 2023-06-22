import { DependencyList, useContext, useEffect, useMemo, useState } from 'react'

import { Editor, EditorOptions } from '@tiptap/react'
import { DocMode, HubClient } from '../../hub-client/HubClient'
import { EditorState, Plugin, PluginKey } from 'prosemirror-state'

import { schemaToJson } from '@stepwisehq/prosemirror-collab-commit/apply-commit'
import { collab } from '@stepwisehq/prosemirror-collab-commit/collab-commit'
import { IDoc } from '@/stores/DocStore'
import { cache, cacheKey } from './plugins/ProseCache'
import { MobxContainer } from './plugins/MobxContainer'
import { imageUpload } from './plugins/ImageUpload'
import { autorun } from 'mobx'
import { StepWiseEditor } from '@/stores/StepWiseEditor'
import { StepWise } from '@/client'
import { blobToBase64 } from '@/util/encoding'
import { WorkspaceEditor } from './StepWiseEditor'
import { WorkspaceContext } from '@/contexts'
import { WorkspaceMode } from '@/stores/WorkspaceCtx'


function useForceUpdate() {
    const [, setValue] = useState(0)

    return () => setValue(value => value + 1)
}

export const useStepWiseEditor = (doc?: IDoc, options: Partial<EditorOptions> = {}, deps: DependencyList = []) => {
    // const [editor, setEditor] = useState<StepWiseEditor | null>(null)
    const workspaceCtx = useContext(WorkspaceContext)!
    // @ts-ignore
    window.ws = workspaceCtx


    const [editor, hubClient] = useMemo(() => {
        if (!doc) return [null, null]
        let isMounted = true

        // @ts-ignore
        const instance = new WorkspaceEditor(workspaceCtx, options)
        console.log(schemaToJson(instance.schema))
        instance.registerPlugin(collab())
        instance.registerPlugin(cache({container: new MobxContainer}))
        instance.registerPlugin(imageUpload({
            upload: async (file: File) => {
                const sw = new StepWise(location.origin, {allowInsecureConnection: true})
                const fileInfo = await sw.docAttachmentCreate(doc.id, doc.orgId, file.type, file.size, {data: file})
                console.log(fileInfo)
                return fileInfo
            }
        }))
        instance.registerPlugin(new Plugin({
            key: new PluginKey('drop'),
            props: {
                handleDrop(view, evt) {
                    console.log('Drop!!!', evt, evt.dataTransfer?.getData("text"))

                    console.log(evt.dataTransfer?.types)
                    const imageStr = evt.dataTransfer?.getData("text/html")
                    const img = new DOMParser().parseFromString(imageStr!, "text/html").body.firstChild as HTMLImageElement
                    console.log(img.src)
                },
            }
        }))

        // @ts-ignore
        window.editor = instance

        const swEditor = new StepWiseEditor(doc, instance)

        // setEditor(swEditor)

        const hubclient = new HubClient(doc.id, {
                getState() { return instance.state as EditorState},
                dispatch(tr) { instance.view.dispatch(tr) }},
                workspaceCtx.mode == WorkspaceMode.Read ? DocMode.Read : DocMode.Write)

        const cacheState = cacheKey.getState(instance.state)

        // const disposeLogger = autorun(() => {
        //         console.log('Active marks')
        //         cacheState?.obj.activeMarks.forEach((v, k) => console.log(k.name))
        // })

        instance.on('update', ()=> hubclient.update())

        return [swEditor, hubclient]
    }, [...deps, workspaceCtx.mode])

    useEffect(() => {
        if (!editor || !hubClient) return

        return () => {
            editor.destroy()
            hubClient.close()
            // isMounted = false
            // disposeLogger()
        }
    }, [...deps, workspaceCtx.mode])

    return editor
}