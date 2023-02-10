import { DependencyList, useEffect, useState } from 'react'

import { Editor } from '@tiptap/react'
import { HubClient } from '../hub-client/HubClient.js'
import { EditorState } from 'prosemirror-state'

import { collab } from '@stepwisehq/prosemirror-collab-commit/collab-commit'

function useForceUpdate() {
  const [, setValue] = useState(0)

  return () => setValue(value => value + 1)
}

export const useStepWiseEditor = (options: Partial<any> = {}, deps: DependencyList = []) => {
  const [editor, setEditor] = useState<Editor | null>(null)
  const forceUpdate = useForceUpdate()

  useEffect(() => {
    let isMounted = true

    // @ts-ignore
    const instance = new Editor(options) as any
    instance.registerPlugin(collab())
    setEditor(instance)

    const hubclient = new HubClient({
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