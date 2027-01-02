import { RoutePath } from '@/routePaths'
import { SwButton } from "@/components/Button"
import { Icon } from "@/components/Icon"
import { SwMenu, SwMenuItem, SwMenuTrigger } from "@/components/Menu/Menu"
import { Modal } from "@/components/Modal"
import { SwPopover } from "@/components/Popover/Popover"
import { SwText } from "@/components/Text/Text"
import { OrgContext, WorkspaceContext } from "@/contexts"
import { useAuthStore, useRootStore } from "@/hooks/useStores"
import { LoginWidget } from "@/widgets/Login"
import { IconLogin, IconLogout, IconSettings } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { Key, useContext, useEffect, useState } from "react"
import { Dialog, Heading, Separator } from "react-aria-components"
import {LogoIcon} from "@/components/Logo/LogoIcon"
import { PageSearchBar } from "@/components/widgets/PageSearch/PageSearch"
import { SwToggleButton } from "@/components"
import { useAppStore } from "@/stores/AppStore"
import { useOrgCtx } from "@/stores/OrgStore"
import { SwSelectItem, SwSelect } from "@/components/Select/Select"
import { useNavigate } from "@tanstack/react-router"
import type { WorkspaceDto } from "@/client"
import { Settings } from '@/screens/settings/Settings'
import { UserAvatar } from "@/components/widgets/user/UserAvatar"


export const Header = observer(() => {
    const orgCtx = useContext(OrgContext)!
    const orgs = useOrgCtx()
    const app = useAppStore()

    return (
                <div className="h-12 flex-shrink-0 px-3 text-content">
                        <div className="flex justify-between items-center h-full">
                            <div className='flex items-center text-2xl font-extrabold space-x-2 block flex-none'>
                                <LogoIcon/>
                                <OrgMenu/>
                                <WorkspaceMenu/>
                            </div>
                            <div className="flex items-center shrink-0 h-full flex-grow px-16 max-w-[800px]">
                                <PageSearchBar/>
                            </div>
                            <div className="flex gap-2 items-center ">
                                <SwToggleButton isQuiet isSelected={app.screen == 'page'} onPress={() => app.navigateToPages()}>Knowledge</SwToggleButton>
                                {/* <SwToggleButton isQuiet isSelected={app.screen == 'activity'} onPress={() => app.navigateToActivity()}>Activity</SwToggleButton> */}
                                {/* <SwToggleButton isQuiet isDisabled>Vault</SwToggleButton>
                                <SwToggleButton isQuiet isDisabled>Integrations</SwToggleButton> */}
                                {/* <SwToggleButton isQuiet isDisabled>Settings</SwToggleButton> */}
                                {/* <AriaTextField aria-label="Search" icon={IconSearch} placeholder="Search"/> */}
                                <UserMenu/>
                                        {/* <Dialog>
                                        {({close}) =>
                                            <div>
                                                <LoginWidget onLogin={() => {console.log('Submit'); close();}} />
                                            </div>
                                        }
                                    </Dialog> */}
                            </div>
                        </div>
                </div>
    )
})
Header.displayName = 'Header'

const UserMenu = observer(() => {
    const auth = useAuthStore()
    const [dialog, setDialog] = useState<'login' | 'settings' | null>(null)

    const handleSelect = (id: Key) => {
        if (id === 'login' || id === 'settings') setDialog(id)
        if (id === 'logout') auth.logout()
    }

    const menu = <SwMenuTrigger>
        <SwButton aria-label="Account menu" variant="icon"><UserAvatar user={auth.user ?? undefined} /></SwButton>
        <SwPopover>
            <div className="p-2">
                <SwMenu onAction={handleSelect}>
                    {auth.user && <SwMenuItem id="settings">
                        <Icon icon={IconSettings}/>
                        <SwText slot="label">Settings</SwText>
                    </SwMenuItem>}
                    <SwMenuItem id="login" >
                        <Icon icon={IconLogin}/>
                        <SwText slot="label">Login</SwText>
                    </SwMenuItem>
                    <SwMenuItem id="logout" >
                        <Icon icon={IconLogout}/>
                        <SwText slot="label">Logout</SwText>
                    </SwMenuItem>
                </SwMenu>
            </div>
        </SwPopover>
    </SwMenuTrigger>

    return <>
        {menu}
        {dialog === 'login' && <LoginModal isOpen close={() => setDialog(null)} />}
        {dialog === 'settings' && <Settings onClose={() => setDialog(null)} />}
    </>
})

const OrgMenu = observer(() => {
    const navigate = useNavigate()
    const orgCtx = useContext(OrgContext)!
    const orgs = useOrgCtx()

    if (orgs.orgs.length <=1)
        return <span className="uppercase font-medium text-content-muted tracking-tightest text-lg">{orgCtx.org?.name ?? ""}</span>
    else
        return (
            <SwSelect
                selectedKey={orgCtx.orgId?.toString()}
                onSelectionChange={(key) => {
                    if (!key) return
                    navigate({to: "/"})
                    orgCtx.orgId = Number.parseInt(key.toString())
                }}>
                {orgs.orgs.map(o => <SwSelectItem key={o.id} id={o.id.toString()}>{o.name}</SwSelectItem>)}
            </SwSelect>
        )
})

const WorkspaceMenu = observer(() => {
    const navigate = useNavigate()
    const orgCtx = useContext(OrgContext)!
    const workspace = useContext(WorkspaceContext)!
    const { sw } = useRootStore()
    const orgId = orgCtx.orgId
    const [workspaces, setWorkspaces] = useState<WorkspaceDto[]>([])

    useEffect(() => {
        let cancelled = false
        setWorkspaces([])
        if (orgId) {
            sw.workspaceList({ org: orgId }).then(({ data }) => {
                if (!cancelled) setWorkspaces(data)
            })
        }
        return () => { cancelled = true }
    }, [orgId, sw])

    return (
        <SwSelect
            aria-label="Workspace"
            selectedKey={workspace.activeWorkspaceId?.toString() ?? null}
            isDisabled={workspaces.length === 0}
            onSelectionChange={key => {
                if (key && Number(key) !== workspace.activeWorkspaceId)
                    navigate({to: RoutePath.EditPage, params: {org: String(orgId), workspace: String(key), page: undefined}})
            }}>
            {workspaces.map(item => <SwSelectItem key={item.id} id={item.id.toString()}>{item.name}</SwSelectItem>)}
        </SwSelect>
    )
})

interface LoginModalProps {
    isOpen: boolean
    close: () => void
}

const LoginModal = observer(({close, isOpen}: LoginModalProps) => {
    return (
        <Modal isOpen={isOpen} isDismissable onOpenChange={close}>
            <Dialog>
                <Heading slot="heading">Login</Heading>
                <Separator slot="separator"/>
                <LoginWidget onLogin={close}/>
            </Dialog>
        </Modal>
    )
})
