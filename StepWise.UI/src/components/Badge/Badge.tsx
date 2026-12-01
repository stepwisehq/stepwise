import React, { PropsWithChildren } from 'react'
import { DEFAULT_SLOT, Provider, TextContext } from 'react-aria-components'
import { tv } from 'tailwind-variants'

import { IconContext } from '../Icon/Icon'
import { SwText } from '../Text/Text'

export interface SwBadgeProps extends PropsWithChildren {
    variant?: 'info' | 'positive' | 'negative' | 'neutral'
    roundedstyle?: 'rounded-full' | 'rounded'
    size?: 'sm' | 'md' | 'lg' | 'xl'
}

const badgeStyles = tv({
    base: 'sw-Badge flex items-center justify-center',
    variants: {
        variant: {
            info: 'bg-accent-fill text-accent-fill-on',
            positive: 'bg-positive-fill text-positive-fill-on',
            negative: 'bg-danger-fill text-danger-fill-on',
            neutral: 'bg-secondary font-semibold text-secondary-content',
        },
        roundedstyle: {
            'rounded-full': 'rounded-full',
            rounded: 'rounded',
        },
        size: {
            sm: 'p-1 text-sm',
            md: 'p-1 text-base',
            lg: 'p-1 text-lg',
            xl: 'p-2 text-xl',
        },
    },
})

const iconSizes = {sm: 20, md: 30, lg: 40, xl: 50} as const

export const SwBadge = ({children, variant = 'positive', roundedstyle = 'rounded', size = 'sm'}: SwBadgeProps) => {
    const isTextOnly = React.Children.toArray(children).every(child => !React.isValidElement(child))

    return <span className={badgeStyles({variant, roundedstyle, size})}>
        <Provider values={[
            [TextContext, {slots: {
                [DEFAULT_SLOT]: {className: 'first:ml-3 last:mr-3'},
                text: {className: 'first:ml-3 last:mr-3'},
            }}],
            [IconContext, {slots: {
                [DEFAULT_SLOT]: {className: 'mx-1 h-full w-full first:ml-2 last:mr-2 only:mx-0', size: iconSizes[size]},
                icon: {className: 'mx-1 h-full w-full first:ml-2 last:mr-2 only:mx-0', size: iconSizes[size]},
            }}],
        ]}>
            {isTextOnly ? <SwText>{children}</SwText> : children}
        </Provider>
    </span>
}
