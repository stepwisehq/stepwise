import type { Meta, StoryObj } from '@storybook/react'
import { LoginWidget } from '.'
import { useState } from 'react'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
  title: 'Widgets/Login',
  component: LoginWidget,
  tags: ['autodocs'],
} satisfies Meta<typeof LoginWidget>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Default: Story = {

}