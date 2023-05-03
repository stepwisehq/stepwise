import type { Meta, StoryObj } from '@storybook/react'

import { ActionButton } from '@/components/ActionButton'
import { IconBold } from '@tabler/icons-react';
import { Text } from '../Text/Text';

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
  title: 'Components/ActionButton',
  component: ActionButton,
  tags: ['autodocs'],
  argTypes: {
    backgroundColor: { control: 'color' },
  },
} satisfies Meta<typeof ActionButton>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Sizes = {
  render: () => (
    <div>
      <ActionButton size='xs' label="XSmall" />
      <ActionButton size='sm' label="Small" />
      <ActionButton size='md' label="Medium" />
      <ActionButton size='lg' label="Large" />
    </div>
  ),
};

// More on writing stories with args: https://storybook.js.org/docs/7.0/react/writing-stories/args
export const Primary: Story = {
  args: {
    primary: true,
    label: 'Button',
  },
};

export const Secondary: Story = {
  args: {
    label: 'Button',
  },
};

export const Small: Story = {
  args: {
    size: 'sm',
    label: 'Button',
  },
};

export const ExtraSmall: Story = {
  args: {
    size: 'xs',
    label: 'Button',
  },
};

export const Label: Story = {
    render: () => {
        return (
        <ActionButton>
            Hello World
        </ActionButton>)
    }
}

export const Icon: Story = {
    render: () => {
        return (
        <ActionButton>
            <IconBold className="h-5 w-5 m-1" />
        </ActionButton>)
    }
}


export const IconPlusLabel: Story = {
    args: {
      isQuiet: false,
    },
    render: ({...args}) => {
        return (
        <ActionButton {...args}>
            <IconBold className="h-5 w-5 m-1" />
            <Text className='mr-3 only:ml-3'>Hello world</Text>
        </ActionButton>)
    }
}