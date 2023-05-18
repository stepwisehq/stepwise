import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from '@storybook/client-api'

import { Menu, MenuButton, MenuItem, MenuTrigger } from './Menu'
import { AriaButton } from '../AriaButton/AriaButton'
import { Icon } from '../Icon'
import { IconEdit } from '@tabler/icons-react'
import { IconDots } from '@tabler/icons-react'
import { Popover } from '../Popover/Popover'
import { Keyboard, Text } from 'react-aria-components'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
  title: 'Components/Menu',
  component: MenuButton,
  tags: ['autodocs'],
} satisfies Meta<typeof MenuButton>

export default meta;
type Story = StoryObj<typeof meta>



export const Default: Story = {
    render() {return (
        <MenuTrigger>
            <AriaButton isQuiet><Icon icon={IconDots}/></AriaButton>
            <Popover>
                <Menu>
                    <MenuItem id="cut">Cut</MenuItem>
                    <MenuItem id="copy">Copy</MenuItem>
                    <MenuItem id="pate">Paste</MenuItem>
                </Menu>
            </Popover>
        </MenuTrigger>
    )}
}

export const IsOpen: Story = {
    render() {return (
        <MenuTrigger isOpen>
            <AriaButton isQuiet><Icon icon={IconDots}/></AriaButton>
            <Popover>
            <Menu>
                <MenuItem id="copy" textValue='Copy'>
                    <Text slot="label">Copy</Text>
                    <Text slot="description">Copy the selected text</Text>
                    <Keyboard>⌘C</Keyboard>
                </MenuItem>
                <MenuItem id="paste" textValue='Paste'>
                    <Text slot="label">Paste</Text>
                    <Text slot="description">Paste the selected text</Text>
                    <Keyboard>⌘V</Keyboard>
                </MenuItem>
            </Menu>
            </Popover>
        </MenuTrigger>
    )}
}