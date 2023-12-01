import type { Meta, StoryObj } from '@storybook/react'

import { SearchItem, SwTagField } from './TagField'
import { Item, Tag } from 'react-aria-components'
import { Key, useEffect, useState } from 'react'
import { useListData } from 'react-stately'
import { SwButton } from '..'
import { SwIcon } from '../Icon/Icon'
import { IconX } from '@tabler/icons-react'

// More on how to set up stories at: https://storybook.js.org/docs/7.0/react/writing-stories/introduction
const meta = {
    title: 'Components/Input/TagField',
    component: SwTagField,
    tags: ['autodocs'],
} satisfies Meta<typeof SwTagField>

export default meta
type Story = StoryObj<typeof meta>


export const Default = {
    render: () => {

        const [tagItems, setTagItems] = useState<Array<{id: string, name: string}>>(
            [{id: 'foo@bar.com', name: 'foo@bar.com'},{id: 'a@bar.com', name: 'a@bar.com'},{id: 'c@bar.com', name: 'c@bar.com'}]
        )

        const options = useListData({
            initialItems: [
                {id: 'foo@bar.com', name: 'foo@bar.com'}, {id: 'baz@bar.com', name: 'baz@bar.com'}
            ]
        })

        useEffect(() => {
            console.log(tagItems)
        }, [tagItems])

        const onSelectionChange = (key: Key) => {
            console.log('Change', key)
            if (!key) return
            if (tagItems.find(i => i.id == key)) return
            setTagItems(prev => [...prev, {id: key.toString(), name: key as string}])
        }

        return <SwTagField
            label='Tag Field'
            items={options.items}
            tagItems={tagItems}
            // defaultTagItems={tagItems}
            // disabledKeys={tagItems.map(t => t.id)}
            onInputChange={(value) => {console.log('Input', value)}}
            onSelectionChange={onSelectionChange}
            allowsCustomValue={false}
        >
            {items => <Tag className={({isDisabled}) => `${isDisabled && 'text'}`}>
                <div className='inline-flex items-center border-2 border-slate-800 rounded-full pl-2 pr-1'>
                    <div>{items.name}</div>
                    <SwButton size="xs" variant='icon' slot="remove"><SwIcon icon={IconX}/></SwButton>
                </div>
            </Tag>}
            {item => <SearchItem id={item.id} className={({isDisabled}) => `${isDisabled && 'text-slate-300'}`}>
                {({isDisabled}) => <div className={`${isDisabled && 'text-slate-300'}`}>{item.name}</div>}
            </SearchItem>}
        </SwTagField>
    }
}