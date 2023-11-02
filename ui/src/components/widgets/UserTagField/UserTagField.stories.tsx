import type { Meta, StoryObj } from '@storybook/react'

import { UserTagField } from './UserTagField'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/UserTagField',
    component: UserTagField,
    tags: ['autodocs'],
} satisfies Meta<typeof UserTagField >

export default meta
type Story = StoryObj<typeof meta>


export const Default: Story = {
    render: () => {
        return <UserTagField/>
    }
}