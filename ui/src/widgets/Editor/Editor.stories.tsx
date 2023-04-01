import type { Meta, StoryObj } from '@storybook/react'
import { Editor } from '.'
import { useLayoutEffect, useState } from 'react'
import { RootContext } from '@/contexts';
import { RootStore } from '@/stores/Root';
import { StepWise } from '@/client';


const rootStore = new RootStore(new StepWise('localhost'))

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
  title: 'Widgets/Editor',
  component: Editor,
  tags: ['autodocs'],
  parameters: {
    layout: 'fullscreen'
  },
  decorators: [
    (Story) => (
      <RootContext.Provider value={rootStore}>
        <Story/>
      </RootContext.Provider>
    ),
    (Story) => {

        useLayoutEffect(() => {
            const style = document.body.style
            style.overflow = 'hidden'
            style.height = '100vh'
            style.width = '100vw'
        }, [])

        return <div className="h-screen w-screen overflow-hidden"><Story/></div>
    }
  ]
} satisfies Meta<typeof Editor>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {
    args: {
        doc: {id:0, version: 0, content: '<b>Foo</b>'}
    },

    decorators: [
        (Story) => (
        <div style={{height: '100vh', minHeight: '100px', overflow: 'hidden'}} >
            <Story/>
        </div>)
    ],
}