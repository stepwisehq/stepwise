import type { Meta, StoryObj } from '@storybook/react'
import { Select, SwSelectItem } from './Select'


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
        <SwSelectItem>Chocolate</SwSelectItem>
        <SwSelectItem>Mint</SwSelectItem>
        <SwSelectItem>Strawberry</SwSelectItem>
        <SwSelectItem>Vanilla</SwSelectItem>
    </Select>
}