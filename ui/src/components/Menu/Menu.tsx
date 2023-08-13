import {Item, ItemProps, Menu as AriaMenu, MenuProps, MenuTrigger as AriaMenuTrigger, MenuTriggerProps} from 'react-aria-components'
import { AriaButton } from '../AriaButton/AriaButton'

import './Menu.css'
import { Popover } from '../Popover/Popover'


export const MenuTrigger = AriaMenuTrigger
export const Menu = AriaMenu

interface MyMenuButtonProps<T>
  extends MenuProps<T>, Omit<MenuTriggerProps, 'children'> {
  label?: string;
}

export const MenuButton = <T extends object>(
    { label, children, ...props }: MyMenuButtonProps<T>
) => {
    return (
    <AriaMenuTrigger {...props}>
      <AriaButton>{label}</AriaButton>
      <Popover>
        <AriaMenu {...props}>
            {children}
        </AriaMenu>
      </Popover>
    </AriaMenuTrigger>
    )
}

export function MenuItem(props: ItemProps) {
    return (
    <Item
        {...props}
    />
    )
}


