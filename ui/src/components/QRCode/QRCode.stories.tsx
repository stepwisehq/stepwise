import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from '@storybook/client-api'

import { AriaButton } from '../AriaButton/AriaButton'
import { Icon } from '../Icon'
import { IconCursorText, IconEdit, IconTrash } from '@tabler/icons-react'
import { IconDots } from '@tabler/icons-react'
import { Popover } from '../Popover/Popover'
import { Keyboard, Text } from 'react-aria-components'
import { QRCode } from './QRCode'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/QRCode',
    component: QRCode,
    tags: ['autodocs'],
} satisfies Meta<typeof QRCode>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    args: {
        value: 'https://www.google.com'
    },
    decorators: [(Story) => <div className="w-80 h-80"><Story/></div>],
}