import { DependencyList, useEffect, useState } from 'react'

import { Editor } from '@tiptap/react'
import { HubClient } from '../hub-client/HubClient.js'
import { EditorState, Plugin, PluginKey } from 'prosemirror-state'

import { schemaToJson } from '@stepwisehq/prosemirror-collab-commit/apply-commit'
import { collab } from '@stepwisehq/prosemirror-collab-commit/collab-commit'
import { Runbook } from '@/stores/Runbook.js'

function useForceUpdate() {
  const [, setValue] = useState(0)

  return () => setValue(value => value + 1)
}

export const useStepWiseEditor = (runbook?: Runbook, options: Partial<any> = {}, deps: DependencyList = []) => {
  const [editor, setEditor] = useState<Editor | null>(null)
  const forceUpdate = useForceUpdate()

  useEffect(() => {
    if (!runbook) return
    let isMounted = true

    // @ts-ignore
    const instance = new Editor(options)
    console.log(schemaToJson(instance.schema))
    instance.registerPlugin(collab())
    instance.registerPlugin(new Plugin({
      key: new PluginKey('drop'),
      props: {
        handleDrop(view, evt) {
          console.log('Drop!!!', evt, evt.dataTransfer?.getData("text"))
          const data = evt.dataTransfer?.getData('stepwise/item')

          if (!data) return

          const item = JSON.parse(data)

          // alert(`StepWise item dropped type ${item.type} with id ${item.id}`)
        }
      }
    }))
    setEditor(instance)

    const hubclient = new HubClient(runbook.docId, {
        getState() { return instance.state as EditorState},
        dispatch(tr) { instance.view.dispatch(tr) }
    })

    instance.on('update', ()=> hubclient.update())

    // @ts-ignore
    instance.on('transaction', () => {
      requestAnimationFrame(() => {
        requestAnimationFrame(() => {
          if (isMounted) {
            forceUpdate()
          }
        })
      })
    })

    return () => {
      // @ts-ignore
      instance.destroy()
      hubclient.close()
      isMounted = false
    }
  }, deps)

  return editor
}