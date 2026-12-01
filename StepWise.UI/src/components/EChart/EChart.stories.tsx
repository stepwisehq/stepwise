import type { Meta, StoryObj } from '@storybook/react'

import { EChart } from './EChart'
import { useLayoutEffect } from 'react'
import { ThemeCtx, ThemeStore } from '@/stores/Theme'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/EChart',
    component: EChart,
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
        (Story) => {
            useLayoutEffect(() => {
                const style = document.body.style
                style.overflow = 'hidden'
                style.height = '100vh'
                style.width = '100vw'
            }, [])

            return <div className="h-screen w-screen overflow-hidden"><Story/></div>}
    ]
} satisfies Meta<typeof EChart>

export default meta
type Story = StoryObj<typeof meta>

export const Default = {
    args: {
        option: {
            xAxis: {type: 'category', data: ['Mon', 'Tue', 'Wed', 'Thu', 'Fri']},
            yAxis: {type: 'value'},
            series: [{type: 'line', data: [12, 20, 15, 28, 24]}],
        },
    },
    render: (args: any) => {
        return <EChart {...args}/>
    }
}
