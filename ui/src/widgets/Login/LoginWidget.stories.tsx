import type { Meta, StoryObj } from '@storybook/react'
import { LoginWidget } from '.'
import { RootContext } from '@/contexts'
import { RootStore } from '@/stores/Root'
import { StepWise } from '@/client'
import { createMemoryRouter } from 'react-router-dom'


const rootStore = new RootStore(new StepWise('localhost', 0), createMemoryRouter([]))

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
type Story = StoryObj<typeof meta>

export const Default: Story = {

}