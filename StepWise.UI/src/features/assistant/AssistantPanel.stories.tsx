import type { Meta, StoryObj } from '@storybook/react'
import { AssistantRuntimeProvider, useLocalRuntime, type ChatModelAdapter } from '@assistant-ui/react'
import { expect, fn, userEvent, waitFor, within } from 'storybook/test'
import { AssistantThread } from './AssistantPanel'

const model = {
    run: fn<ChatModelAdapter['run']>(async function* ({ abortSignal }) {
        yield { content: [{ type: 'text', text: 'Looking through your published pages…' }] }
        await new Promise<void>(resolve => {
            const timer = setTimeout(resolve, 2000)
            abortSignal.addEventListener('abort', () => { clearTimeout(timer); resolve() }, { once: true })
        })
        if (abortSignal.aborted) return
        yield { content: [{ type: 'text', text: 'Here is a **published page** with a short checklist:\n\n- Open the workspace\n- Read the runbook' }] }
    }),
} satisfies ChatModelAdapter

const meta = {
    title: 'Features/Assistant',
    component: AssistantThread,
    parameters: { layout: 'centered' },
    args: { open: true, onClose: fn(), onNewChat: fn() },
    render: function Preview(args) {
        const runtime = useLocalRuntime(model)
        return <AssistantRuntimeProvider runtime={runtime}>
            <div className="relative h-[36rem] w-[26rem] max-w-full">
                <AssistantThread {...args} />
            </div>
        </AssistantRuntimeProvider>
    },
} satisfies Meta<typeof AssistantThread>

export default meta
type Story = StoryObj<typeof meta>

export const Controls: Story = {
    play: async ({ args, canvasElement }) => {
        model.run.mockClear()
        const canvas = within(canvasElement)
        const input = canvas.getByRole('textbox', { name: 'Message assistant' })
        const send = () => canvas.getByRole('button', { name: 'Send' })

        await expect(input).toHaveFocus()
        await expect(send()).toBeDisabled()
        await userEvent.type(input, '   ')
        await expect(send()).toBeDisabled()
        await userEvent.clear(input)
        await userEvent.click(canvas.getByRole('button', { name: 'What am I looking at?' }))
        await waitFor(() => expect(model.run).toHaveBeenCalledTimes(1))
        await expect(canvas.getByText('What page am I looking at?')).toBeVisible()
        await userEvent.click(canvas.getByRole('button', { name: 'Stop' }))
        await waitFor(() => expect(send()).toBeDisabled())

        await userEvent.type(input, 'First line{Shift>}{Enter}{/Shift}Second line')
        await expect(input).toHaveValue('First line\nSecond line')
        await expect(model.run).toHaveBeenCalledTimes(1)
        await waitFor(() => expect(send()).toBeEnabled())
        send().focus()
        await userEvent.keyboard('{Enter}')
        await waitFor(() => expect(model.run).toHaveBeenCalledTimes(2))
        const stop = canvas.getByRole('button', { name: 'Stop' })
        stop.focus()
        await userEvent.keyboard(' ')
        await waitFor(() => expect(send()).toBeDisabled())

        await userEvent.type(input, 'Send from the composer{Enter}')
        await waitFor(() => expect(model.run).toHaveBeenCalledTimes(3))
        await waitFor(() => expect(canvas.getByText('published page')).toBeVisible(), { timeout: 5000 })
        await userEvent.click(canvas.getByRole('button', { name: 'New chat' }))
        await expect(args.onNewChat).toHaveBeenCalledTimes(1)
        await expect(input).toHaveFocus()
        await expect(input).toHaveValue('')
        await expect(send()).toBeDisabled()
        await expect(canvas.getByText('How can I help?')).toBeVisible()
        await userEvent.click(canvas.getByRole('button', { name: 'Close assistant' }))
        await expect(args.onClose).toHaveBeenCalledTimes(1)
    },
}

export const Unavailable: Story = {
    args: { error: 'The assistant is unavailable. Please try again.' },
}
