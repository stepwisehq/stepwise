import { TablerIconsProps } from '@tabler/icons-react'
import React, { ForwardedRef, createContext, forwardRef } from 'react'
import { ContextValue, SlotProps, useContextProps } from 'react-aria-components'

import { cn } from '@/util/cn'

export interface IconProps extends TablerIconsProps, SlotProps {
    children?: React.ReactElement<TablerIconsProps>
    icon?: React.ElementType<TablerIconsProps>
}

export const IconContext = createContext<ContextValue<IconProps, SVGSVGElement>>(null)

export const SwIcon = forwardRef((props: IconProps, ref: ForwardedRef<SVGSVGElement>) => {
    const [contextProps, contextRef] = useContextProps(props, ref, IconContext)
    const {children, icon: ChildIcon, slot, className, ...iconProps} = contextProps

    if (!ChildIcon && !children) throw new Error('Icon must have either an icon prop or children')

    const mergedProps = {
        ...iconProps,
        ref: contextRef,
        focusable: false,
        'aria-hidden': iconProps['aria-label'] ? undefined : true,
        className,
    }

    return children
        ? React.cloneElement(children, {
            ...mergedProps,
            className: cn(children.props.className, className),
        })
        : React.createElement(ChildIcon!, mergedProps)
})
