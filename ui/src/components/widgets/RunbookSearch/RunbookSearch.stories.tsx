import type { Meta, StoryObj } from '@storybook/react'

import { RunbookSearchComboBox } from './RunbookSearch'


const meta = {
    title: 'Widgets/RunbookSearch',
    component: RunbookSearchComboBox,
    tags: ['autodocs'],
    parameters: {
        actions: {disable: true},
    },
} satisfies Meta<typeof RunbookSearchComboBox >

export default meta
type Story = StoryObj<typeof meta>


const results = [
    {
        id: 'runbook-1',
        orgId: 1,
        workspaceId: 1,
        name: 'Deploy service',
        preview: 'Validate the release, then <b>deploy</b> to production.',
    },
    {
        id: 'runbook-2',
        orgId: 1,
        workspaceId: 1,
        name: 'Incident response',
        preview: 'Triage alerts and notify the on-call team.',
    },
]

export const Default: Story = {
    args: {
        items: results,
        autoFocus: false,
    },
}

export const Empty: Story = {
    args: {
        items: [],
        autoFocus: false,
    },
}

export const Loading: Story = {
    args: {
        items: [],
        isLoading: true,
        autoFocus: false,
    },
}
