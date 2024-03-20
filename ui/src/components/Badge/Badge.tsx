import React, { PropsWithChildren } from "react"
import clsx from "clsx"
import { SlotProvider } from "@react-spectrum/utils"
import { SwText } from "../Text/Text"


export interface SwBadgeProps extends PropsWithChildren {
    variant?: 'info' | 'positive' | 'negative' | 'neutral',
    roundedstyle?: 'rounded-full' | 'rounded',
    size?: 'sm' | 'md' | 'lg' | 'xl'
}

const SwBadgeStyles = {
    variant: {
        'info' : [
            'bg-blue-700 text-white'
        ],
        'positive': [
            'bg-green-700 text-white'
        ],
        'negative': [
            'bg-red-700 text-white'
        ],
        'neutral': [
            'bg-slate-300 text-black font-semibold'
        ]
    },
    roundedstyle: {
        'rounded-full':'rounded-full',
        'rounded': 'rounded'
    },
    size: {
        'sm': 'min-w-sm min-h-6 min-w-6 text-sm',
        'md': 'min-w-sm p-.5 min-h-8 min-w-8 text-md',
        'lg': 'min-w-sm p-1 min-h-12 min-w-12 text-lg',
        'xl': 'min-w-sm p-2 min-h-16 min-w-16 text-xl'
    }
} as const

export const SwBadge = ({children, variant = 'positive', roundedstyle = 'rounded', size = 'sm'}: SwBadgeProps) => {
    const isTextOnly = (typeof children !== 'function') && React.Children.toArray(children).every(c => !React.isValidElement(c))

    return (
        <span
            className={clsx(
                "sw-Badge",
                "flex justify-center items-center",
                SwBadgeStyles.size[size],
                SwBadgeStyles.roundedstyle[roundedstyle],
                SwBadgeStyles.variant[variant]
            )}
        >
          <SlotProvider
              slots={{
                  text: { className: "last:mr-3 first:ml-3" },
                  icon: { className: "mx-1 only:mx-0 last:mr-2 first:ml-2 h-full w-full", size: 20 }
              }}
          >
            {typeof children === 'string' || isTextOnly
                ? <SwText>{children}</SwText>
                : children}
          </SlotProvider>
        </span>
    )
}