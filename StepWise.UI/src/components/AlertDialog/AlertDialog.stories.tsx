import type { Meta, StoryObj } from '@storybook/react'
import { expect, fn, userEvent, waitFor, within } from 'storybook/test'

import { SwAlertDialog } from './AlertDialog'
import { SwButton } from '../Button/Button'
import { Icon } from '../Icon'
import { IconTrash } from '@tabler/icons-react'
import { DialogTrigger } from 'react-aria-components'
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
        onPrimaryAction: fn(),
        onSecondaryAction: fn(),
    },
    render: ({isOpen: _isOpen, defaultOpen: _defaultOpen, onOpenChange: _onOpenChange, ...args}) => (
        <DialogTrigger>
            <SwButton>
                <Icon icon={IconTrash}/>
                <SwText>Delete</SwText>
            </SwButton>
            <SwAlertDialog {...args}>
                Are you sure you would like to delete this item?
            </SwAlertDialog>
        </DialogTrigger>
    ),
}

export const TriggerInteractions: Story = {
    ...Default,
    play: async ({ canvasElement, args }) => {
        const canvas = within(canvasElement)
        const body = within(canvasElement.ownerDocument.body)
        const trigger = canvas.getByRole('button', { name: 'Delete' })

        for (const [label, callback] of [['Cancel', args.onSecondaryAction], ['OK', args.onPrimaryAction]] as const) {
            trigger.focus()
            await userEvent.keyboard('{Enter}')
            const dialog = await body.findByRole('dialog', { name: 'Delete?' })
            within(dialog).getByRole('button', { name: label }).focus()
            await userEvent.keyboard('{Enter}')
            await expect(callback).toHaveBeenCalledTimes(1)
            await waitFor(() => expect(body.queryByRole('dialog')).not.toBeInTheDocument())
            await waitFor(() => expect(trigger).toHaveFocus())
        }

        await userEvent.keyboard('{Enter}')
        await body.findByRole('dialog', { name: 'Delete?' })
        await userEvent.keyboard('{Escape}')
        await waitFor(() => expect(body.queryByRole('dialog')).not.toBeInTheDocument())
        await waitFor(() => expect(trigger).toHaveFocus())
        await expect(args.onPrimaryAction).toHaveBeenCalledTimes(1)
        await expect(args.onSecondaryAction).toHaveBeenCalledTimes(1)
    },
}
