import type { Meta, StoryObj } from '@storybook/react'

import { SearchItem, SwTagField } from './TagField'
import { Tag } from 'react-aria-components'
import { useState } from 'react'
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

const TagFieldExample = ({errorMessage}: {errorMessage?: string}) => {
    const [tagItems, setTagItems] = useState<Array<{id: string, name: string}>>(
        [{id: 'foo@bar.com', name: 'foo@bar.com'},{id: 'a@bar.com', name: 'a@bar.com'},{id: 'c@bar.com', name: 'c@bar.com'}]
    )

    const options = [
        {id: 'foo@bar.com', name: 'foo@bar.com'},
        {id: 'baz@bar.com', name: 'baz@bar.com'},
    ]

    return <SwTagField
        label='Tag Field'
        items={options}
        tagItems={tagItems}
        onChange={setTagItems}
        errorMessage={errorMessage}
        allowsCustomValue={false}
    >
        {items => <Tag textValue={items.name} className={({isDisabled}) => `${isDisabled && 'text'}`}>
            <div className='inline-flex items-center border-2 border-slate-800 rounded-full pl-2 pr-1'>
                <div>{items.name}</div>
                <SwButton size="xs" variant='icon' slot="remove"><SwIcon icon={IconX}/></SwButton>
            </div>
        </Tag>}
        {item => <SearchItem id={item.id} textValue={item.name} className={({isDisabled}) => `${isDisabled && 'text-slate-300'}`}>
            {({isDisabled}) => <div className={`${isDisabled && 'text-slate-300'}`}>{item.name}</div>}
        </SearchItem>}
    </SwTagField>
}

export const Default = {
    render: () => <TagFieldExample/>
}

export const Error = {
    render: () => <TagFieldExample errorMessage="Choose at least one valid tag."/>
}
