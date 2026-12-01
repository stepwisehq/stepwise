import type { Meta, StoryObj } from '@storybook/react'

import { WorkflowTimingContent } from './WorkflowTiming'
import { useLayoutEffect } from 'react'
import { ThemeCtx, ThemeStore } from '@/stores/Theme'
import { workflowReportFixture } from './reportFixture'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Charts/WorkflowTiming',
    component: WorkflowTimingContent,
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
} satisfies Meta<typeof WorkflowTimingContent>

export default meta
type Story = StoryObj<typeof meta>

export const Default = {
    render: (args: any) => <WorkflowTimingContent {...args} report={workflowReportFixture}/>
}
