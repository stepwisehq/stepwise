import type { ButtonProps as AriaButtonProps } from 'react-aria-components'


export interface SwButtonProps extends Omit<AriaButtonProps, "style"> {
    variant?: 'cta' | 'primary' | 'secondary' | 'negative' | 'link' | 'icon'

    style?: 'fill' | 'outline'

    /** Quiet style lacking borders and visual fluff. */
    isQuiet?: boolean

    /**
     * How large should the button be?
     */
    size?: 'xs' | 'sm' | 'md' | 'lg'

    // children: ReactElement | ReactFragment

    isHidden?: boolean
}