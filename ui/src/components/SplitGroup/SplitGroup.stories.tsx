import type { Meta, StoryObj } from '@storybook/react'

import { SwButton } from '@/components/Button'
import { SplitGroup } from './SplitGroup'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/SplitGroup',
    component: SwButton,
    tags: ['autodocs'],
} satisfies Meta<typeof SwButton>

export default meta
type Story = StoryObj<typeof meta>

export const Default = {
    render: () => (
    <div style={{width: '300px'}}>
      <SplitGroup>
        <SwButton>Left</SwButton>
        <SwButton>Right</SwButton>
      </SplitGroup>
    </div>
    ),
}