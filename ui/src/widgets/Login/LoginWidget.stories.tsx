import type { Meta, StoryObj } from '@storybook/react'
import { LoginWidget } from '.'
import { StoryRoot } from '@/stories/StoryRoot'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Login',
    component: LoginWidget,
    tags: ['autodocs'],
    decorators: [
        StoryRoot()
    ]
} satisfies Meta<typeof LoginWidget>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {}