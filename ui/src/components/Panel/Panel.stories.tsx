import type { Meta, StoryObj } from '@storybook/react'
import { expect, fireEvent, waitFor, within } from 'storybook/test'
import { SwPanel } from './Panel'


const meta = {
    title: 'Components/Content/Panel',
    component: SwPanel,
    tags: ['autodocs'],
} satisfies Meta<typeof SwPanel>

export default meta
type Story = StoryObj<typeof meta>

export const Default: Story = {
    args: { id: "storybook-right-panel", axis: "left", initX: 400 },
    render: (args) => (
        <div className="flex h-96 w-full">
            <div className="w-[200px] flex-none border-r border-gray-300 bg-neutral-100 p-4">Navigation</div>
            <div className="min-w-[600px] flex-1 p-4">Runbook content</div>
            <SwPanel {...args} className="grow-0 shrink-1 min-w-[300px] border-l border-gray-300 bg-neutral-100">
                <div className="p-4">Step settings</div>
            </SwPanel>
        </div>
    )
}

export const ResizeInteractions: Story = {
    ...Default,
    args: {...Default.args, id: 'storybook-panel-resize-interactions'},
    decorators: [(Story) => <div className="min-w-[1400px]"><Story/></div>],
    beforeEach: () => {
        localStorage.removeItem('sw/ui/panel/prefsstorybook-panel-resize-interactions')
    },
    play: async ({canvasElement, step}) => {
        const panel = within(canvasElement).getByText('Step settings').parentElement!
        const handle = panel.firstElementChild!
        const rect = handle.getBoundingClientRect()
        let clientX = rect.left + rect.width / 2
        const pointer = () => ({pointerId: 1, pointerType: 'mouse', button: 0, clientX, clientY: rect.top + 100})
        const moveTo = async (position: number, expectedWidth: number) => {
            clientX = position
            fireEvent.pointerMove(handle, pointer())
            await waitFor(() => expect(Math.abs(panel.getBoundingClientRect().width - expectedWidth)).toBeLessThan(2))
        }
        const expectTracking = async () => {
            const handleRect = handle.getBoundingClientRect()
            await expect(Math.abs(handleRect.left + handleRect.width / 2 - clientX)).toBeLessThan(2)
        }
        const expectActiveHighlight = async () => {
            await waitFor(() => {
                handle.getAnimations().forEach(animation => animation.finish())
                expect(getComputedStyle(handle).backgroundColor).not.toBe('rgba(0, 0, 0, 0)')
            })
        }

        await step('Starts at the configured width', async () => {
            await expect(panel.getBoundingClientRect().width).toBe(400)
        })

        await step('Divider follows the mouse while dragging', async () => {
            fireEvent.pointerMove(handle, pointer())
            fireEvent.pointerDown(handle, pointer())
            for (let movement = 1; movement <= 8; movement++) {
                await moveTo(rect.left + rect.width / 2 - movement * 10, 400 + movement * 10)
                await expectTracking()
            }
        })

        await step('Minimum stop stays highlighted and waits for the mouse to return', async () => {
            const minimumStop = panel.getBoundingClientRect().right - 300 + 1 + rect.width / 2
            await moveTo(minimumStop + 100, 300)
            await expectActiveHighlight()
            await moveTo(minimumStop + 50, 300)
            await moveTo(minimumStop, 300)
            await moveTo(minimumStop - 20, 320)
            await expectTracking()
        })

        await step('Maximum stop stays highlighted and waits for the mouse to return', async () => {
            const maximumWidth = panel.parentElement!.getBoundingClientRect().width - 800
            const maximumStop = panel.getBoundingClientRect().right - maximumWidth + 1 + rect.width / 2
            await moveTo(maximumStop - 100, maximumWidth)
            await expectActiveHighlight()
            await moveTo(maximumStop - 50, maximumWidth)
            await moveTo(maximumStop, maximumWidth)
            await moveTo(maximumStop + 20, maximumWidth - 20)
            await expectTracking()
        })

        await step('Release the divider', async () => {
            fireEvent.pointerUp(handle, pointer())
        })
    },
}
