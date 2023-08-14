import { AriaButton } from "@/components/AriaButton/AriaButton"
import { AriaTextField } from "@/components/AriaTextField/TextField"
import { Avatar } from "@/components/Avatar/Avatar"
import { Icon } from "@/components/Icon"
import { SearchField } from "@/components/Input/SearchField"
import { TextField } from "@/components/Input/TextField"
import { Link } from "@/components/Link"
import { Menu, MenuItem, MenuTrigger } from "@/components/Menu/Menu"
import { Modal } from "@/components/Modal"
import { Popover } from "@/components/Popover/Popover"
import { SplitGroup } from "@/components/SplitGroup/SplitGroup"
import { Text } from "@/components/Text/Text"
import { ToggleButton } from "@/components/ToggleButton"
import { Tooltip } from "@/components/Tooltip/Tooltip"
import { AuthContext, OrgContext } from "@/contexts"
import { useAuthStore } from "@/hooks/useStores"
import { LoginWidget } from "@/widgets/Login"
import { IconLogin, IconLogout, IconSearch, IconUser } from "@tabler/icons-react"
import { observer } from "mobx-react-lite"
import { Key, useContext, useEffect, useState } from "react"
import { Button, Dialog, DialogTrigger, Heading, Separator, TooltipTrigger } from "react-aria-components"
import {LogoIcon} from "@/components/Logo/LogoIcon"


export const Header = observer(() => {
    const orgCtx = useContext(OrgContext)!
    return (
                <div className="h-14 bg-gray-50 flex-shrink-0 px-4 border-b border-gray-300 dark:border-zinc-700 dark:bg-zinc-900  dark:text-white">
                        <SplitGroup>
                            <span className='text-2xl font-extrabold space-x-2'>
                                <LogoIcon/>
                                <span>{orgCtx.org?.name ?? ""}</span>
                            </span>
                            <div className="flex gap-4 items-center shrink">
                                <ToggleButton isQuiet isSelected isDisabled>Runbooks</ToggleButton>
                                <ToggleButton isQuiet isDisabled>Activity</ToggleButton>
                                <ToggleButton isQuiet isDisabled>Vault</ToggleButton>
                                <ToggleButton isQuiet isDisabled>Integrations</ToggleButton>
                                <ToggleButton isQuiet isDisabled>Settings</ToggleButton>
                                <AriaTextField aria-label="Search" icon={IconSearch} placeholder="Search"/>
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
        <AriaButton variant="icon" ><Avatar/></AriaButton>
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