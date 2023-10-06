import type { ButtonProps as AriaButtonProps } from 'react-aria-components'


export interface SwButtonProps extends AriaButtonProps {
    variant?: 'cta' | 'primary' | 'secondary' | 'link' | 'icon'

    /** Quiet style lacking borders and visual fluff. */
    isQuiet?: boolean

    /**
     * How large should the button be?
     */
    size?: 'xs' | 'sm' | 'md' | 'lg'

    // children: ReactElement | ReactFragment

    isHidden?: boolean
}