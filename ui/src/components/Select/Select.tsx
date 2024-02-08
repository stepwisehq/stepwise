import {
    ListBoxItemProps,
    Label,
    Select as AriaSelect,
    SelectValue,
    SelectProps as AriaSelectProps,
    ListBoxItem as AriaItem } from 'react-aria-components'
import {ListBox, Text} from 'react-aria-components'
import { SwButton } from '../Button/Button'
import { SwPopover } from '../Popover/Popover'

import "./Select.css"
import { SwText } from '../Text/Text'
import { SwIcon } from '../Icon/Icon'
import { IconChevronDown } from '@tabler/icons-react'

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
            {label && <Label className="block text-gray-700 text-sm font-bold mb-2">{label}</Label>}
            <SwButton>
                <SwText><SelectValue /></SwText>
                <SwIcon icon={IconChevronDown}/>
            </SwButton>
            {description && <Text slot="description">{description}</Text>}
            {errorMessage && <Text slot="errorMessage">{errorMessage}</Text>}
            <SwPopover>
                <div className='p-1'>
                    <ListBox>
                        {children as any}
                    </ListBox>
                </div>
            </SwPopover>
        </AriaSelect>
    )
}

export function SwSelectItem(props: ListBoxItemProps) {
    return (
    <AriaItem
        {...props}
        className={({ isFocused, isSelected }) =>
            `my-item ${isFocused ? 'focused' : ''} ${isSelected ? 'selected' : ''}`}
    />
    )
}
