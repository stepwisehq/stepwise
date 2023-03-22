import React, { useRef } from 'react'
import {useFocusRing, mergeProps, useToggleButton} from 'react-aria'

import clsx from 'clsx'
import { ButtonProps } from './Props'
import { Text } from '../Text/Text'
import { useToggleState } from 'react-stately'
import './ToggleButton.css'

const Styles = {
    outline: 'outline-none focus:outline-none',
    border: {
        loud: 'border border-gray-800 dark:border-gray-600 rounded',
        quiet: 'border border-transparent rounded',
    },
    size: {
        xs: 'text-xs px-1 py-0.2',
        sm: 'text-xs px-3 py-0.5',
        md: 'text-xs',
        lg: 'text-base px-3 py-1',
    },
    main: 'inline-flex items-center text-gray-600 hover:text-gray-900 font-medium text-center dark:text-gray-400 dark:hover:text-white dark:hover:bg-gray-600 ',
    focus: 'focus:ring-gray-300 dark:focus:ring-gray-800 focus:ring-4',
    variant: {
        primary: '',
        secondary: '',
        icon: 'border-transparent',
        link: 'border-none !p-0 hover:underline hover:!text-black hover:!bg-white'
    },
}

/**
 * Primary UI component for user interaction
 */
export const ToggleButton = ({
    primary = false,
    isQuiet = false,
    elementType = 'button',
    size = 'md',
    variant = 'secondary',
    backgroundColor,
    label,
    children,
    ...props
}: ButtonProps) => {

    let ref = useRef(null)
    const state = useToggleState(props)
    let { buttonProps } = useToggleButton(props, state, ref)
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
            isQuiet ? Styles.border.quiet : Styles.border.loud
        )}
        style={{ backgroundColor }}
        {...props}
        {...mergeProps(buttonProps, focusProps)}
        ref={ref}
        data-state={state.isSelected ? 'selected' : ''}
    >
        {typeof children === 'string' || isTextOnly
            ? <Text>{children}</Text>
            : children}
    </button>)
}
