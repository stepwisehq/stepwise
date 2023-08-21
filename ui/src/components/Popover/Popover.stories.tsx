import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from '@storybook/client-api'

import { Popover } from './Popover'
import { SwButton } from '../Button/Button'
import { Icon } from '../Icon'
import { IconDots, IconEdit } from '@tabler/icons-react'
import { DialogTrigger } from 'react-aria-components'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Popover',
    component: Popover,
    tags: ['autodocs'],
} satisfies Meta<typeof Popover>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    render() {return(
        <DialogTrigger>
            <SwButton isQuiet><Icon icon={IconDots}/></SwButton>
            <Popover>
                Hello
            </Popover>
        </DialogTrigger>
    )}
}

export const IsOpen: Story = {
    render() {return(
        <DialogTrigger isOpen>
            <SwButton><Icon icon={IconDots}/></SwButton>
            <Popover>
                Hello
            </Popover>
        </DialogTrigger>
    )}
}