import type { Meta, StoryObj } from '@storybook/react'
import { LegacyTextField } from './TextField'
import { useState } from 'react'
import { SearchField } from './SearchField'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Input/TextField',
    component: LegacyTextField,
    tags: ['autodocs'],
} satisfies Meta<typeof LegacyTextField>

export default meta
type Story = StoryObj<typeof meta>

export const Default = {
    render: () => {
        const [value, setValue] = useState('')

        return (
            <>
    <div style={{width: '300px'}}>
        <LegacyTextField label='Input' placeholder='Placeholder' onChange={setValue}/>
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
        placeholder: 'Password',
        type: 'password'
    }
}

export const Disabled: Story = {
    args: {
        label: 'Input',
        placeholder: 'Search',
        defaultValue: 'Disabled text',
        isDisabled: true,
    }
}

export const ReadOnly: Story = {
    args: {
        label: 'Input',
        placeholder: 'Search',
        defaultValue: 'Read-only text',
        isReadOnly: true,
    }
}

export const Search: Story = {
    render: () => (
    <SearchField/>
    )
}
