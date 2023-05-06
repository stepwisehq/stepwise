import React, { useRef } from 'react'
import {useFocusRing, mergeProps, useToggleButton} from 'react-aria'

import clsx from 'clsx'
import { ButtonProps } from './Props'
import { Text } from '../Text/Text'
import { useToggleState } from 'react-stately'
import './ToggleButton.css'
import { SlotProvider } from '@react-spectrum/utils'
import { BaseButtonStyles } from '../Button'

const Styles = {
    ...BaseButtonStyles
}

/**
 * Primary UI component for user interaction
 */
export const ToggleButton = (props: ButtonProps) => {
    const {
        primary = false,
        isQuiet = false,
        isDisabled = false,
        elementType = 'button',
        size = 'md',
        variant = 'secondary',
        backgroundColor,
        label,
        children,
        ...otherProps
    } = props

    let ref = useRef(null)
    const state = useToggleState(props)
    let { buttonProps } = useToggleButton(props, state, ref)
    let { isFocusVisible, focusProps } = useFocusRing()

    const isTextOnly = React.Children.toArray(children).every(c => !React.isValidElement(c))

    return (
    <button
        className={clsx(
            ...[Styles.outline, Styles.main],
            Styles.size[size],
            Styles.variant[variant],
            isFocusVisible && Styles.focus,
            isQuiet ? Styles.border.quiet : Styles.border.loud,
            !isDisabled && Styles.hover,
        )}
        style={{ backgroundColor }}
        {...mergeProps(buttonProps, focusProps)}
        ref={ref}
        data-state={state.isSelected ? 'selected' : ''}
        type="button"
    >
        <SlotProvider
                slots={{
                    text: { className: "last:mr-3 first:ml-3" },
                    icon: { className: "h-5 w-5 m-1" }
                }}
        >
            {typeof children === 'string' || isTextOnly
                ? <Text>{children}</Text>
                : children}
        </SlotProvider>
    </button>)
}
