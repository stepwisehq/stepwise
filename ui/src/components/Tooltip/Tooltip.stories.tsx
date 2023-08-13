import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from '@storybook/client-api'

import { Tooltip, TooltipTrigger } from './Tooltip'
import { AriaButton } from '../AriaButton/AriaButton'
import { Icon } from '../Icon'
import { IconEdit } from '@tabler/icons-react'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Tooltip',
    component: Tooltip,
    tags: ['autodocs'],
} satisfies Meta<typeof Tooltip>

export default meta
type Story = StoryObj<typeof meta>


export const Default: Story = {
    render(args) {return (
        <TooltipTrigger>
            <AriaButton><Icon icon={IconEdit}/></AriaButton>
            <Tooltip {...args}>
                Edit
            </Tooltip>
        </TooltipTrigger>
    )}
}

export const Open: Story = {
    render(args) {return (
        <TooltipTrigger isOpen>
            <AriaButton><Icon icon={IconEdit}/></AriaButton>
            <Tooltip {...args}>
                Edit
            </Tooltip>
        </TooltipTrigger>
    )}
}