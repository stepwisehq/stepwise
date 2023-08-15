import type { Meta, StoryObj } from '@storybook/react'
import { TextField } from '../Input/TextField'
import { FormEvent, useState } from 'react'
import { AriaButton } from '../Button'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Form',
    component: TextField,
    tags: ['autodocs'],
} satisfies Meta<typeof TextField>

export default meta
type Story = StoryObj<typeof meta>;

export const Default = {


    render: () => {
        const [value, setValue] = useState('')

        return (
            <>
    <div style={{width: '300px'}}>
        <TextField label='Input' placeholder='Placeholder' onChange={setValue}/>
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
      <TextField name='Foo' label='Input' />
      <TextField name='Foo' label='Input' />
      <AriaButton type='submit'>Submit</AriaButton>
    </form>
    )
}

