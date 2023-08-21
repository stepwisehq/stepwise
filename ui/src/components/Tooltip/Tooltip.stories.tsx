import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from '@storybook/client-api'

import { SwTooltip, SwTooltipTrigger } from './Tooltip'
import { SwButton } from '../Button/Button'
import { Icon } from '../Icon'
import { IconEdit } from '@tabler/icons-react'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Tooltip',
    component: SwTooltip,
    tags: ['autodocs'],
} satisfies Meta<typeof SwTooltip>

export default meta
type Story = StoryObj<typeof meta>


export const Default: Story = {
    render(args) {return (
        <SwTooltipTrigger>
            <SwButton><Icon icon={IconEdit}/></SwButton>
            <SwTooltip {...args}>
                Edit
            </SwTooltip>
        </SwTooltipTrigger>
    )}
}

export const Open: Story = {
    render(args) {return (
        <SwTooltipTrigger isOpen>
            <SwButton><Icon icon={IconEdit}/></SwButton>
            <SwTooltip {...args}>
                Edit
            </SwTooltip>
        </SwTooltipTrigger>
    )}
}