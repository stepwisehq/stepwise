import type { Meta, StoryObj } from '@storybook/react'
import { SwTextField } from '../TextField/TextField'
import { useState } from 'react'
import { SwButton } from '../Button'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Form',
    component: SwTextField,
    tags: ['autodocs'],
} satisfies Meta<typeof SwTextField>

export default meta
type Story = StoryObj<typeof meta>;

export const Default = {


    render: () => {
        const [value, setValue] = useState('')

        return (
            <>
    <div style={{width: '300px'}}>
        <SwTextField label='Input' placeholder='Placeholder' onChange={setValue}/>
    </div>
    <div>
      Value is: [{value}]
    </div>
            </>
        )},
}

export const Disabled = {
    render: () => (
    <form onSubmit={(e) => {
        let data = new FormData(e.target as any)
        console.log(Object.fromEntries(data.entries()))
        e.preventDefault()
    }}>
      <SwTextField name='first' label='First input' />
      <SwTextField name='second' label='Second input' />
      <SwButton type='submit'>Submit</SwButton>
    </form>
    )
}
