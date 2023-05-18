import { DependencyList, useContext, useEffect, useState } from 'react'

import { Editor, EditorOptions } from '@tiptap/react'
import { HubClient } from '../../hub-client/HubClient'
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


function useForceUpdate() {
    const [, setValue] = useState(0)

    return () => setValue(value => value + 1)
}

export const useStepWiseEditor = (doc?: IDoc, options: Partial<EditorOptions> = {}, deps: DependencyList = []) => {
    const [editor, setEditor] = useState<StepWiseEditor | null>(null)
    const workspaceCtx = useContext(WorkspaceContext)!
    // @ts-ignore
    window.ws = workspaceCtx
//   const forceUpdate = useForceUpdate()

    useEffect(() => {
        if (!doc) return
        let isMounted = true

        // @ts-ignore
        const instance = new WorkspaceEditor(workspaceCtx, options)
        console.log(schemaToJson(instance.schema))
        instance.registerPlugin(collab())
        instance.registerPlugin(cache({container: new MobxContainer}))
        instance.registerPlugin(imageUpload({
            upload: async (file: File) => {
                const sw = new StepWise(location.origin, {allowInsecureConnection: true})
                const buffer = await file.arrayBuffer()

                // const data = await blobToBase64(new Blob([buffer]))
                // return {
                //   id: 'foo',
                //   length: 1,
                //   mediaType: 'image/png',
                //   url: `data:${data}`,
                // }

                const fileInfo = await sw.docAttachmentCreate(doc.id, 1, file.type, buffer.byteLength, {data: buffer})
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
                // handlePaste(view, evt) {
                //   console.log('Paste!!!', evt, evt.clipboardData?.getData("text/html"))
                //   const items = evt.clipboardData?.items!

                //   for (let i = 0; i < items?.length; i++) {
                //     console.log(items[i])
                //     if (items[i].kind === 'file') {
                //       const file = items[i].getAsFile()
                //       file?.arrayBuffer().then( buffer => {
                //         console.log(buffer.byteLength)
                //       })
                //     }
                //   }
                // }
            }
        }))

        // @ts-ignore
        window.editor = instance

        const swEditor = new StepWiseEditor(doc, instance)

        setEditor(swEditor)

        const hubclient = new HubClient(doc.id, {
                getState() { return instance.state as EditorState},
                dispatch(tr) { instance.view.dispatch(tr) }
        })

        const cacheState = cacheKey.getState(instance.state)

        const disposeLogger = autorun(() => {
                console.log('Active marks')
                cacheState?.obj.activeMarks.forEach((v, k) => console.log(k.name))
        })

        instance.on('update', ()=> hubclient.update())

        // @ts-ignore
        // instance.on('transaction', () => {
        //   requestAnimationFrame(() => {
        //     requestAnimationFrame(() => {
        //       if (isMounted) {
        //         forceUpdate()
        //       }
        //     })
        //   })
        // })

        return () => {
            // @ts-ignore
            instance.destroy()
            hubclient.close()
            isMounted = false
            disposeLogger()
        }
    }, deps)

    return editor
}