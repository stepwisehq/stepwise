import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from '@storybook/client-api'

import { SwMenu, SwMenuButton, MenuItem, SwMenuTrigger } from './Menu'
import { SwButton } from '../Button/Button'
import { Icon } from '../Icon'
import { IconCursorText, IconEdit, IconTrash } from '@tabler/icons-react'
import { IconDots } from '@tabler/icons-react'
import { SwPopover } from '../Popover/Popover'
import { Keyboard, Text } from 'react-aria-components'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Menu',
    component: SwMenuTrigger,
    tags: ['autodocs'],
} satisfies Meta<typeof SwMenuTrigger>

export default meta
type Story = StoryObj<typeof meta>



export const Default: Story = {
    render(args) {
        const [_, updateArgs] = useArgs()

        return (
        <SwMenuTrigger {...args} onOpenChange={(isOpen) => updateArgs({isOpen})}>
            <SwButton isQuiet><Icon icon={IconDots}/></SwButton>
            <SwPopover>
                <SwMenu>
                    <MenuItem id="cut">
                        <Icon icon={IconCursorText}/>
                        <Text slot="label">Cut</Text>
                    </MenuItem>
                    <MenuItem id="delete">
                        <Icon icon={IconTrash}/>
                        <Text slot="label">Delete</Text>
                    </MenuItem>
                    <MenuItem id="copy">Copy</MenuItem>
                    <MenuItem id="paste">Paste</MenuItem>
                </SwMenu>
            </SwPopover>
        </SwMenuTrigger>
        )}
}

export const IsOpen: Story = {
    render() {return (
        <SwMenuTrigger isOpen>
            <SwButton isQuiet><Icon icon={IconDots}/></SwButton>
            <SwPopover>
            <SwMenu>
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
                <MenuItem id="rename" textValue='Rename'>
                    <Icon icon={IconCursorText}/>
                    <Text slot="label">Rename</Text>
                    <Text slot="description">Paste the selected text here.</Text>
                    <Keyboard>⌘V</Keyboard>
                </MenuItem>
                <MenuItem id="move" textValue='Move'>
                    <Icon icon={IconCursorText}/>
                    <Text slot="label">Move</Text>
                </MenuItem>
            </SwMenu>
            </SwPopover>
        </SwMenuTrigger>
    )}
}