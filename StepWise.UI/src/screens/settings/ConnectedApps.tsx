import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Dialog, DialogTrigger, Heading, Modal, ModalOverlay } from 'react-aria-components'
import { IconPlugConnected } from '@tabler/icons-react'
import { ClientError, type ConnectedAppDto, type ConnectedAppsDto } from '@/client'
import { SwButton } from '@/components/Button'
import { useRootStore } from '@/hooks/useStores'

const connectionsKey = ['connected-apps']

export function ConnectedApps() {
    const { sw } = useRootStore()
    const connections = useQuery({
        queryKey: connectionsKey,
        queryFn: async ({ signal }) => (await sw.connectedAppList({
            signal: AbortSignal.any([signal, AbortSignal.timeout(30_000)]), redirect: 'error',
        })).data,
        gcTime: 0,
        retry: false,
        networkMode: 'always',
    })

    return <section className="settings-section">
        <div>
            <h2>Connected apps</h2>
            <p className="settings-description">Manage the apps you’ve allowed to access StepWise.</p>
        </div>
        {connections.isPending && <p role="status">Loading your connections…</p>}
        {connections.isError && (connections.error instanceof ClientError && connections.error.status === 404
            ? <div className="settings-state">
                <h3>Connected apps aren’t available</h3>
                <p>This installation hasn’t enabled connected apps.</p>
            </div>
            : <div className="settings-state" role="alert">
                <p>We couldn’t load your connections.</p>
                <SwButton onPress={() => connections.refetch()}>Try again</SwButton>
            </div>)}
        {connections.isSuccess && <ConnectionList connections={connections.data} />}
    </section>
}

function ConnectionList({ connections }: { connections: ConnectedAppsDto }) {
    const { sw } = useRootStore()
    const queryClient = useQueryClient()
    const disconnect = useMutation({
        mutationFn: async (app: ConnectedAppDto) => {
            const { response } = await sw.connectedAppDisconnect({
                grantId: app.id, RequestVerificationToken: connections.requestToken,
            }, { signal: AbortSignal.timeout(30_000), redirect: 'error' })
            if (response.status !== 204) throw new Error('Could not confirm disconnection')
        },
        onSuccess: () => queryClient.invalidateQueries({ queryKey: connectionsKey }),
        gcTime: 0,
        retry: false,
        networkMode: 'always',
    })

    if (disconnect.isError) return <div className="settings-state" role="alert">
        <p>We couldn’t confirm the disconnection. Reload your connections before trying again.</p>
        <SwButton onPress={() => queryClient.resetQueries({ queryKey: connectionsKey })}>Reload connections</SwButton>
    </div>

    return <>
        {disconnect.isSuccess && <p role="status">
            {disconnect.variables.appName} was disconnected from {disconnect.variables.orgName} on all devices.
        </p>}
        {connections.apps.length === 0 ? <div className="settings-state">
            <IconPlugConnected size={28} />
            <h3>No connected apps</h3>
            <p>To connect an app, start from that app and approve access in StepWise.</p>
        </div> : <ul className="settings-connections">
            {connections.apps.map(app => <li key={app.id} className="settings-connection">
                <div className="settings-connection-info">
                    <h3>{app.appName}</h3>
                    <p className="settings-description">Organization: {app.orgName}</p>
                </div>
                <DisconnectDialog app={app} isPending={disconnect.isPending}
                    onConfirm={close => disconnect.mutate(app, { onSettled: close })} />
            </li>)}
        </ul>}
    </>
}

function DisconnectDialog({ app, isPending, onConfirm }: {
    app: ConnectedAppDto
    isPending: boolean
    onConfirm: (close: () => void) => void
}) {
    return <DialogTrigger>
        <SwButton appearance="outline" variant="negative" isDisabled={isPending}>
            Disconnect all devices
        </SwButton>
        <ModalOverlay className="settings-overlay settings-confirm-overlay" isDismissable={!isPending} isKeyboardDismissDisabled={isPending}>
            <Modal className="settings-confirm-modal">
                <Dialog className="settings-confirm" aria-label="Confirm disconnect">
                    {({close}) => <>
                        <Heading slot="title">Disconnect {app.appName}?</Heading>
                        <p>This stops access and renewal for <strong>{app.orgName}</strong> on all devices. You’ll need to approve a new request to reconnect.</p>
                        <div className="settings-actions">
                            <SwButton autoFocus isDisabled={isPending} onPress={close}>Cancel</SwButton>
                            <SwButton variant="negative" isPending={isPending} onPress={() => onConfirm(close)}>
                                {isPending ? 'Disconnecting…' : 'Disconnect all devices'}
                            </SwButton>
                        </div>
                    </>}
                </Dialog>
            </Modal>
        </ModalOverlay>
    </DialogTrigger>
}
