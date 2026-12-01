import type { Meta, StoryObj } from '@storybook/react'
import { Secrets } from './Secrets'
import { StoryRoot } from '@/stories/StoryRoot'
import { loadStoryClient } from '@/stories/StoryClient'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Secrets',
    component: Secrets,
    tags: ['autodocs'],
    loaders: [loadStoryClient],
    decorators: [
        StoryRoot()
    ]
} satisfies Meta<typeof Secrets>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}