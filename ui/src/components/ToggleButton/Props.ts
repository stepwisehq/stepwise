import React from 'react'
import { AriaToggleButtonProps } from 'react-aria'


export interface ButtonProps extends React.PropsWithChildren<AriaToggleButtonProps> {
  /**
   * Is this the principal call to action on the page?
   */
  primary?: boolean

  isQuiet?: boolean

  isDisabled?: boolean

  variant?: 'primary' | 'secondary' | 'icon' | 'link'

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