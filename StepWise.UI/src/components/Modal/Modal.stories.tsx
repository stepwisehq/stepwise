import type { Meta, StoryObj } from '@storybook/react'

import { SwButton } from '@/components/Button'
import { Dialog, DialogTrigger } from 'react-aria-components'
import { SwModal } from './Modal'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Modal',
    component: SwButton,
    tags: ['autodocs'],
    argTypes: {
        // backgroundColor: { control: 'color' },
    },
} satisfies Meta<typeof SwButton>

export default meta
type Story = StoryObj<typeof meta>

export const Deafult = {
    render: () => (
        <DialogTrigger>
        <SwButton>Sign up…</SwButton>
        <SwModal isDismissable>
            <Dialog>
            {({close}) =>
                <div>
                    <form style={{display: 'flex', flexDirection: 'column'}}>
                        <label htmlFor="first-name">First Name:</label>
                        <input id="first-name" />
                        <label htmlFor="last-name">Last Name:</label>
                        <input id="last-name" />
                        <SwButton
                            onPress={close}>
                            Submit
                        </SwButton>
                    </form>
                </div>}
            </Dialog>
        </SwModal>
    </DialogTrigger>
    ),
}

export const IsOpen = {
    render: () => (
        <DialogTrigger isOpen>
        <SwButton>Sign up…</SwButton>
        <SwModal isDismissable>
            <Dialog>
            {({close}) =>
                <div>
                    <form style={{display: 'flex', flexDirection: 'column'}}>
                        <label htmlFor="first-name">First Name:</label>
                        <input id="first-name" />
                        <label htmlFor="last-name">Last Name:</label>
                        <input id="last-name" />
                        <SwButton
                            onPress={close}>
                            Submit
                        </SwButton>
                    </form>
                </div>}
            </Dialog>
        </SwModal>
    </DialogTrigger>
    ),
}

