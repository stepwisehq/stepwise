import type { Meta, StoryObj } from '@storybook/react'

import { Button } from '@/components/Button'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
  title: 'Components/Modal',
  component: Button,
  tags: ['autodocs'],
  argTypes: {
    backgroundColor: { control: 'color' },
  },
} satisfies Meta<typeof Button>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Sizes = {
  render: () => (
    <div>
      <Button size='xs' label="XSmall" />
      <Button size='sm' label="Small" />
      <Button size='md' label="Medium" />
      <Button size='lg' label="Large" />
    </div>
  ),
};
