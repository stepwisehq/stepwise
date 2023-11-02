import { Key, useContext, useEffect, useRef, useState } from 'react'

import DOMPurify from 'dompurify'
import parse from 'html-react-parser'
import type { ItemProps } from 'react-aria-components'
import {Text, Item as AriaItem, ListBox, Label, TagGroup, TagGroupProps, TagList, Tag, ComboBox, ComboBoxProps, Input, Button, Item, ComboBoxStateContext } from 'react-aria-components'
import { ListData, useAsyncList, useComboBoxState, useListData } from 'react-stately'
import { IconChevronDown, IconSearch } from '@tabler/icons-react'

import { useRunbookCtx } from '@/stores/Runbook'
import { OrgContext, useWorkspaceCtx } from '@/contexts'
import { SwPopover } from '../Popover/Popover'
import { SwButton } from '..'
import { SwInput } from '../TextField/Input'

import '@/components/Select/Select.css'

interface ItemBase {
    id: string
    name: string
}

interface MyComboBoxProps<T extends ItemBase>
    extends Omit<ComboBoxProps<T>, 'children' | 'items'> {
    items: ListData<T>
    // tagItems: Iterable<P>
    defaultTagItems: Iterable<T>
    label?: string;
    description?: string | null;
    errorMessage?: string | null;
    children: [((item: T) => React.ReactNode), ((item: T) => React.ReactNode)];
}

export function SwTagField<T extends ItemBase>(
    { label, description, errorMessage, children, onSelectionChange, onInputChange, items, defaultTagItems = [], ...props }: MyComboBoxProps<T>
) {

    const [selectedKey, setSelectedKey] = useState<Nullable<Key>>(null)
    const [inputValue, setInputValue] = useState("")

    let list = useListData<T>({
        initialItems: [...defaultTagItems]
    })

    const _onSelectionChange = (key: Key) => {
        if (key) {
            const item = items.getItem(key)
            console.log('Key', item)
            item && list.append(item)
        }
    }

    const disabledKeys = list.items.map(t => t.id)
    console.log(disabledKeys)

    return <>
        <ComboBox 
            {...props} menuTrigger='manual'
            className='border p-4 overflow-hidden min-w-0 w-full'
            items={items.items}
            selectedKey={null}
            disabledKeys={disabledKeys}
            onSelectionChange={(key) => {setInputValue(""); setSelectedKey(key); _onSelectionChange(key); onSelectionChange?.(key)}}
            onInputChange={(value) => {onInputChange?.(value); setInputValue(value)}}
            inputValue={inputValue}
            // @ts-ignore
            allowsEmptyCollection={true}
        >
            <ABC inputValue={inputValue} selectedKey={selectedKey} />
            <Label>{label}</Label>
            <TagGroup onRemove={keys => list.remove(...keys)} aria-label='foo' className='w-full overflow-hidden min-w-0'>
                    <TagList items={list.items} className='flex gap-2 w-full overflow-hidden min-w-0 flex-wrap'>
                        {children[0]}
                    </TagList>
            </TagGroup>
            <div className="flex items-center relative">
                <SwInput/>
                <SwButton className="absolute right-1"><IconSearch size={20}/></SwButton>
            </div>
            {description && <Text slot="description">{description}</Text>}
            {errorMessage && <Text slot="errorMessage">{errorMessage}</Text>}
            <SwPopover>
                <ListBox>
                {items.items.length == 0 ? <></> : children[1] }
                </ListBox>
            </SwPopover>
        </ComboBox>
    </>
}

export function SearchItem(props: ItemProps) {
    return (
    <Item
        {...props}
        className={({ isFocused, isSelected }) =>
            `my-item ${isFocused ? 'focused' : ''} ${isSelected ? 'selected' : ''}`}
    />
    )
}

function ABC({inputValue, selectedKey}: {inputValue?: string, selectedKey: Nullable<Key>}) {
    const state = useContext(ComboBoxStateContext)

    useEffect(() => {
        if (!state) return
        if (inputValue != "")
            state.open()
        if (inputValue == "")
            state.close()
    }, [inputValue, selectedKey])

    return <></>
}