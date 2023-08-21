import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from '@storybook/client-api'

import { SwPanel } from './Panel'
import { SwButton } from '../Button/Button'
import { Icon } from '../Icon'
import { IconDots, IconEdit } from '@tabler/icons-react'
import { DialogTrigger } from 'react-aria-components'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Content/Panel',
    component: SwPanel,
    tags: ['autodocs'],
} satisfies Meta<typeof SwPanel>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    args: { id:"foo", axis: "left"},
    render: (args) => (
        <SwPanel {...args}>
            <div className="h-full w-full bg-slate-500">
                Foo
            </div>
        </SwPanel>
    )
}