import type { Meta, StoryObj } from '@storybook/react'
import { SwCheckbox } from './Checkbox'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Input/Checkbox',
    component: SwCheckbox,
    tags: ['autodocs'],
} satisfies Meta<typeof SwCheckbox>

export default meta
type Story = StoryObj<typeof meta>;

export const Default: Story = {
    render: () => <SwCheckbox>Select</SwCheckbox>
}