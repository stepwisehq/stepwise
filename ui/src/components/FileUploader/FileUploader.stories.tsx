import type { Meta, StoryObj } from '@storybook/react'

import { FileUploader } from './FileUploader'
import { UploadStore } from '@/stores/Upload'
import { StepWise } from '@/client'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/FileUploader',
    component: FileUploader,
    tags: ['autodocs'],
} satisfies Meta<typeof FileUploader>

export default meta
type Story = StoryObj<typeof meta>

export const Default : Story = {
    args: {
        uploader: new UploadStore(new StepWise('localhost'))
    },
    render: (args) => {
        return <FileUploader {...args}/>
    }
}