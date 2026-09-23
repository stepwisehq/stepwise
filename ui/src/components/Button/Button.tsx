import React, { ForwardedRef, forwardRef } from 'react'
import {
    Button as AriaButton,
    DEFAULT_SLOT,
    Provider,
    TextContext,
    composeRenderProps,
} from 'react-aria-components'
import { tv } from 'tailwind-variants'

import { IconContext } from '../Icon/Icon'
import { SwText } from '../Text/Text'
import { SwButtonProps } from './Props'

export const buttonStyles = tv({
    base: [
        'sw-Button inline-flex max-w-fit shrink-0 items-center justify-center border text-center font-medium',
        'transition duration-75 ease-out outline-hidden hover:ease-in',
        'focus-visible:ring-2 focus-visible:ring-focus',
        'disabled:cursor-not-allowed disabled:opacity-60',
    ],
    variants: {
        size: {
            xs: 'min-h-6 rounded px-0.5 py-0.5 text-xs',
            sm: 'min-h-6 min-w-6 rounded py-0.5 text-xs',
            md: 'h-8 min-w-8 rounded py-1 text-sm',
            lg: 'min-h-10 rounded px-3 py-2 text-base',
        },
        variant: {
            cta: 'border-green-600 bg-green-600 text-white hover:border-green-900 hover:bg-green-900',
            primary: 'border-indigo-600 bg-indigo-600 text-white hover:border-indigo-900 hover:bg-indigo-900',
            secondary: 'border-gray-200 bg-gray-200 text-gray-900 hover:border-gray-300 hover:bg-gray-300 dark:border-gray-700 dark:bg-gray-700 dark:text-gray-200 dark:hover:bg-gray-800',
            negative: 'border-danger bg-danger text-white hover:border-red-800 hover:bg-red-800',
            icon: 'border-transparent bg-transparent p-0 text-content',
            link: 'border-transparent bg-transparent text-content hover:underline',
        },
        appearance: {
            fill: '',
            outline: 'bg-transparent',
        },
        isQuiet: {
            true: 'border-transparent',
        },
        isHidden: {
            true: 'hidden',
        },
        isSelected: {
            true: 'bg-accent text-white hover:bg-accent dark:bg-accent dark:text-white dark:hover:bg-accent',
        },
    },
    compoundVariants: [
        {variant: 'cta', appearance: 'outline', class: 'border-green-600 text-green-700 hover:bg-green-100 dark:text-green-400 dark:hover:bg-green-950'},
        {variant: 'primary', appearance: 'outline', class: 'border-indigo-600 text-indigo-600 hover:bg-indigo-100 dark:text-indigo-300 dark:hover:bg-indigo-950'},
        {variant: 'secondary', appearance: 'outline', class: 'border-gray-500 text-content hover:bg-surface-muted'},
        {variant: 'negative', appearance: 'outline', class: 'border-danger text-danger hover:bg-red-100 dark:hover:bg-red-950'},
    ],
    defaultVariants: {
        size: 'md',
        variant: 'secondary',
        appearance: 'fill',
    },
})

const iconSizes = {
    xs: '1rem',
    sm: '1rem',
    md: '1.125rem',
    lg: '1.25rem',
} as const

export function composeButtonChildren(children: unknown, size: SwButtonProps['size']): any {
    const resolvedSize = size ?? 'md'
    const textProps = {className: 'first:ml-3 last:mr-3 [text-box:trim-both_cap_alphabetic]'}
    const iconProps = {
        className: 'mx-1 first:ml-2 last:mr-2 only:mx-0',
        size: iconSizes[resolvedSize],
    }

    return composeRenderProps(children as React.ReactNode, resolvedChildren => {
        const isTextOnly = React.Children.toArray(resolvedChildren).every(child => !React.isValidElement(child))

        return <Provider values={[
            [TextContext, {slots: {
                [DEFAULT_SLOT]: textProps,
                text: textProps,
            }}],
            [IconContext, {slots: {
                [DEFAULT_SLOT]: iconProps,
                icon: iconProps,
            }}],
        ]}>
            {isTextOnly ? <SwText>{resolvedChildren}</SwText> : React.Children.map(resolvedChildren, child =>
                typeof child === 'string' || typeof child === 'number'
                    ? <SwText>{child}</SwText>
                    : child
            )}
        </Provider>
    })
}

export const SwButton = forwardRef((props: SwButtonProps, ref: ForwardedRef<HTMLButtonElement>) => {
    const {
        size = 'md',
        isQuiet = false,
        isHidden = false,
        variant = 'secondary',
        appearance = 'fill',
        children,
        className,
        ...buttonProps
    } = props

    return <AriaButton
        {...buttonProps}
        ref={ref}
        className={composeRenderProps(className, className => buttonStyles({
            size,
            variant,
            appearance,
            isQuiet,
            isHidden,
            className,
        }))}
    >
        {composeButtonChildren(children, size)}
    </AriaButton>
})
