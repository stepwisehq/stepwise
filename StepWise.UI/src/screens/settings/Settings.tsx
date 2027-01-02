import { Dialog, Heading, Modal, ModalOverlay, Tab, TabList, TabPanel, Tabs } from 'react-aria-components'
import { observer } from 'mobx-react-lite'
import { IconPlugConnected, IconUser, IconX } from '@tabler/icons-react'
import { SwButton } from '@/components/Button'
import { Logo } from '@/components/Logo'
import { useAuthStore } from '@/hooks/useStores'
import { UserAvatar } from '@/components/widgets/user/UserAvatar'
import { ThemePicker } from '@/components/widgets/quickits/ThemePicker'
import { ConnectedApps } from './ConnectedApps'
import './Settings.css'

export function ConnectedAppsScreen() {
    return <main className="h-dvh overflow-y-auto bg-surface px-5 py-10 text-content">
        <div className="mx-auto max-w-[900px]">
            <a href="/" aria-label="Open StepWise" className="mb-10 block w-fit"><Logo size="md" /></a>
            <ConnectedApps />
        </div>
    </main>
}

export function Settings({ onClose }: { onClose: () => void }) {
    return <ModalOverlay className="settings-overlay" isOpen isDismissable onOpenChange={isOpen => { if (!isOpen) onClose() }}>
        <Modal className="settings-modal">
            <Dialog className="settings-dialog" aria-label="Settings">
                <header className="settings-header">
                    <Heading slot="title">Settings</Heading>
                    <SwButton variant="icon" aria-label="Close settings" onPress={onClose}><IconX size={20} /></SwButton>
                </header>
                <Tabs className="settings-layout" orientation="vertical">
                    <TabList className="settings-nav" aria-label="Settings sections">
                        <Tab id="account"><IconUser size={18} />Account</Tab>
                        <Tab id="connected-apps"><IconPlugConnected size={18} />Connected apps</Tab>
                    </TabList>
                    <TabPanel className="settings-panel" id="account"><Account /></TabPanel>
                    <TabPanel className="settings-panel" id="connected-apps"><ConnectedApps /></TabPanel>
                </Tabs>
            </Dialog>
        </Modal>
    </ModalOverlay>
}

const Account = observer(() => {
    const auth = useAuthStore()
    return <section className="settings-section">
        <h2>Account</h2>
        <div className="settings-account">
            <UserAvatar user={auth.user ?? undefined} />
            <div>
                <p className="text-sm text-content-muted">Signed in as</p>
                <p className="font-semibold">{auth.user?.userName}</p>
            </div>
        </div>
        <section className="settings-appearance">
            <h3>Appearance</h3>
            <p className="settings-description">Your theme preference is saved in this browser.</p>
            <div className="mt-4"><ThemePicker /></div>
        </section>
    </section>
})
