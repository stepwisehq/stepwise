import { Key, useContext, useEffect, useRef, useState } from 'react'

import DOMPurify from 'dompurify'
import parse from 'html-react-parser'
import type { ItemProps } from 'react-aria-components'
import {Text, Item as AriaItem, ListBox, Label, TagGroup, TagGroupProps, TagList, Tag, ComboBox, ComboBoxProps, Input, Button, Item, ComboBoxStateContext } from 'react-aria-components'
import { useAsyncList, useComboBoxState } from 'react-stately'
import { IconChevronDown, IconSearch } from '@tabler/icons-react'

import { useRunbookCtx } from '@/stores/Runbook'
import { OrgContext, useWorkspaceCtx } from '@/contexts'
import { SwPopover } from '../Popover/Popover'
import { SwButton } from '..'
import { SwInput } from '../TextField/Input'

import '@/components/Select/Select.css'


interface MyComboBoxProps<T extends object, P extends object>
    extends Omit<ComboBoxProps<T>, 'children'> {
    tagItems: Iterable<P>
    label?: string;
    description?: string | null;
    errorMessage?: string | null;
    children: [((item: P) => React.ReactNode), ((item: T) => React.ReactNode)];
}

export function TagField<T extends object, P extends object>(
    { label, description, errorMessage, children, onSelectionChange, onInputChange, tagItems, ...props }: MyComboBoxProps<T, P>
) {

    const [changeTrigger, setChangeTrigger] = useState(0)
    const [selectedKey, setSelectedKey] = useState<Nullable<Key>>(null)

    const [inputValue, setInputValue] = useState("")

    return <>
        <ComboBox {...props} menuTrigger='manual'
            selectedKey={null}
            onSelectionChange={(key) => {setInputValue(""); setSelectedKey(key); onSelectionChange?.(key)}}
            onInputChange={(value) => {onInputChange?.(value); setInputValue(value)}}
            inputValue={inputValue}
            // @ts-ignore
            allowsEmptyCollection={true}
        >
            <ABC inputValue={inputValue} selectedKey={selectedKey} />
            <Label>{label}</Label>
            <div className="flex items-center relative">
                <TagGroup aria-label='foo'>
                    <TagList items={tagItems}>
                        {children[0]}
                    </TagList>
                </TagGroup>
                <SwInput/>
                <SwButton className="absolute right-1"><IconSearch size={20}/></SwButton>
            </div>
            {description && <Text slot="description">{description}</Text>}
            {errorMessage && <Text slot="errorMessage">{errorMessage}</Text>}
            <SwPopover>
                <ListBox>
                {[...props.items!].length == 0 ? <></> : children[1] }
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