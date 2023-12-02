import type { Meta, StoryObj } from '@storybook/react'

import { CountGroup } from './CountGroup'
import { useLayoutEffect } from 'react'
import { ThemeCtx, ThemeStore } from '@/stores/Theme'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Metrics/CountGroup',
    component: CountGroup,
    tags: ['autodocs'],
    parameters: {
        layout: 'fullscreen'
    },
    decorators: [
        (Story) => (
            <ThemeCtx.Provider value={new ThemeStore}>
                <Story/>
            </ThemeCtx.Provider>
        ),
    ]
} satisfies Meta<typeof CountGroup>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    args: {
        label: 'Completed Executions',
        counts: [
            {
                value: 5,
                label: "Succeeded",
                color: 'green'
            },
            {
                value: 3,
                label: "Failed",
                color: 'red'
            }
        ]
    },
    render: (args: any) => {
        return <div className="w-52 min-h-52">
            <CountGroup {...args}/>
        </div>
    }
}