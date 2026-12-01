import type { Meta, StoryObj } from '@storybook/react'

import { Metric } from './Metric'
import { useLayoutEffect } from 'react'
import { ThemeCtx, ThemeStore } from '@/stores/Theme'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Metrics/Count',
    component: Metric,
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
} satisfies Meta<typeof Metric>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    args: {
        value: 5,
        label: 'Count of Something'
    },
    render: (args: any) => {
        return <div className="w-52 h-52">
            <Metric {...args}/>
        </div>
    }
}