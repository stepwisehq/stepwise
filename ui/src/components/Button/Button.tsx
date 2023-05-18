import React, { ButtonHTMLAttributes, useRef } from 'react';
import { useEffect } from 'react';
import {useButton, AriaButtonProps, useFocusRing, useDrag, mergeProps} from 'react-aria';

import clsx from 'clsx'
import { ButtonProps } from './Props';
import { SlotProvider } from '@react-spectrum/utils';
import { Text } from '../Text/Text';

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
    main: 'inline-flex max-w-fit items-center text-gray-900 font-medium text-center dark:text-gray-400 relative',
    hover: 'hover:text-white hover:bg-gray-900 dark:hover:text-white dark:hover:bg-gray-600',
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
export const Button = (props: ButtonProps) => {

    const {
        primary = false,
        elementType = 'button',
        size = 'md',
        isQuiet = false,
        isDisabled = false,
        variant = 'secondary',
        backgroundColor,
        children,
        ...otherProps
    } = props

    let ref = useRef(null)
    let { buttonProps } = useButton(props, ref)
    let { isFocusVisible, focusProps } = useFocusRing()

    const isTextOnly = React.Children.toArray(children).every(c => !React.isValidElement(c))

    return (
        <button
            className={
                clsx(
                        ...[BaseButtonStyles.outline, BaseButtonStyles.main],
                        BaseButtonStyles.size[size],
                        BaseButtonStyles.variant[variant],
                        isFocusVisible && BaseButtonStyles.focus,
                        isQuiet ? BaseButtonStyles.border.quiet : BaseButtonStyles.border.loud,
                        !isDisabled && BaseButtonStyles.hover
                        )}
            style={{ backgroundColor }}
            {...props}
            {...mergeProps(buttonProps, focusProps)}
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
        </button>
    );
};
