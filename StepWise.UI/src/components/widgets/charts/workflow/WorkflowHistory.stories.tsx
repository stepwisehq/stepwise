import type { Meta, StoryObj } from '@storybook/react'

import { WorkflowHistory } from './WorkflowHistory'
import { useLayoutEffect } from 'react'
import { ThemeCtx, ThemeStore } from '@/stores/Theme'
import { EChart } from '@/components/EChart/EChart'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Charts/WorkflowHistory',
    component: WorkflowHistory,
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
} satisfies Meta<typeof WorkflowHistory>

export default meta
type Story = StoryObj<typeof meta>

export const Default : Story = {
    render: (args) => {
        return <WorkflowHistory {...args}/>
    }
}

export const PopulatedScatter: Story = {
    render: () => <EChart option={{
        tooltip: {trigger: 'item'},
        xAxis: {type: 'value', name: 'Hour'},
        yAxis: {type: 'value', name: 'Executions'},
        series: [{
            type: 'scatter',
            data: [[8, 2], [12, 5], [18, 3]],
            symbolSize: 24,
        }],
    }}/>,
}
