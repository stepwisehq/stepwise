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
export const States: Story = {
    render: () => <div className="grid gap-3">
        <SwCheckbox>Unchecked</SwCheckbox>
        <SwCheckbox defaultSelected>Checked</SwCheckbox>
        <SwCheckbox isInvalid validationBehavior="aria">Invalid unchecked</SwCheckbox>
        <SwCheckbox defaultSelected isInvalid validationBehavior="aria">Invalid checked</SwCheckbox>
        <SwCheckbox isIndeterminate>Partially selected</SwCheckbox>
        <SwCheckbox isDisabled>Disabled unchecked</SwCheckbox>
        <SwCheckbox isDisabled defaultSelected>Disabled checked</SwCheckbox>
    </div>,
}
