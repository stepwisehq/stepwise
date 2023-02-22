import React, { ButtonHTMLAttributes, HtmlHTMLAttributes } from 'react'
import { AriaButtonProps } from 'react-aria'


export interface ButtonProps extends React.PropsWithChildren<AriaButtonProps> {
    /**
     * Is this the principal call to action on the page?
     */
    primary?: boolean

    variant?: 'primary' | 'secondary' | 'icon' | 'link'
  
    /**
     * Button type
     */
    type?: ButtonHTMLAttributes<Element>['type']
  
    /**
     * What background color to use
     */
    backgroundColor?: string
    /**
     * How large should the button be?
     */
    size?: 'xs' | 'sm' | 'md' | 'lg'
    /**
     * Button contents
     */
    label?: string
    /**
     * Optional click handler
     */
    onClick?: () => void
  }