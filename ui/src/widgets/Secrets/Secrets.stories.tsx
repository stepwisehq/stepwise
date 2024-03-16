import type { Meta, StoryObj } from '@storybook/react'
import { Secrets } from './Secrets'
import { StoryRoot } from '@/stories/StoryRoot'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Secrets',
    component: Secrets,
    tags: ['autodocs'],
    decorators: [
        StoryRoot()
    ]
} satisfies Meta<typeof Secrets>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}