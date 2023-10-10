import type { Meta, StoryObj } from '@storybook/react'

import { SwButton } from './Button'
import { Icon } from '../Icon'
import { SwText } from '../Text/Text'
import { IconBold } from '@tabler/icons-react'
import { SwButtonProps } from './Props'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Button',
    component: SwButton,
    tags: ['autodocs'],
    parameters: {
        controls: {
            include: ['size', 'variant', 'style', 'isQuiet', 'isDisabled', 'type']
        }
    }
} satisfies Meta<typeof SwButton>

export default meta
type Story = StoryObj<typeof meta>

export const Sizes: Story = {
    render: ({...args}) => (
        <div>
            <SwButton {...args} size='xs'>XSmall</SwButton>
            <SwButton {...args} size='sm'>Small</SwButton>
            <SwButton {...args} size='md'>Medium</SwButton>
            <SwButton {...args} size='lg'>Large</SwButton>
        </div>
    ),
}


const AligmentSheet = (args: SwButtonProps) => (
    <div className="flex gap-2">
        <div className="flex flex-col gap-1">
            <SwButton {...args} >Label</SwButton>
            <SwButton {...args} >
                <Icon icon={IconBold} />
                <SwText>Icon + Label</SwText>
            </SwButton>
            <SwButton {...args} >
                <SwText>Label + Icon</SwText>
                <Icon icon={IconBold} />
            </SwButton>
            <SwButton {...args} >
                <Icon icon={IconBold} />
            </SwButton>
        </div>
        <div className="flex gap-1">
            <SwButton {...args} >Label</SwButton>
            <SwButton {...args} >
                <Icon icon={IconBold} />
                <SwText>Icon + Label</SwText>
            </SwButton>
            <SwButton {...args} >
                <SwText>Label + Icon</SwText>
                <Icon icon={IconBold} />
            </SwButton>
            <SwButton {...args} >
                <Icon icon={IconBold} />
            </SwButton>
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
}

export const Advanced: Story = {
    parameters: { controls: { expanded: true, exclude: ['children'], include: /./}},
    args: {
        children: <>
            <Icon icon={IconBold} />
            <SwText>Hello world</SwText>
        </>
    }
}

// More on writing stories with args: https://storybook.js.org/docs/7.0/react/writing-stories/args
export const Primary: Story = {
    args: {
        variant: 'primary',
        children: <>
            <Icon icon={IconBold} />
            <SwText>Hello world</SwText>
        </>
    },
}

export const Secondary: Story = {
    args: {
        children: <>
            <Icon icon={IconBold} />
            <SwText>Hello world</SwText>
        </>
    },
}

export const TextOnly: Story = {
    render: () => (
        <SwButton>
                Hello World
        </SwButton>
    )
}

export const IconOnly: Story = {
    render: () => (
        <SwButton>
            <Icon icon={IconBold} />
        </SwButton>
    )
}

export const IconPlusLabel: Story = {
    args: {
        isQuiet: false,
    },
    render: ({...args}) => {
        return (
            <SwButton {...args}>
                <Icon icon={IconBold} />
                <SwText>Hello world</SwText>
            </SwButton>)
    }
}

export const IconAfterLabel: Story = {
    args: {
        isQuiet: false,
    },
    render: ({...args}) => {
        return (
            <SwButton {...args}>
                <SwText>Hello world</SwText>
                <Icon icon={IconBold} />
            </SwButton>)
    }
}