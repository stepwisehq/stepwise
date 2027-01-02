import { useSearch } from '@tanstack/react-router'
import { useQuery } from '@tanstack/react-query'
import { ClientError } from '@/client'
import { useRootStore } from '@/hooks/useStores'
import { IconBook, IconRefresh } from '@tabler/icons-react'
import { SwButton } from '@/components/Button'
import { Logo } from '@/components/Logo'
import { RoutePath } from '@/routePaths'

function duration(seconds: number) {
    const [value, unit] = seconds % 86400 === 0 ? [seconds / 86400, 'day']
        : seconds % 60 === 0 ? [seconds / 60, 'minute'] : [seconds, 'second']
    return `${value} ${unit}${value === 1 ? '' : 's'}`
}

export function ConsentScreen() {
    const { sw } = useRootStore()
    const { client_id, request_uri } = useSearch({ from: RoutePath.AuthConsent })
    const { data: consent, isLoading } = useQuery({
        queryKey: ['connected-app-consent', client_id, request_uri],
        enabled: !!client_id && !!request_uri,
        gcTime: 0,
        staleTime: Infinity,
        retry: false,
        queryFn: async ({ signal }) => {
            const request = { client_id, request_uri }
            try {
                return (await sw.connectedAppConsent(request, { signal, redirect: 'error' })).data
            } catch (error) {
                // Only a full navigation can resume login or deliver a denial to the native client.
                if (error instanceof ClientError && error.status === 409)
                    location.replace(`/connect/authorize?${new URLSearchParams(request)}`)
                throw error
            }
        },
    })

    return <main className="flex h-dvh overflow-y-auto bg-linear-to-br from-login-gradient-start to-login-gradient-end p-4 text-content">
        <div className="m-auto w-full min-w-0 max-w-lg rounded-2xl bg-surface p-6 wrap-anywhere shadow-xl sm:p-9">
            <Logo size="md" />
            {isLoading ? <p role="status" className="mt-7">Loading request…</p> : consent ? <>
                <h1 className="mt-7 text-6xl font-semibold tracking-tight">Connect {consent.appName} to StepWise?</h1>
                <p className="mt-2 text-base text-content-muted">Signed in as <strong>{consent.account}</strong> in <strong>{consent.orgName}</strong>.</p>
                <div className="my-6 grid grid-cols-[auto_1fr] gap-x-3 gap-y-5 border-y border-control-border py-6 text-base">
                    <IconBook className="text-accent" size={20} />
                    <div>
                        <h2 className="font-semibold">Search and read published pages</h2>
                        <p className="mt-1 text-content-muted">{consent.appName} can read pages available to you for up to {duration(consent.accessTokenLifetimeSeconds)} at a time.</p>
                        <code className="mt-2 block text-xs text-content-muted">{consent.resource}</code>
                    </div>
                    <IconRefresh className="text-accent" size={20} />
                    {consent.refreshTokenLifetimeSeconds ? <div>
                        <h2 className="font-semibold">Renew access even after you sign out</h2>
                        <p className="mt-1 text-content-muted">Each renewal gives {consent.appName} another {duration(consent.refreshTokenLifetimeSeconds)} to renew. If that window expires, you’ll need to approve again.</p>
                    </div> : <p>{consent.appName} cannot renew access automatically.</p>}
                </div>
                <p className="text-sm text-content-muted">To stop access on all devices, disconnect {consent.appName} in <a className="text-accent underline" href="/connect/apps" target="_blank" rel="noreferrer">Settings → Connected apps</a>.</p>
                <form method="post" action="/connect/authorize" className="mt-7 flex justify-end gap-3">
                    <input type="hidden" name={consent.formFieldName} value={consent.requestToken} />
                    <input type="hidden" name="client_id" value={consent.clientId} />
                    <input type="hidden" name="request_uri" value={consent.requestUri} />
                    <input type="hidden" name="interaction" value={consent.interaction} />
                    <SwButton type="submit" name="decision" value="deny">Deny</SwButton>
                    <SwButton type="submit" name="decision" value="approve" variant="primary">Approve</SwButton>
                </form>
            </> : <div role="alert" className="mt-7">
                <h1 className="text-4xl font-semibold">Couldn’t open this request</h1>
                <p className="mt-2 text-content-muted">The request may have expired. Restart the connection from the app.</p>
            </div>}
        </div>
    </main>
}
