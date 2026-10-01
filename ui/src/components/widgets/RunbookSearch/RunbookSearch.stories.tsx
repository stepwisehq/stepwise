import type { Meta, StoryObj } from '@storybook/react'

import { PageSearchComboBox } from './RunbookSearch'


const meta = {
    title: 'Widgets/PageSearch',
    component: PageSearchComboBox,
    tags: ['autodocs'],
    parameters: {
        actions: {disable: true},
    },
} satisfies Meta<typeof PageSearchComboBox >

export default meta
type Story = StoryObj<typeof meta>


const results = [
    {
        id: 'page-1',
        orgId: 1,
        workspaceId: 1,
        name: 'Deploy service',
        preview: 'Validate the release, then <b>deploy</b> to production.',
        isRunbook: true,
    },
    {
        id: 'page-2',
        orgId: 1,
        workspaceId: 1,
        name: 'Incident response',
        preview: '<b>Gateway timeout</b> recovery starts by checking upstream health.',
        isRunbook: true,
    },
    {
        id: 'page-3',
        orgId: 1,
        workspaceId: 2,
        name: 'Rotate database credentials',
        preview: 'Create the replacement secret, update consumers, and revoke the old credential.',
        isRunbook: false,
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

export const HostileMarkup: Story = {
    args: {
        items: [{
            id: 'hostile-result',
            orgId: 1,
            workspaceId: 1,
            name: 'Sanitized search result',
            preview: '<b>Highlighted</b><img src=x onerror="document.body.dataset.xss=\'true\'">'
                + '<script>document.body.dataset.xss=\'true\'</script><a href="javascript:alert(1)">link</a>',
            isRunbook: false,
        }],
        autoFocus: false,
    },
}
