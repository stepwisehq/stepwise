import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from '@storybook/client-api'

import { SwAlertDialog } from './AlertDialog'
import { SwButton } from '../Button/Button'
import { Icon } from '../Icon'
import { IconCursorText, IconEdit, IconTrash } from '@tabler/icons-react'
import { IconDots } from '@tabler/icons-react'
import { SwPopover } from '../Popover/Popover'
import { DialogTrigger, Heading, Keyboard } from 'react-aria-components'
import { Modal } from '../Modal'
import { SwText } from '../Text/Text'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/AlertDialog',
    component: SwAlertDialog,
    tags: ['autodocs'],
} satisfies Meta<typeof SwAlertDialog>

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
            <SwButton>
                <Icon icon={IconTrash}/>
                <SwText>Delete</SwText>
            </SwButton>
            <SwAlertDialog {...args}>
                Are you sure you would like to delete this item?
            </SwAlertDialog>
        </DialogTrigger>
    )
}