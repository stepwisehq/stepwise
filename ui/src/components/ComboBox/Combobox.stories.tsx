import type { Meta, StoryObj } from '@storybook/react'


import { ComboBox, Item } from './ComboBox'

import { RunbookSearchComboBox } from './RunbookSearch'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/RunbookSearch',
    component: RunbookSearchComboBox,
    tags: ['autodocs'],
} satisfies Meta<typeof RunbookSearchComboBox >

export default meta
type Story = StoryObj<typeof meta>

export const Combo1: Story = {
    render: () => <ComboBox onChange={() => console.log("change")} onSubmit={(e) => alert(e)}>
            <Item key="red panda"><div className='text-lg'>Red Panda</div><div>A red panda</div></Item>
            <Item key="cat">Cat</Item>
            <Item key="dog">Dog</Item>
            <Item key="aardvark">Aardvark</Item>
            <Item key="kangaroo">Kangaroo</Item>
            <Item key="snake">Snake</Item>
        </ComboBox>
}


export const Combo2: Story = {
    render: () => <RunbookSearchComboBox items={[
        { id: 0, name: "Promirror Collab Performance", preview: "And this is the exact issue people hit early on with <b>prosemirror</b>-collab performance"}
    ]}/>
}