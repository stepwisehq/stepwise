import type { Meta, StoryObj } from '@storybook/react'
import { Switch } from './Switch'
import { SwText } from '../Text/Text'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Input/Switch',
    component: Switch,
    tags: ['autodocs'],
} satisfies Meta<typeof Switch>

export default meta
type Story = StoryObj<typeof meta>;

export const Default: Story = {
    args: {
        children: 'Switch'
    }
}

export const Disabled: Story = {
    args: {
        isDisabled: true,
        children: <SwText>Disabled Switch</SwText>
    }
}