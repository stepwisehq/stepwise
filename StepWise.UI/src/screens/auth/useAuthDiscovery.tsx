import { useCallback, useEffect, useState } from 'react'
import { AuthInfoDto } from '@/client'
import { SwButton } from '@/components'
import { useRootStore } from '@/hooks/useStores'

export function useAuthDiscovery() {
    const root = useRootStore()
    const [auth, setAuth] = useState<AuthInfoDto>()
    const [isLoading, setIsLoading] = useState(true)
    const [hasError, setHasError] = useState(false)

    const refresh = useCallback(async () => {
        setIsLoading(true)
        setHasError(false)
        try {
            setAuth((await root.sw.authGet()).data)
        } catch {
            setHasError(true)
        } finally {
            setIsLoading(false)
        }
    }, [root])

    useEffect(() => { void refresh() }, [refresh])

    return { auth, isLoading, hasError, refresh }
}

export function AuthDiscoveryStatus({ isLoading, refresh }: { isLoading: boolean, refresh: () => void }) {
    if (isLoading) return <p role="status" className="mt-6 text-content-muted">Loading sign-in options…</p>

    return <div className="mt-6">
        <p role="alert" className="mb-3 text-danger">Unable to load sign-in options. Please try again.</p>
        <SwButton onPress={refresh}>Retry</SwButton>
    </div>
}
