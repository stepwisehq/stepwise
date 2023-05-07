import React, { ButtonHTMLAttributes, HtmlHTMLAttributes, ReactElement, ReactFragment } from 'react'
import type { ButtonProps as AriaButtonProps } from 'react-aria-components'


export interface ButtonProps extends AriaButtonProps {
    variant?: 'primary' | 'secondary' | 'link'

    /** Quiet style lacking borders and visual fluff. */
    isQuiet?: boolean

    /**
     * How large should the button be?
     */
    size?: 'xs' | 'sm' | 'md' | 'lg'

    // children: ReactElement | ReactFragment
}