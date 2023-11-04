import { Key, useContext, useEffect, useRef, useState } from 'react'

import type { ItemProps } from 'react-aria-components'
import {Text, Item as AriaItem, ListBox, Label, TagGroup, TagList, ComboBox, ComboBoxProps, Item, ComboBoxStateContext } from 'react-aria-components'
import { ListData, useListData } from 'react-stately'
import { IconSearch, IconX } from '@tabler/icons-react'

import { SwPopover } from '../Popover/Popover'
import { SwButton } from '..'
import { SwInput } from '../TextField/Input'

import '@/components/Select/Select.css'
import { SwIcon } from '../Icon/Icon'

interface ItemBase {
    id: string
    name: string
}

interface MyComboBoxProps<T extends ItemBase>
    extends Omit<ComboBoxProps<T>, 'children' | 'items'> {
    items: ListData<T>
    // tagItems: Iterable<P>
    onChange?: (items: T[]) => void
    defaultTagItems?: Iterable<T>
    label?: string;
    description?: string | null;
    errorMessage?: string | null;
    children: [((item: T) => React.ReactNode), ((item: T) => React.ReactNode)];
}

export function SwTagField<T extends ItemBase>(
    { label, description, errorMessage, children, onChange, onSelectionChange, onInputChange, items, defaultTagItems = [], ...props }: MyComboBoxProps<T>
) {

    const [selectedKey, setSelectedKey] = useState<Nullable<Key>>(null)
    const [inputValue, setInputValue] = useState("")

    let list = useListData<T>({
        initialItems: [...defaultTagItems]
    })

    const _onSelectionChange = (key: Key) => {
        if (key) {
            const item = items.getItem(key)
            const tag = list.getItem(key)
            if (!item || tag) return
            list.append(item)
            onChange?.([...list.items, item])
        }
    }

    const _onRemove = (keys: Set<Key>) => {
        list.remove(...keys)
        onChange?.(list.items.filter(i => !keys.has(i.id) ))
    }

    const disabledKeys = list.items.map(t => t.id)
    console.log(disabledKeys)

    const ref = useRef<HTMLInputElement>(null)

    return <>
        <div>
            <Label>{label}</Label>
            <div
                className='border py-2 rounded overflow-hidden min-w-0 w-full flex items-center'
                onClick={() => ref.current?.focus()}
            >
                <SwIcon className='m-2' size={15} icon={IconSearch}/>
                <ComboBox
                    className='flex-grow'
                    {...props} menuTrigger='manual'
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
                    <TagGroup onRemove={keys => list.remove(...keys)} aria-label='foo' className='w-full overflow-hidden min-w-0'>
                            <TagList items={list.items} className='flex gap-2 w-full overflow-hidden min-w-0 flex-wrap'>
                                {children[0]}
                            </TagList>
                    </TagGroup>
                    <div className={`flex items-center relative ${list.items.length && 'mt-2'}`}>
                        <SwInput ref={ref} />
                    </div>
                    {description && <Text slot="description">{description}</Text>}
                    {errorMessage && <Text slot="errorMessage">{errorMessage}</Text>}
                    <SwPopover>
                        <div className='max-h-[inherit] sw-scroller--slim'>
                            <ListBox className="h-full overflow-y-auto">
                            {items.items.length == 0 ? <></> : children[1] }
                            </ListBox>
                        </div>
                    </SwPopover>
                </ComboBox>
                <SwButton variant='icon' onPress={() => _onRemove(new Set(list.items.map(i => i.id)))}><SwIcon icon={IconX}/></SwButton>
            </div>
        </div>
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