import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from 'storybook/preview-api'

import { SwButton } from '../Button/Button'
import { Icon } from '../Icon'
import { IconCursorText, IconEdit, IconTrash } from '@tabler/icons-react'
import { IconDots } from '@tabler/icons-react'
import { SwPopover } from '../Popover/Popover'
import { Keyboard, Text } from 'react-aria-components'
import { SwQRCode } from './QRCode'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/QRCode',
    component: SwQRCode,
    tags: ['autodocs'],
} satisfies Meta<typeof SwQRCode>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    args: {
        value: 'https://www.google.com'
    },
    decorators: [(Story) => <div className="w-80 h-80"><Story/></div>],
}