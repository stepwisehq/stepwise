import { Button } from "@/components/Button"
import { AriaTextField } from "@/components/AriaTextField/TextField"
import { Avatar } from "@/components/Avatar/Avatar"
import { Icon } from "@/components/Icon"
import { Menu, MenuItem, MenuTrigger } from "@/components/Menu/Menu"
import { Modal } from "@/components/Modal"
import { Popover } from "@/components/Popover/Popover"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { Text } from "@/components/Text/Text"
import { OrgContext } from "@/contexts"
import { useAuthStore } from "@/hooks/useStores"
import { LoginWidget } from "@/widgets/Login"
import { IconLogin, IconLogout, IconSearch } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { Key, useContext, useEffect, useState } from "react"
import { Dialog, Heading, Separator } from "react-aria-components"
import {LogoIcon} from "@/components/Logo/LogoIcon"
import { AriaToggleButton } from "@/components/AriaToggleButton"
import { RunbookSearch } from "@/components/ComboBox/ComboBox2"


export const Header = observer(() => {
    const orgCtx = useContext(OrgContext)!
    return (
                <div className="h-14 bg-gray-50 flex-shrink-0 px-4 border-b border-gray-300 dark:border-zinc-700 dark:bg-zinc-900  dark:text-white">
                        <SplitGroup>
                            <span className='text-2xl font-extrabold space-x-2'>
                                <LogoIcon/>
                                <span className="font-bold tracking-wide text-transparent bg-clip-text bg-gradient-to-r from-purple-700 to-pink-600">{orgCtx.org?.name ?? ""}</span>
                            </span>
                            <div className="flex gap-4 items-center shrink">
                                <AriaToggleButton isQuiet isSelected isDisabled>Runbooks</AriaToggleButton>
                                <AriaToggleButton isQuiet isDisabled>Activity</AriaToggleButton>
                                <AriaToggleButton isQuiet isDisabled>Vault</AriaToggleButton>
                                <AriaToggleButton isQuiet isDisabled>Integrations</AriaToggleButton>
                                <AriaToggleButton isQuiet isDisabled>Settings</AriaToggleButton>
                                {/* <AriaTextField aria-label="Search" icon={IconSearch} placeholder="Search"/> */}
                                <RunbookSearch/>
                                <UserMenu/>
                                        {/* <Dialog>
                                        {({close}) =>
                                            <div>
                                                <LoginWidget onLogin={() => {console.log('Submit'); close();}} />
                                            </div>
                                        }
                                    </Dialog> */}
                            </div>
                        </SplitGroup>
                </div>
    )
})
Header.displayName = 'Header'

const UserMenu = observer(() => {
    const auth = useAuthStore()
    const [isLoginOpen, setIsLoginOpen] = useState(false)

    const handleSelect = (id: Key) => {
        if (id == 'login') setIsLoginOpen(true)
        if (id == 'logout') auth.logout()
    }

    useEffect(() => {
        console.log('User menu render')
        return () => {console.log('User menu unmount')}
    }, [])

    return (<MenuTrigger>
        <Button variant="icon" ><Avatar/></Button>
        <Popover>
            <Menu onAction={handleSelect}>
                <MenuItem id="login" >
                    <Icon icon={IconLogin}/>
                    <Text slot="label">Login</Text>
                </MenuItem>
                <MenuItem id="logout" >
                    <Icon icon={IconLogout}/>
                    <Text slot="label">Logout</Text>
                </MenuItem>
            </Menu>
        </Popover>
        {isLoginOpen && <LoginModal isOpen={isLoginOpen} close={() => setIsLoginOpen(false)}/>}
    </MenuTrigger>)
})


interface LoginModalProps {
    isOpen: boolean
    close: () => void
}

const LoginModal = observer(({close, isOpen}: LoginModalProps) => {
    return (
        <Modal isOpen={isOpen} isDismissable isKeyboardDismissDisabled onOpenChange={close}>
            <Dialog>
                <Heading slot="heading">Login</Heading>
                <Separator slot="separator"/>
                <LoginWidget onLogin={close}/>
            </Dialog>
        </Modal>
    )
})