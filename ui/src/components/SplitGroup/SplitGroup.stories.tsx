import type { Meta, StoryObj } from '@storybook/react'

import { AriaButton } from '@/components/Button'
import { SplitGroup } from './SplitGroup'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/SplitGroup',
    component: AriaButton,
    tags: ['autodocs'],
} satisfies Meta<typeof AriaButton>

export default meta
type Story = StoryObj<typeof meta>

export const Default = {
    render: () => (
    <div style={{width: '300px'}}>
      <SplitGroup>
        <AriaButton>Left</AriaButton>
        <AriaButton>Right</AriaButton>
      </SplitGroup>
    </div>
    ),
}