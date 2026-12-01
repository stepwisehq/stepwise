import type { Meta, StoryObj } from '@storybook/react'

import { UserData, UserTagFieldView } from './UserTagField'
import { useAsyncList, useListData } from 'react-stately'
import { useState } from 'react'


// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Widgets/UserTagField',
    component: UserTagFieldView,
    tags: ['autodocs'],
} satisfies Meta<typeof UserTagFieldView >

export default meta
type Story = StoryObj<typeof meta>


export const Default = {
    render: () => {
        const users: Array<UserData> = []

        for (let i = 0; i < 20; i++) {
            users.push({
                id: `${i}@bar.com`,
                name: `${i}@bar.com`,
                orgId: 0
            })
        }

        const list = useAsyncList<UserData>({
            async load({filterText}) {
                return {items: users}
            }
        })

        const [selected, setSelected] = useState<UserData[]>([])

        return <UserTagFieldView items={list} tagItems={selected} onChange={setSelected} />
    }
}