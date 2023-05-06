import type { Meta, StoryObj } from '@storybook/react'

import { ActionButton } from '@/components/ActionButton'
import { Icon } from '@/components/Icon'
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

export const Sizes: Story = {
    render: ({...args}) => (
        <div>
            <ActionButton {...args} size='xs'>XSmall</ActionButton>
            <ActionButton {...args} size='sm'>Small</ActionButton>
            <ActionButton {...args} size='md'>Medium</ActionButton>
            <ActionButton {...args} size='lg'>Large</ActionButton>
        </div>
    ),
};

export const Alignment: Story = {
    render: ({...args}) => (
        <div className="flex gap-2">
            <div className="flex flex-col gap-1">
                <ActionButton {...args} >Label</ActionButton>
                <ActionButton {...args} >
                    <Icon icon={IconBold} />
                    <Text>Icon + Label</Text>
                </ActionButton>
                <ActionButton {...args} >
                    <Text>Label + Icon</Text>
                    <Icon icon={IconBold} />
                </ActionButton>
                <ActionButton {...args} >
                    <Icon icon={IconBold} />
                </ActionButton>
            </div>
        <div>
            <div className="flex gap-1">
                <ActionButton {...args} >Label</ActionButton>
                <ActionButton {...args} >
                    <Icon icon={IconBold} />
                    <Text>Icon + Label</Text>
                </ActionButton>
                <ActionButton {...args} >
                    <Text>Label + Icon</Text>
                    <Icon icon={IconBold} />
                </ActionButton>
                <ActionButton {...args} >
                    <Icon icon={IconBold} />
                </ActionButton>
            </div>
        </div>
        </div>
    ),
};

// More on writing stories with args: https://storybook.js.org/docs/7.0/react/writing-stories/args
export const Primary: Story = {
    args: {
        primary: true,
        label: 'Button',
        children: <>
            <Icon icon={IconBold} />
            <Text>Hello world</Text>
        </>
    },
};

export const Secondary: Story = {
    args: {
        label: 'Button',
        children: <>
            <Icon icon={IconBold} />
            <Text>Hello world</Text>
        </>
    },
};

export const TextOnly: Story = {
    render: () => (
        <ActionButton>
                Hello World
        </ActionButton>
    )
}

export const IconOnly: Story = {
    render: () => (
        <ActionButton>
            <Icon icon={IconBold} />
        </ActionButton>
    )
}

export const IconPlusLabel: Story = {
    args: {
        isQuiet: false,
    },
    render: ({...args}) => {
        return (
            <ActionButton {...args}>
                <Icon icon={IconBold} />
                <Text>Hello world</Text>
            </ActionButton>)
    }
}

export const IconAfterLabel: Story = {
    args: {
        isQuiet: false,
    },
    render: ({...args}) => {
        return (
            <ActionButton {...args}>
                <Text>Hello world</Text>
                <Icon icon={IconBold} />
            </ActionButton>)
    }
}