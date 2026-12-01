import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from 'storybook/preview-api'

import { SwMenu, SwMenuButton, SwMenuItem, SwMenuTrigger } from './Menu'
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
    args: {
        children: null as never,
    },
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
                    <SwMenuItem id="cut">
                        <Icon icon={IconCursorText}/>
                        <Text slot="label">Cut</Text>
                    </SwMenuItem>
                    <SwMenuItem id="delete">
                        <Icon icon={IconTrash}/>
                        <Text slot="label">Delete</Text>
                    </SwMenuItem>
                    <SwMenuItem id="copy">Copy</SwMenuItem>
                    <SwMenuItem id="paste">Paste</SwMenuItem>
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
                <SwMenuItem id="copy" textValue='Copy'>
                    <Text slot="label">Copy</Text>
                    <Text slot="description">Copy the selected text</Text>
                    <Keyboard>⌘C</Keyboard>
                </SwMenuItem>
                <SwMenuItem id="paste" textValue='Paste'>
                    <Text slot="label">Paste</Text>
                    <Text slot="description">Paste the selected text</Text>
                    <Keyboard>⌘V</Keyboard>
                </SwMenuItem>
                <SwMenuItem id="rename" textValue='Rename'>
                    <Icon icon={IconCursorText}/>
                    <Text slot="label">Rename</Text>
                    <Text slot="description">Paste the selected text here.</Text>
                    <Keyboard>⌘V</Keyboard>
                </SwMenuItem>
                <SwMenuItem id="move" textValue='Move'>
                    <Icon icon={IconCursorText}/>
                    <Text slot="label">Move</Text>
                </SwMenuItem>
            </SwMenu>
            </SwPopover>
        </SwMenuTrigger>
    )}
}
