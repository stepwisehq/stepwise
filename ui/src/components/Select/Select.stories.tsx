import type { Meta, StoryObj } from '@storybook/react'
import { Select, Item } from './Select'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Input/Select',
    component: Select,
    tags: ['autodocs'],
} satisfies Meta<typeof Select>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    render: () =>
    <Select label="Ice cream flavor">
        <Item>Chocolate</Item>
        <Item>Mint</Item>
        <Item>Strawberry</Item>
        <Item>Vanilla</Item>
    </Select>
}