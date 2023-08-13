import {
    ItemProps,
    Label,
    Select as AriaSelect,
    SelectValue,
    SelectProps as AriaSelectProps,
    Item as AriaItem } from 'react-aria-components'
import {ListBox, Text} from 'react-aria-components'
import { AriaButton } from '../AriaButton/AriaButton'
import { Popover } from '../Popover/Popover'

import "./Select.css"

interface SelectProps<T extends object>
    extends Omit<AriaSelectProps<T>, 'children'> {
    label?: string;
    description?: string;
    errorMessage?: string;
    children?: React.ReactNode | ((item: T) => React.ReactNode)
}

export function Select<T extends object>(
    { label, description, errorMessage, children, ...props }: SelectProps<T>
) {
    return (
        <AriaSelect {...props}>
            <Label className="block text-gray-700 text-sm font-bold mb-2">{label}</Label>
            <AriaButton>
                <SelectValue />
                <span aria-hidden="true">▼</span>
            </AriaButton>
            {description && <Text slot="description">{description}</Text>}
            {errorMessage && <Text slot="errorMessage">{errorMessage}</Text>}
            <Popover>
                <ListBox>
                    {children as any}
                </ListBox>
            </Popover>
        </AriaSelect>
    )
}

export function Item(props: ItemProps) {
    return (
    <AriaItem
        {...props}
        className={({ isFocused, isSelected }) =>
            `my-item ${isFocused ? 'focused' : ''} ${isSelected ? 'selected' : ''}`}
    />
    )
}
