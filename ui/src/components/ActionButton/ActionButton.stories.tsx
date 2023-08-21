import type { Meta, StoryObj } from '@storybook/react'

import { SwActionButton } from '@/components/ActionButton'
import { Icon } from '@/components/Icon'
import { IconBold } from '@tabler/icons-react'
import { SwText } from '../Text/Text'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/ActionButton',
    component: SwActionButton,
    tags: ['autodocs'],
    argTypes: {
        backgroundColor: { control: 'color' },
    },
} satisfies Meta<typeof SwActionButton>

export default meta
type Story = StoryObj<typeof meta>;

export const Sizes: Story = {
    render: ({...args}) => (
        <div>
            <SwActionButton {...args} size='xs'>XSmall</SwActionButton>
            <SwActionButton {...args} size='sm'>Small</SwActionButton>
            <SwActionButton {...args} size='md'>Medium</SwActionButton>
            <SwActionButton {...args} size='lg'>Large</SwActionButton>
        </div>
    ),
}

export const Alignment: Story = {
    render: ({...args}) => (
        <div className="flex gap-2">
            <div className="flex flex-col gap-1">
                <SwActionButton {...args} >Label</SwActionButton>
                <SwActionButton {...args} >
                    <Icon icon={IconBold} />
                    <SwText>Icon + Label</SwText>
                </SwActionButton>
                <SwActionButton {...args} >
                    <SwText>Label + Icon</SwText>
                    <Icon icon={IconBold} />
                </SwActionButton>
                <SwActionButton {...args} >
                    <Icon icon={IconBold} />
                </SwActionButton>
            </div>
        <div>
            <div className="flex gap-1">
                <SwActionButton {...args} >Label</SwActionButton>
                <SwActionButton {...args} >
                    <Icon icon={IconBold} />
                    <SwText>Icon + Label</SwText>
                </SwActionButton>
                <SwActionButton {...args} >
                    <SwText>Label + Icon</SwText>
                    <Icon icon={IconBold} />
                </SwActionButton>
                <SwActionButton {...args} >
                    <Icon icon={IconBold} />
                </SwActionButton>
            </div>
        </div>
        </div>
    ),
}

// More on writing stories with args: https://storybook.js.org/docs/7.0/react/writing-stories/args
export const Primary: Story = {
    args: {
        primary: true,
        label: 'Button',
        children: <>
            <Icon icon={IconBold} />
            <SwText>Hello world</SwText>
        </>
    },
}

export const Secondary: Story = {
    args: {
        label: 'Button',
        children: <>
            <Icon icon={IconBold} />
            <SwText>Hello world</SwText>
        </>
    },
}

export const TextOnly: Story = {
    render: () => (
        <SwActionButton>
                Hello World
        </SwActionButton>
    )
}

export const IconOnly: Story = {
    render: () => (
        <SwActionButton>
            <Icon icon={IconBold} />
        </SwActionButton>
    )
}

export const IconPlusLabel: Story = {
    args: {
        isQuiet: false,
    },
    render: ({...args}) => {
        return (
            <SwActionButton {...args}>
                <Icon icon={IconBold} />
                <SwText>Hello world</SwText>
            </SwActionButton>)
    }
}

export const IconAfterLabel: Story = {
    args: {
        isQuiet: false,
    },
    render: ({...args}) => {
        return (
            <SwActionButton {...args}>
                <SwText>Hello world</SwText>
                <Icon icon={IconBold} />
            </SwActionButton>)
    }
}