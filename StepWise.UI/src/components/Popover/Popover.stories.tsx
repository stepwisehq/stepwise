import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from 'storybook/preview-api'

import { SwPopover } from './Popover'
import { SwButton } from '../Button/Button'
import { Icon } from '../Icon'
import { IconDots, IconEdit } from '@tabler/icons-react'
import { DialogTrigger } from 'react-aria-components'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Popover',
    component: SwPopover,
    tags: ['autodocs'],
} satisfies Meta<typeof SwPopover>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    render() {return(
        <DialogTrigger>
            <SwButton isQuiet><Icon icon={IconDots}/></SwButton>
            <SwPopover>
                Hello
            </SwPopover>
        </DialogTrigger>
    )}
}

export const IsOpen: Story = {
    render() {return(
        <DialogTrigger isOpen>
            <SwButton><Icon icon={IconDots}/></SwButton>
            <SwPopover>
                Hello
            </SwPopover>
        </DialogTrigger>
    )}
}