import type { Meta, StoryObj } from '@storybook/react'
import { SwRadioGroup, SwRadio } from './RadioGroup'
import { SwText } from '../Text/Text'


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