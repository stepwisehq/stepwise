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
            xs: 'min-h-6 rounded-control px-0.5 py-0.5 text-xs',
            sm: 'min-h-6 min-w-6 rounded-control py-0.5 text-xs',
            md: 'h-8 min-w-8 rounded-control py-1 text-sm',
            lg: 'min-h-10 rounded-control px-3 py-2 text-base',
        },
        variant: {
            cta: 'border-positive-fill bg-positive-fill text-positive-fill-on hover:border-positive-fill-hover hover:bg-positive-fill-hover',
            primary: 'border-accent-fill bg-accent-fill text-accent-fill-on hover:border-accent-fill-hover hover:bg-accent-fill-hover',
            secondary: 'border-secondary bg-secondary text-secondary-content hover:border-secondary-hover hover:bg-secondary-hover',
            negative: 'border-danger-fill bg-danger-fill text-danger-fill-on hover:border-danger-fill-hover hover:bg-danger-fill-hover',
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
            true: 'bg-accent-fill text-accent-fill-on hover:bg-accent-fill',
        },
    },
    compoundVariants: [
        {variant: 'cta', appearance: 'outline', class: 'border-positive text-positive hover:bg-positive-subtle'},
        {variant: 'primary', appearance: 'outline', class: 'border-accent text-accent hover:bg-accent-subtle'},
        {variant: 'secondary', appearance: 'outline', class: 'border-control-border-hover text-content hover:bg-surface-muted'},
        {variant: 'negative', appearance: 'outline', class: 'border-danger text-danger hover:bg-danger-subtle'},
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
