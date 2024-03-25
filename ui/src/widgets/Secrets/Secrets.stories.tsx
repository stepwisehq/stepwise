import type { Meta, StoryObj } from '@storybook/react'
import { KeyValues } from './Secrets'
import { StoryRoot } from '@/stories/StoryRoot'
import { KnownKeyValueType } from '@/client'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Secrets',
    component: KeyValues,
    tags: ['autodocs'],
    decorators: [
        StoryRoot()
    ]
} satisfies Meta<typeof KeyValues>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    args: {
        label: "Secrets",
        type: KnownKeyValueType.Secret
    },
    render: (args) => <div>
        <KeyValues label="Variables" type={KnownKeyValueType.Variable} />
        <KeyValues label="Secrets" type={KnownKeyValueType.Secret} />
    </div>
}