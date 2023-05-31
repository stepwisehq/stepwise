import type { Meta, StoryObj } from '@storybook/react'

import { AriaButton } from './AriaButton'
import { Icon } from '../Icon';
import { Text } from '../Text/Text';
import { IconBold } from '@tabler/icons-react';
import { ButtonProps } from './Props';

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/AriaButton',
    component: AriaButton,
    tags: ['autodocs'],
    parameters: {
        controls: {
            include: ['size', 'variant', 'isQuiet', 'isDisabled', 'type']
        }
    }
} satisfies Meta<typeof AriaButton>;

export default meta;
type Story = StoryObj<typeof meta>;

export const Sizes: Story = {
    render: ({...args}) => (
        <div>
            <AriaButton {...args} size='xs'>XSmall</AriaButton>
            <AriaButton {...args} size='sm'>Small</AriaButton>
            <AriaButton {...args} size='md'>Medium</AriaButton>
            <AriaButton {...args} size='lg'>Large</AriaButton>
        </div>
    ),
};


const AligmentSheet = (args: ButtonProps) => (
    <div className="flex gap-2">
        <div className="flex flex-col gap-1">
            <AriaButton {...args} >Label</AriaButton>
            <AriaButton {...args} >
                <Icon icon={IconBold} />
                <Text>Icon + Label</Text>
            </AriaButton>
            <AriaButton {...args} >
                <Text>Label + Icon</Text>
                <Icon icon={IconBold} />
            </AriaButton>
            <AriaButton {...args} >
                <Icon icon={IconBold} />
            </AriaButton>
        </div>
        <div className="flex gap-1">
            <AriaButton {...args} >Label</AriaButton>
            <AriaButton {...args} >
                <Icon icon={IconBold} />
                <Text>Icon + Label</Text>
            </AriaButton>
            <AriaButton {...args} >
                <Text>Label + Icon</Text>
                <Icon icon={IconBold} />
            </AriaButton>
            <AriaButton {...args} >
                <Icon icon={IconBold} />
            </AriaButton>
        </div>
    </div>
)

export const Alignment: Story = {
    render: ({...args}) => (
        <div className="flex flex-col gap-3">
            <AligmentSheet {...args} />
            <AligmentSheet {...args} variant="primary" />
            <AligmentSheet {...args} variant="primary" isDisabled />
        </div>
    ),
};

export const Advanced: Story = {
    parameters: { controls: { expanded: true, exclude: ['children'], include: /./}},
    args: {
        children: <>
            <Icon icon={IconBold} />
            <Text>Hello world</Text>
        </>
    }
}

// More on writing stories with args: https://storybook.js.org/docs/7.0/react/writing-stories/args
export const Primary: Story = {
    args: {
        variant: 'primary',
        children: <>
            <Icon icon={IconBold} />
            <Text>Hello world</Text>
        </>
    },
};

export const Secondary: Story = {
    args: {
        children: <>
            <Icon icon={IconBold} />
            <Text>Hello world</Text>
        </>
    },
};

export const TextOnly: Story = {
    render: () => (
        <AriaButton>
                Hello World
        </AriaButton>
    )
}

export const IconOnly: Story = {
    render: () => (
        <AriaButton>
            <Icon icon={IconBold} />
        </AriaButton>
    )
}

export const IconPlusLabel: Story = {
    args: {
        isQuiet: false,
    },
    render: ({...args}) => {
        return (
            <AriaButton {...args}>
                <Icon icon={IconBold} />
                <Text>Hello world</Text>
            </AriaButton>)
    }
}

export const IconAfterLabel: Story = {
    args: {
        isQuiet: false,
    },
    render: ({...args}) => {
        return (
            <AriaButton {...args}>
                <Text>Hello world</Text>
                <Icon icon={IconBold} />
            </AriaButton>)
    }
}