import { useEffect, useState } from 'react'
import { observer } from 'mobx-react-lite'
import { useRootStore } from '@/hooks/useStores'
import { AssistantPanel } from './AssistantPanel'

export const Assistant = observer(() => {
    const root = useRootStore()
    const utilityBar = root.utilityBar
    const orgId = root.orgCtx.orgId
    const userName = root.auth.user?.userName
    const [enabled, setEnabled] = useState(false)
    const [open, setOpen] = useState(false)

    useEffect(() => {
        setEnabled(false)
        if (!userName) return

        const controller = new AbortController()
        fetch('/api/assistant', { signal: controller.signal })
            .then(async response => {
                if (response.ok) setEnabled((await response.json()).enabled === true)
            })
            .catch(() => {})
        return () => controller.abort()
    }, [userName])

    useEffect(() => {
        if (!enabled || !orgId || !userName) return

        utilityBar.addOrReplaceItem({
            id: 'assistant', type: 'action', group: 'right', visible: true,
            label: 'Assistant', action: () => setOpen(value => !value),
            'aria-expanded': open, 'aria-controls': 'assistant-panel',
        })
        return () => utilityBar.removeItem('assistant')
    }, [enabled, open, orgId, userName, utilityBar])

    if (!enabled || !orgId || !userName) return null

    return <AssistantPanel key={`${userName}:${orgId}`} orgId={orgId} open={open} onClose={() => setOpen(false)} />
})
