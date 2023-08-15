import type { Meta, StoryObj } from '@storybook/react'

import { Button } from './Button'
import { Icon } from '../Icon'
import { Text } from '../Text/Text'
import { IconBold } from '@tabler/icons-react'
import { ButtonProps } from './Props'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Button',
    component: Button,
    tags: ['autodocs'],
    parameters: {
        controls: {
            include: ['size', 'variant', 'isQuiet', 'isDisabled', 'type']
        }
    }
} satisfies Meta<typeof Button>

export default meta
type Story = StoryObj<typeof meta>;

export const Sizes: Story = {
    render: ({...args}) => (
        <div>
            <Button {...args} size='xs'>XSmall</Button>
            <Button {...args} size='sm'>Small</Button>
            <Button {...args} size='md'>Medium</Button>
            <Button {...args} size='lg'>Large</Button>
        </div>
    ),
}


const AligmentSheet = (args: ButtonProps) => (
    <div className="flex gap-2">
        <div className="flex flex-col gap-1">
            <Button {...args} >Label</Button>
            <Button {...args} >
                <Icon icon={IconBold} />
                <Text>Icon + Label</Text>
            </Button>
            <Button {...args} >
                <Text>Label + Icon</Text>
                <Icon icon={IconBold} />
            </Button>
            <Button {...args} >
                <Icon icon={IconBold} />
            </Button>
        </div>
        <div className="flex gap-1">
            <Button {...args} >Label</Button>
            <Button {...args} >
                <Icon icon={IconBold} />
                <Text>Icon + Label</Text>
            </Button>
            <Button {...args} >
                <Text>Label + Icon</Text>
                <Icon icon={IconBold} />
            </Button>
            <Button {...args} >
                <Icon icon={IconBold} />
            </Button>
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
}

export const Secondary: Story = {
    args: {
        children: <>
            <Icon icon={IconBold} />
            <Text>Hello world</Text>
        </>
    },
}

export const TextOnly: Story = {
    render: () => (
        <Button>
                Hello World
        </Button>
    )
}

export const IconOnly: Story = {
    render: () => (
        <Button>
            <Icon icon={IconBold} />
        </Button>
    )
}

export const IconPlusLabel: Story = {
    args: {
        isQuiet: false,
    },
    render: ({...args}) => {
        return (
            <Button {...args}>
                <Icon icon={IconBold} />
                <Text>Hello world</Text>
            </Button>)
    }
}

export const IconAfterLabel: Story = {
    args: {
        isQuiet: false,
    },
    render: ({...args}) => {
        return (
            <Button {...args}>
                <Text>Hello world</Text>
                <Icon icon={IconBold} />
            </Button>)
    }
}