import React from 'react'
import { ToggleButtonProps as AriaToggleButtonProps } from 'react-aria-components'


export interface ToggleButtonProps extends AriaToggleButtonProps {
    /**
   * Is this the principal call to action on the page?
   */
    primary?: boolean

    isQuiet?: boolean

    variant?: 'primary' | 'secondary' | 'link'

    /**
   * How large should the button be?
   */
    size?: 'xs' | 'sm' | 'md' | 'lg'

    children?: React.ReactElement | React.ReactFragment
}