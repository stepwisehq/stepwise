import type { Meta, StoryObj } from '@storybook/react'
import { fn } from 'storybook/test'
import { LoginWidget } from '.'
import { StoryRoot } from '@/stories/StoryRoot'
import { loadStoryClient } from '@/stories/StoryClient'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Login',
    component: LoginWidget,
    tags: ['autodocs'],
    args: { onLogin: fn() },
    loaders: [loadStoryClient],
    decorators: [
        StoryRoot()
    ]
} satisfies Meta<typeof LoginWidget>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}