import { Key, useMemo, useRef, useState } from 'react'
import type { ListBoxItemProps } from 'react-aria-components'
import {
    ComboBox,
    ComboBoxProps,
    ComboBoxValue,
    FieldError,
    Label,
    ListBox,
    ListBoxItem,
    TagGroup,
    TagList,
    Text,
} from 'react-aria-components'
import { IconSearch, IconX } from '@tabler/icons-react'

import { SwButton } from '..'
import { SwIcon } from '../Icon/Icon'
import { SwPopover } from '../Popover/Popover'
import { SwInput } from '../TextField/Input'
import '@/components/Select/Select.css'

export interface SwTagFieldItemBase {
    id: string
    name: string
}

export interface SwTagFieldProps<T extends SwTagFieldItemBase>
    extends Omit<ComboBoxProps<T, 'multiple'>, 'children' | 'items' | 'value' | 'defaultValue' | 'onChange'> {
    items: Iterable<T>
    tagItems: T[]
    onChange?: (items: T[]) => void
    label?: string
    description?: string | null
    errorMessage?: string | null
    isLoading?: boolean
    children: [((item: T) => React.ReactNode), ((item: T) => React.ReactNode)]
}

export function reconcileTagItems<T extends SwTagFieldItemBase>(selectedItems: T[], resultItems: Iterable<T>) {
    const itemsById = new Map(selectedItems.map(item => [item.id, item]))

    for (const item of resultItems) {
        if (!itemsById.has(item.id)) itemsById.set(item.id, item)
    }

    return [...itemsById.values()]
}

export function SwTagField<T extends SwTagFieldItemBase>({
    label = 'Tags',
    description,
    errorMessage,
    children,
    onChange,
    onInputChange,
    items,
    tagItems,
    isLoading = false,
    isReadOnly,
    isInvalid,
    ...props
}: SwTagFieldProps<T>) {
    const [inputValue, setInputValue] = useState('')
    const inputRef = useRef<HTMLInputElement>(null)
    const collectionItems = useMemo(
        () => reconcileTagItems(tagItems, items),
        [items, tagItems],
    )
    const selectedKeys = tagItems.map(item => item.id)

    const updateSelection = (keys: Key[]) => {
        const selected = new Set(keys)
        onChange?.(collectionItems.filter(item => selected.has(item.id)))
        setInputValue('')
    }

    const clear = () => onChange?.([])

    return <ComboBox
        {...props}
        selectionMode="multiple"
        items={collectionItems}
        value={selectedKeys}
        onChange={updateSelection}
        inputValue={inputValue}
        onInputChange={value => {
            setInputValue(value)
            onInputChange?.(value)
        }}
        isReadOnly={isReadOnly}
        isInvalid={isInvalid ?? !!errorMessage}
        allowsEmptyCollection
        className="w-full"
    >
        <Label className="mb-1 block text-sm font-medium text-content">{label}</Label>
        <div
            className="flex min-w-0 w-full items-center overflow-hidden rounded-md border border-control-border bg-surface p-2 focus-within:ring-2 focus-within:ring-focus/30"
            onClick={() => inputRef.current?.focus()}
        >
            {!isReadOnly && <SwIcon className="m-2 text-content-muted" size={15} icon={IconSearch}/>}
            <div className="min-w-0 flex-1">
                <ComboBoxValue<T>>
                    {({selectedItems, state}) => <TagGroup
                        aria-label={`${label} selected`}
                        onRemove={keys => {
                            if (Array.isArray(state.value)) {
                                state.setValue(state.value.filter(key => !keys.has(key)))
                            }
                        }}
                        className="w-full min-w-0 overflow-hidden"
                    >
                        <TagList
                            items={selectedItems.filter((item): item is T => item !== null)}
                            className="flex w-full min-w-0 flex-wrap gap-2"
                        >
                            {children[0]}
                        </TagList>
                    </TagGroup>}
                </ComboBoxValue>
                {!isReadOnly && <SwInput
                    ref={inputRef}
                    aria-label={`Search ${label.toLowerCase()}`}
                    className="mt-2 border-0 px-1 shadow-none ring-0"
                />}
            </div>
            {!isReadOnly && tagItems.length > 0 && <SwButton
                aria-label={`Clear ${label.toLowerCase()}`}
                slot={null}
                variant="icon"
                onPress={clear}
            >
                <SwIcon icon={IconX}/>
            </SwButton>}
        </div>
        {description && <Text slot="description">{description}</Text>}
        <FieldError>{errorMessage}</FieldError>
        {!isReadOnly && <SwPopover isNonModal>
            <ListBox
                className="sw-scroller--slim max-h-64 p-1"
                renderEmptyState={() => (
                    <div className="p-2 text-sm text-content-muted" role="status">
                        {isLoading ? 'Loading…' : 'No results'}
                    </div>
                )}
            >
                {children[1]}
            </ListBox>
        </SwPopover>}
    </ComboBox>
}

export function SearchItem(props: ListBoxItemProps) {
    return <ListBoxItem
        {...props}
        className={({isFocused, isSelected}) =>
            `my-item ${isFocused ? 'focused' : ''} ${isSelected ? 'selected' : ''}`}
    />
}
