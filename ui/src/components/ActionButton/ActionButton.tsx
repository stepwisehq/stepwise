import React, { useRef } from 'react'
import {useButton, useFocusRing, mergeProps} from 'react-aria'

import clsx from 'clsx'
import { SwButtonProps } from './Props'
import { SwText } from '../Text/Text'
import { SlotProvider } from '@react-spectrum/utils'
import { BaseButtonStyles } from '../LegacyButton'

const Styles = {
    ...BaseButtonStyles
}

/**
 * Primary UI component for user interaction
 */
export const SwActionButton = (props: SwButtonProps) => {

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
    let { buttonProps } = useButton(props, ref)
    let { isFocusVisible, focusProps } = useFocusRing()

    const isTextOnly = React.Children.toArray(children).every(c => !React.isValidElement(c))

    return (
    <button
    //   type="button"
        className={clsx(
            ...[Styles.outline, Styles.main],
            Styles.size[size],
            Styles.variant[variant],
            isFocusVisible && Styles.focus,
            isQuiet ? Styles.border.quiet : Styles.border.loud,
            !isDisabled && Styles.hover,
        )}
        style={{ backgroundColor }}
        {...props}
        {...mergeProps(buttonProps, focusProps)}
        ref={ref}
    >
        <SlotProvider
            slots={{
                text: { className: "last:mr-2 first:ml-2" },
                icon: { className: "h-5 w-5 m-1" }
            }}
        >
            {typeof children === 'string' || isTextOnly
                ? <SwText>{children}</SwText>
                : children}
        </SlotProvider>
    </button>)
}
