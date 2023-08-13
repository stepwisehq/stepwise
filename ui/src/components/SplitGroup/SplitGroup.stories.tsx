import type { Meta, StoryObj } from '@storybook/react'

import { Button } from '@/components/Button'
import { SplitGroup } from './SplitGroup'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/SplitGroup',
    component: Button,
    tags: ['autodocs'],
    argTypes: {
        backgroundColor: { control: 'color' },
    },
} satisfies Meta<typeof Button>

export default meta
type Story = StoryObj<typeof meta>

export const Default = {
    render: () => (
    <div style={{width: '300px'}}>
      <SplitGroup>
        <Button>Left</Button>
        <Button>Right</Button>
      </SplitGroup>
    </div>
    ),
}