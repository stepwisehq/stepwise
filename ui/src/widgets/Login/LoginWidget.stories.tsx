import type { Meta, StoryObj } from '@storybook/react'
import { LoginWidget } from '.'
import { useState } from 'react'
import { RootContext } from '@/contexts'
import { RootStore } from '@/stores/Root'
import { StepWise } from '@/client'


const rootStore = new RootStore(new StepWise('localhost'))

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/Login',
    component: LoginWidget,
    tags: ['autodocs'],
    decorators: [
        (Story) => (
      <RootContext.Provider value={rootStore}>
        <Story/>
      </RootContext.Provider>
        )
    ]
} satisfies Meta<typeof LoginWidget>

export default meta
type Story = StoryObj<typeof meta>;

export const Default: Story = {

}