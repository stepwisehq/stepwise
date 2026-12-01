import type { Meta, StoryObj } from '@storybook/react'
import { SwRadioGroup, SwRadio } from './RadioGroup'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Input/RadioGroup',
    component: SwRadioGroup,
    tags: ['autodocs'],
} satisfies Meta<typeof SwRadioGroup>

export default meta
type Story = StoryObj<typeof meta>;

export const Default: Story = {
    render() {
        return (
            <SwRadioGroup>
                <SwRadio value="blue">Blue</SwRadio>
                <SwRadio value="red">Red</SwRadio>
            </SwRadioGroup>
        )
    }
}
export const States: Story = {
    render: () => <div className="grid gap-4">
        <SwRadioGroup label="Valid options" defaultValue="selected">
            <SwRadio value="selected">Selected option</SwRadio>
            <SwRadio value="unselected">Unselected option</SwRadio>
        </SwRadioGroup>
        <SwRadioGroup label="Invalid options" defaultValue="selected" isInvalid validationBehavior="aria" errorMessage="Choose an available option.">
            <SwRadio value="selected">Invalid selected option</SwRadio>
            <SwRadio value="unselected">Invalid unselected option</SwRadio>
        </SwRadioGroup>
        <SwRadioGroup label="Disabled options" defaultValue="selected" isDisabled>
            <SwRadio value="selected">Disabled selected option</SwRadio>
            <SwRadio value="unselected">Disabled unselected option</SwRadio>
        </SwRadioGroup>
    </div>,
}
