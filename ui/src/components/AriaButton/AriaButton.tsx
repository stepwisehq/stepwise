import React, { ForwardedRef, forwardRef } from 'react'

import { Button } from 'react-aria-components'

import clsx from 'clsx'
import { ButtonProps } from './Props'
import { SlotProvider } from '@react-spectrum/utils'
import { Text } from '../Text/Text'

export const BaseButtonStyles = {
    outline: 'outline-none focus:outline-none',
    border: {
        loud: 'border border-gray-800 dark:border-gray-600 rounded',
        quiet: 'border border-transparent rounded',
    },
    size: {
        xs: 'text-xs py-0.2',
        sm: 'text-xs py-0.5',
        md: 'text-xs h-8',
        lg: 'text-base px-3 py-1',
    },
    main: 'inline-flex max-w-fit items-center text-gray-900 font-medium text-center dark:text-gray-400',
    hover: 'hover:text-white hover:bg-gray-900 dark:hover:text-white dark:hover:bg-gray-600',
    focus: 'focus:ring-gray-300 dark:focus:ring-gray-800 focus:ring-4',
    variant: {
        primary: 'border-blue-800 bg-blue-800 text-white font-semibold',
        secondary: '',
        icon: 'border-transparent',
        link: 'border-none !p-0 hover:underline hover:!text-black hover:!bg-white'
    },
    disabled: {
        primary: 'border-gray-300 bg-gray-300 text-gray-400',
        secondary: '',
        icon: '',
        link: '',
    }
}

/**
 * Primary UI component for user interaction
 */
export const AriaButton = forwardRef((props: ButtonProps, ref: ForwardedRef<HTMLButtonElement>) => {
    const {
        size = 'md',
        isQuiet = false,
        variant = 'secondary',
        children,
        ...otherProps
    } = props

    const isTextOnly = (typeof children !== 'function') && React.Children.toArray(children).every(c => !React.isValidElement(c))

    return (
        <Button
            className={({isFocusVisible, isDisabled}) =>
                clsx(
                    "sw-Button",
                    ...[BaseButtonStyles.outline, BaseButtonStyles.main],
                    BaseButtonStyles.size[size],
                    BaseButtonStyles.variant[variant],
                    isFocusVisible && BaseButtonStyles.focus,
                    isQuiet ? BaseButtonStyles.border.quiet : BaseButtonStyles.border.loud,
                    isDisabled && BaseButtonStyles.disabled[variant],
                    !isDisabled && BaseButtonStyles.hover
                )}
            {...otherProps}
            ref={ref}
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
        </Button>
    )
})
