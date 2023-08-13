import type { Meta, StoryObj } from '@storybook/react'
import { RadioGroup, Radio } from './RadioGroup'
import { Text } from '../Text/Text'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Input/RadioGroup',
    component: RadioGroup,
    tags: ['autodocs'],
} satisfies Meta<typeof RadioGroup>

export default meta
type Story = StoryObj<typeof meta>;

export const Default: Story = {
    render() {
        return (
            <RadioGroup>
                <Radio value="blue">Blue</Radio>
                <Radio value="red">Red</Radio>
            </RadioGroup>
        )
    }
}