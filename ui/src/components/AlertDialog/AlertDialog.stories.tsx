import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from '@storybook/client-api'

import { AlertDialog } from './AlertDialog'
import { AriaButton } from '../AriaButton/AriaButton'
import { Icon } from '../Icon'
import { IconCursorText, IconEdit, IconTrash } from '@tabler/icons-react'
import { IconDots } from '@tabler/icons-react'
import { Popover } from '../Popover/Popover'
import { DialogTrigger, Heading, Keyboard } from 'react-aria-components'
import { Modal } from '../Modal'
import { Text } from '../Text/Text'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/AlertDialog',
    component: AlertDialog,
    tags: ['autodocs'],
} satisfies Meta<typeof AlertDialog>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    args: {
        title: 'Delete?',
        onPrimaryAction: () => alert('Delete'),
        onSecondaryAction: () => alert('Cancel'),
    },
    render: (args) => (
        <DialogTrigger>
            <AriaButton>
                <Icon icon={IconTrash}/>
                <Text>Delete</Text>
            </AriaButton>
            <AlertDialog {...args}>
                Are you sure you would like to delete this item?
            </AlertDialog>
        </DialogTrigger>
    )
}