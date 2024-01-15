import type { Meta, StoryObj } from '@storybook/react'

import { RunbookSearchBar, RunbookSearchComboBox } from './RunbookSearch'


const meta = {
    title: 'Widgets/RunbookSearch',
    component: RunbookSearchComboBox,
    tags: ['autodocs'],
} satisfies Meta<typeof RunbookSearchComboBox >

export default meta
type Story = StoryObj<typeof meta>


// export const Default: Story = {
//     render: () => <RunbookSearchBar items={[
//         { id: '0', name: "Promirror Collab Performance", preview: "And this is the exact issue people hit early on with <b>prosemirror</b>-collab performance"}
//     ]}/>
// }