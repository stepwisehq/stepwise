import type { Meta, StoryObj } from '@storybook/react'

import { CodeMirror } from './CodeMirror'
import { UploadStore } from '@/stores/Upload'
import { StepWise } from '@/client'
import { useLayoutEffect } from 'react'
import { ThemeCtx, ThemeStore } from '@/stores/Theme'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/CodeMirror',
    component: CodeMirror,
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
} satisfies Meta<typeof CodeMirror>

export default meta
type Story = StoryObj<typeof meta>

export const Default : Story = {
    render: (args) => {
        return <CodeMirror doc={`{"foo":"bar"}`} {...args}/>
    }
}