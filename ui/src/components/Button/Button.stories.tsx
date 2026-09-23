import type { Meta, StoryObj } from '@storybook/react'

import { SwButton } from './Button'
import { Icon } from '../Icon'
import { SwText } from '../Text/Text'
import { IconArrowRight, IconBold, IconCheck, IconPlus } from '@tabler/icons-react'
import { SwButtonProps } from './Props'
import { expect, fn, userEvent, within } from 'storybook/test'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Button',
    component: SwButton,
    tags: ['autodocs'],
    parameters: {
        controls: {
            include: ['size', 'variant', 'appearance', 'isQuiet', 'isDisabled', 'type']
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

const AlignmentSheet = (args: SwButtonProps) => (
    <div className="flex flex-col items-start gap-2">
        <SwButton {...args}>Hello world</SwButton>
        <SwButton {...args}>
            <Icon icon={IconBold} />
            <SwText>Hello world</SwText>
        </SwButton>
        <SwButton {...args}>
            <Icon icon={IconCheck} />
            <SwText>Apply changes</SwText>
        </SwButton>
        <SwButton {...args}>
            <Icon icon={IconPlus} />
            <SwText>Add item</SwText>
        </SwButton>
        <SwButton {...args}>
            <Icon icon={IconPlus} />Create Step
        </SwButton>
        <SwButton {...args}>
            <SwText>Continue</SwText>
            <Icon icon={IconArrowRight} />
        </SwButton>
        <SwButton {...args} aria-label="Bold">
            <Icon icon={IconBold} />
        </SwButton>
    </div>
)

export const Alignment: Story = {
    parameters: {
        controls: {exclude: ['size']},
    },
    render: args => (
        <div className="flex max-h-dvh flex-wrap gap-6 overflow-auto p-1 text-content">
            {(['xs', 'sm', 'md', 'lg'] as const).map(size => (
                <section key={size} className="flex flex-col gap-4">
                    <h2 className="text-sm font-medium">{size}</h2>
                    <AlignmentSheet {...args} size={size} />
                    <AlignmentSheet {...args} size={size} variant="primary" />
                    <AlignmentSheet {...args} size={size} variant="primary" isDisabled />
                </section>
            ))}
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
        <SwButton aria-label="Bold">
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

export const RenderPropComposition: Story = {
    args: {
        onPress: fn(),
    },
    render: args => (
        <SwButton
            {...args}
            ref={element => element?.setAttribute('data-forwarded-ref', 'true')}
            className={({isPressed}) => isPressed ? 'pressed-callback' : 'class-callback'}
            style={{opacity: 0.95}}
        >
            {({isPressed}) => <SwText>{isPressed ? 'Pressed' : 'Ready'}</SwText>}
        </SwButton>
    ),
    play: async ({args, canvasElement}) => {
        const canvas = within(canvasElement)
        const button = canvas.getByRole('button', {name: 'Ready'})

        await expect(button).toHaveClass('class-callback')
        await expect(button).toHaveStyle({opacity: '0.95'})
        await expect(button).toHaveAttribute('data-forwarded-ref', 'true')

        button.focus()
        await userEvent.keyboard('{Enter}')
        await expect(args.onPress).toHaveBeenCalledTimes(1)
    },
}
