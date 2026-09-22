import type { Meta, StoryObj } from '@storybook/react'

import { WorkflowVarianceContent } from './WorkflowVariance'
import { UploadStore } from '@/stores/Upload'
import { ExecutionReportDto } from '@/client'
import { useEffect, useLayoutEffect, useState } from 'react'
import { ThemeCtx, ThemeStore } from '@/stores/Theme'
import { StoryClient, loadStoryClient } from '@/stories/StoryClient'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Charts/WorkflowVariance',
    component: WorkflowVarianceContent,
    tags: ['autodocs'],
    loaders: [loadStoryClient],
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
} satisfies Meta<typeof WorkflowVarianceContent>

export default meta
type Story = StoryObj<typeof meta>

export const Default = {
    render: (args: any) => {
        const client = StoryClient

        const [data, setData] = useState<Nullable<ExecutionReportDto[]>>(null)

        useEffect(() => {
            (async () => {
                const data = await client.workflowHistoryGet(client.xSwOrgId, '9d984484-b837-4f25-bc77-3d360520dce6')
                setData(data)
            })()
        },[])

        return <WorkflowVarianceContent {...args} report={data}/>
    }
}