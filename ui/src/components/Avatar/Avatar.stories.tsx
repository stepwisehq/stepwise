import type { Meta, StoryObj } from '@storybook/react'

import { Avatar } from './Avatar'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Avatar',
    component: Avatar,
    tags: ['autodocs'],
    argTypes: {
        backgroundColor: { control: 'color' },
    },
} satisfies Meta<typeof Avatar>

export default meta
type Story = StoryObj<typeof meta>;

export const Default = {
    render: () => <Avatar/>
}