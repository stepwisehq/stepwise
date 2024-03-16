import type { Meta, StoryObj } from '@storybook/react'
import { SwTextField } from './TextField'
import { useState } from 'react'
import { IconSearch } from '@tabler/icons-react'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Input/AriaTextField',
    component: SwTextField,
    tags: ['autodocs'],
} satisfies Meta<typeof SwTextField>

export default meta
type Story = StoryObj<typeof meta>

export const Default = {
    render: () => {
        const [value, setValue] = useState('')

        return (
            <>
    <div style={{width: '300px'}}>
        <SwTextField label='Input' description='This is an input.' onChange={setValue}/>
    </div>
    <div>
      Value is: [{value}]
    </div>
            </>
        )},
}

export const Password: Story = {
    args: {
        label: 'Password',
        defaultValue: 'Password',
        type: 'password',
        description: 'This is a password input.'
    }
}

export const Disabled: Story = {
    args: {
        label: 'Disabled Input',
        defaultValue: 'Disabled text',
        description: 'This is a disabled input.',
        isDisabled: true,
    }
}

export const ReadOnly: Story = {
    args: {
        label: 'Read-only Input',
        // placeholder: 'Search',
        defaultValue: 'Read-only text',
        description: 'This is a read-only input.',
        isReadOnly: true,
    }
}

export const WithIcon: Story = {
    args: {
        label: 'Read-only Input',
        // placeholder: 'Search',
        placeholder: 'Search',
        description: 'This is an input with icon.',
        icon: IconSearch
    }
}

export const TextArea: Story = {
    args: {
        label: 'Read-only Input',
        placeholder: 'Search',
        description: 'This is a text area.',
        fieldType: 'textarea'
    }
}