import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from '@storybook/client-api'

import { Dialog } from './Dialog'
import { AriaButton } from '../AriaButton/AriaButton'
import { Icon } from '../Icon'
import { IconCursorText, IconEdit, IconTrash } from '@tabler/icons-react'
import { IconDots } from '@tabler/icons-react'
import { Popover } from '../Popover/Popover'
import { Heading, Separator } from 'react-aria-components'
import { Content } from '../Content/Content'
import { SplitGroup } from '../SplitGroup/SplitGroup'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Dialog',
    component: Dialog,
    tags: ['autodocs'],
} satisfies Meta<typeof Dialog>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    render: (args) => (
        <Dialog {...args}>
            <Heading slot="heading">Delete</Heading>
            <Separator slot="separator"/>
            <Content>Foo</Content>
            <SplitGroup>
                <AriaButton>Cancel</AriaButton>
                <AriaButton>Delete</AriaButton>
            </SplitGroup>
        </Dialog>
    )
}