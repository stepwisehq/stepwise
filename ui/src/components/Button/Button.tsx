import React, { ForwardedRef, forwardRef } from 'react'

import { Button as AriaButton } from 'react-aria-components'

import clsx from 'clsx'
import { SwButtonProps } from './Props'
import { SlotProvider } from '@react-spectrum/utils'
import { SwText } from '../Text/Text'

export const BaseButtonStyles = {
    outline: 'outline-none focus:outline-none',
    border: {
        loud: '',
        quiet: 'border-none',
    },
    size: {
        xs: 'text-xs py-0.2 px-0.5 rounded',
        sm: 'text-sm py-0.5 px-1 rounded',
        md: 'text-base py-1 px-2 rounded',
        lg: 'text-lg py-2 px-3 rounded',
    },
    main: 'inline-flex max-w-fit items-center font-medium text-center transition duration-75 ease-out hover:ease-in shrink-0 h-min',
    hover: '',
    focus: 'focus:ring-2',
    variant: {
        cta: 'bg-green-600 green-indigo-600 hover:bg-green-900 text-white focus:ring-green-300',
        primary: 'bg-indigo-600 border-indigo-600 hover:bg-indigo-900 text-white focus:ring-indigo-300',
        secondary: 'bg-gray-200 text-gray-900 border-gray-200 dark:bg-gray-700 dark:hover:bg-gray-800 dark:text-gray-200 dark:border-gray-700 focus:ring-gray-300',
        icon: 'border-transparent p-0',
        link: 'border-none dark:text-white hover:underline'
    },
    disabled: {
        cta: 'cursor-not-allowed bg-indigo-800 border-indigo-800 text-indigo-300 hover:bg-indigo-800',
        primary: 'cursor-not-allowed bg-indigo-800 border-indigo-800 text-indigo-300 hover:bg-indigo-800',
        secondary: 'cursor-not-allowed bg-gray-100 text-gray-500 border-gray-100 dark:bg-gray-800 dark:text-gray-400 dark:border-gray-800 ',
        icon: 'cursor-not-allowed p-0',
        link: 'cursor-not-allowed text-gray-400 dark:text-gray-400 dark:hover:text-gray-400 hover:no-underline',
    },
    icon: {
        size: {
            xs: "1rem",
            sm: "1.25rem",
            md: "1.5rem",
            lg: "1.75rem"
        }
    }
}

/**
 * Primary UI component for user interaction
 */
export const SwButton = forwardRef((props: SwButtonProps, ref: ForwardedRef<HTMLButtonElement>) => {
    const {
        size = 'md',
        isQuiet = false,
        isHidden = false,
        variant = 'secondary',
        children,
        ...otherProps
    } = props

    const isTextOnly = (typeof children !== 'function') && React.Children.toArray(children).every(c => !React.isValidElement(c))

    return (
        <AriaButton
            className={({isFocusVisible, isDisabled}) =>
                clsx(
                    "sw-Button",
                    ...[BaseButtonStyles.outline, BaseButtonStyles.main],
                    BaseButtonStyles.size[size],
                    BaseButtonStyles.variant[variant],
                    isFocusVisible && BaseButtonStyles.focus,
              isQuiet ? BaseButtonStyles.border.quiet : BaseButtonStyles.border.loud,
              isDisabled && BaseButtonStyles.disabled[variant],
              !isDisabled && BaseButtonStyles.hover,
              isHidden && "hidden"
                )}
            {...otherProps}
            ref={ref}
        >
          <SlotProvider
              slots={{
                  text: { className: "last:mr-3 first:ml-3 " },
                  icon: { className: "mx-1 only:mx-0", size: BaseButtonStyles.icon.size[size] }
              }}
          >
            {typeof children === 'string' || isTextOnly
                ? <SwText>{children}</SwText>
                : children}
          </SlotProvider>
        </AriaButton>
    )
})
