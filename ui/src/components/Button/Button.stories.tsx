import type { Meta, StoryObj } from '@storybook/react'

import { Button } from '@/components/Button'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Button',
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
            <Button size='xs'>XSmall</Button>
            <Button size='sm'>Small</Button>
            <Button size='md'>Medium</Button>
            <Button size='lg'>Large</Button>
        </div>
    ),
}

// More on writing stories with args: https://storybook.js.org/docs/7.0/react/writing-stories/args
export const Primary: Story = {
    args: {
        primary: true,
        children: 'Button'
    },
};

export const Secondary: Story = {
    args: {
        children: 'Button'
    },
};

export const Small: Story = {
    args: {
        size: 'sm',
        children: 'Button'
    },
};

export const ExtraSmall: Story = {
    args: {
        size: 'xs',
        children: 'Button'
    },
};
