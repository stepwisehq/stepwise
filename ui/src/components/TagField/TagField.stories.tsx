import type { Meta, StoryObj } from '@storybook/react'

import { SearchItem, TagField } from './TagField'
import { Item, Tag } from 'react-aria-components'
import { Key, useEffect, useState } from 'react'
import { useListState } from 'react-stately'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Input/TagField',
    component: TagField,
    tags: ['autodocs'],
} satisfies Meta<typeof TagField >

export default meta
type Story = StoryObj<typeof meta>


export const Default: Story = {
    render: () => {

        const [input, setInput] = useState("")
        const [selectedKey, setSelectedKey] = useState(null)
        const [tagItems, setTagItems] = useState<Array<{id: Key, name: string}>>([])

        const options = [
            {name: 'foo@bar.co'}, {name: 'baz@bar.co'}
        ]

        useEffect(() => {
            console.log(tagItems)
        }, [tagItems])

        const onSelectionChange = (key: Key) => {
            console.log('Change', key)
            // setTimeout(() => setInput(""), 500)
            // setSelectedKey(key)
            // setTimeout(() => {setInput(""); setSelectedKey(null)}, 500)
            if (!key) return
            if (tagItems.find(i => i.id == key)) return
            setTagItems(prev => [...prev, {id: key, name: key as string}])
        }

        return <TagField
            items={options}
            tagItems={tagItems}
            disabledKeys={tagItems.map(t => t.id)}
            // comboItems={options}
            onInputChange={(value) => {console.log('Input', value); setInput(value)}}
            onSelectionChange={onSelectionChange}
            // selectedKey={selectedKey}
            allowsCustomValue={false}
        >
        {items => <Tag className={({isDisabled}) => `${isDisabled && 'text'}`}>
            {({isDisabled}) => items.id}
        </Tag>}
        {item => <SearchItem id={item.name} className={({isDisabled}) => `${isDisabled && 'text-slate-300'}`}>
            {({isDisabled}) => <div className={`${isDisabled && 'text-slate-300'}`}>{item.name}</div>}
        </SearchItem>}
    </TagField>
    }
}