import type { Meta, StoryObj } from '@storybook/react'
import { useArgs } from '@storybook/client-api'

import { SwToggleButton as ToggleButton } from './ToggleButton'
import { IconBold } from '@tabler/icons-react'
import { SwText } from '../Text/Text'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/AriaToggleButton',
    component: ToggleButton,
    tags: ['autodocs'],
} satisfies Meta<typeof ToggleButton>

export default meta
type Story = StoryObj<typeof meta>

export const Sizes = {
    render: () => (
    <div className="flex gap-x-2 items-center">
      <ToggleButton size='xs'>XSmall</ToggleButton>
      <ToggleButton size='sm'>Small</ToggleButton>
      <ToggleButton size='md'>Medium</ToggleButton>
      <ToggleButton size='lg'>Large</ToggleButton>
    </div>
    ),
}

export const Default: Story = {
    args: {
        isSelected: false,
        isQuiet: false
    },
    render: (args) => (
    <ToggleButton {...args}>
          <IconBold className="h-5 w-5 m-1" />
    </ToggleButton>
    )
}


export const Label: Story = {
    render: () => {
        return (
          <ToggleButton>
              Hello World
          </ToggleButton>
        )
    }
}

export const Icon: Story = {
    render: () => (
      <ToggleButton>
            <IconBold size={20} className="m-1" />
      </ToggleButton>
    )
}


export const IconPlusLabel: Story = {
    args: {
        isSelected: false,
    },
    render: (args) => {
        const [_, updateArgs] = useArgs()
        return (<ToggleButton isSelected={args.isSelected} onChange={(state) => updateArgs({isSelected: !!state})}>
            <IconBold size={20} className="m-1" />
            <SwText className='mr-3 only:ml-3'>Hello world</SwText>
        </ToggleButton>)
    }
}