import type { Meta, StoryObj } from '@storybook/react'

import { SwBadge } from './Badge'
import { Icon } from '../Icon'
import { SwText } from '../Text/Text'
import { IconBold, IconCheck, IconCircleCheck } from '@tabler/icons-react'
import { SwIcon } from '../Icon/Icon'
import { IconCircleX } from '@tabler/icons-react'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Badge',
    component: SwBadge,
    tags: ['autodocs'],
    parameters: {
        controls: {
            include: ['size', 'variant', 'style', 'isQuiet', 'isDisabled', 'type']
        }
    }
} satisfies Meta<typeof SwBadge>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    render: () => <div className='flex gap-2'>
        <SwBadge>
            <SwIcon icon={IconCircleCheck}/>
            <SwText>Positive</SwText>
        </SwBadge>
        <SwBadge variant='negative'>
            <SwIcon icon={IconCircleX}/>
            <SwText>Negative</SwText>
        </SwBadge>
        <SwBadge variant='info'>
            <SwIcon icon={IconCircleX}/>
            <SwText>Info</SwText>
        </SwBadge>
        <SwBadge variant='neutral'>
            <SwIcon icon={IconCircleX}/>
            <SwText>Neutral</SwText>
        </SwBadge>
    </div>
}