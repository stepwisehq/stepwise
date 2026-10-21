import type { Meta, StoryObj } from '@storybook/react'
import { ProgressBar } from 'react-aria-components'
import './ProgressBar.css'

const meta = {
    title: 'Shell/ProgressBar',
    component: ProgressBar,
    tags: ['autodocs'],
} satisfies Meta<typeof ProgressBar>

export default meta
type Story = StoryObj<typeof meta>

export const ExecutionStates: Story = {
    render: () => <div className="grid max-w-lg gap-4">
        {[
            { status: 'Running', className: 'fill' },
            { status: 'Succeeded', className: 'bg-positive-fill' },
            { status: 'Failed', className: 'bg-danger-fill' },
        ].map(({ status, className }) => <div key={status}>
            <div className="mb-1">{status}</div>
            <ProgressBar aria-label={`${status} execution duration`} isIndeterminate={status === 'Running'}>
                <div className="bar">
                    <div className={`h-full ${className}`} style={{ width: '100%' }} />
                </div>
            </ProgressBar>
        </div>)}
    </div>,
}
