import type { Meta, StoryObj } from '@storybook/react'

import { Button } from '@/components/Button'
import { Dialog, DialogTrigger } from 'react-aria-components'
import { AriaButton } from '../AriaButton/AriaButton'
import { Modal } from './Modal'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Modal',
    component: Button,
    tags: ['autodocs'],
    argTypes: {
        backgroundColor: { control: 'color' },
    },
} satisfies Meta<typeof Button>

export default meta;
type Story = StoryObj<typeof meta>

export const Deafult = {
    render: () => (
        <DialogTrigger>
        <AriaButton>Sign up…</AriaButton>
        <Modal isDismissable>
            <Dialog>
            {({close}) =>
                <div>
                    <form style={{display: 'flex', flexDirection: 'column'}}>
                        <label htmlFor="first-name">First Name:</label>
                        <input id="first-name" />
                        <label htmlFor="last-name">Last Name:</label>
                        <input id="last-name" />
                        <AriaButton
                            onPress={close}>
                            Submit
                        </AriaButton>
                    </form>
                </div>}
            </Dialog>
        </Modal>
    </DialogTrigger>
    ),
}

export const IsOpen = {
    render: () => (
        <DialogTrigger isOpen>
        <AriaButton>Sign up…</AriaButton>
        <Modal isDismissable>
            <Dialog>
            {({close}) =>
                <div>
                    <form style={{display: 'flex', flexDirection: 'column'}}>
                        <label htmlFor="first-name">First Name:</label>
                        <input id="first-name" />
                        <label htmlFor="last-name">Last Name:</label>
                        <input id="last-name" />
                        <AriaButton
                            onPress={close}>
                            Submit
                        </AriaButton>
                    </form>
                </div>}
            </Dialog>
        </Modal>
    </DialogTrigger>
    ),
}

